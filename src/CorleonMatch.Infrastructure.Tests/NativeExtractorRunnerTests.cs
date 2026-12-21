using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Reflection;
using System.Runtime.Versioning;
using CorleonMatch.Infrastructure.Telemetry;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class NativeExtractorRunnerTests
{
    [Fact]
    public async Task DirectRuntimeRejectsExecutableThatDoesNotMatchPinnedSha256()
    {
        var directory = Directory.CreateTempSubdirectory("corleon-extractor-test-");
        try
        {
            var executable = Path.Combine(directory.FullName, "extractor.bin");
            await File.WriteAllTextAsync(executable, "synthetic non-executable extractor");
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "match.dem"), "synthetic demo");

            var configuration = new ConfigurationManager
            {
                ["Telemetry:ExtractorRuntime"] = "direct",
                ["Telemetry:ExtractorPath"] = executable,
                ["Telemetry:ExtractorSha256"] = new string('0', 64)
            };

            var runner = new NativeExtractorRunner(configuration);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                runner.ExtractAsync(directory.FullName, CancellationToken.None));
        }
        finally
        {
            await DeleteTempDirectoryAsync(directory);
        }
    }

    [Fact]
    public async Task WslRuntimeVerifiesPinnedBinaryAndExecutesUnderPrlimit()
    {
        if (!OperatingSystem.IsWindows()) return;
        var launcher = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe");
        if (!File.Exists(launcher)) return;

        var distribution = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_WSL_DISTRIBUTION") ?? "Ubuntu";
        var hashInfo = new System.Diagnostics.ProcessStartInfo(launcher)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        hashInfo.ArgumentList.Add("--distribution");
        hashInfo.ArgumentList.Add(distribution);
        hashInfo.ArgumentList.Add("--exec");
        hashInfo.ArgumentList.Add("sha256sum");
        hashInfo.ArgumentList.Add("/bin/true");
        using var hashProcess = System.Diagnostics.Process.Start(hashInfo)
            ?? throw new InvalidOperationException("Unable to start WSL SHA-256 probe.");
        var hashOutput = await hashProcess.StandardOutput.ReadToEndAsync();
        await hashProcess.WaitForExitAsync();
        if (hashProcess.ExitCode != 0) return;
        var hash = hashOutput.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];

        var directory = Directory.CreateTempSubdirectory("corleon-wsl-extractor-test-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "match.dem"), "synthetic demo");
            var configuration = new ConfigurationManager
            {
                ["Telemetry:ExtractorRuntime"] = "wsl",
                ["Telemetry:ExtractorPath"] = "/bin/true",
                ["Telemetry:ExtractorSha256"] = hash,
                ["Telemetry:WslExecutable"] = launcher,
                ["Telemetry:WslDistribution"] = distribution
            };

            var exitCode = await new NativeExtractorRunner(configuration)
                .ExtractAsync(directory.FullName, CancellationToken.None);
            Assert.Equal(0, exitCode);
            Assert.False(File.Exists(Path.Combine(directory.FullName, "native.json")));
        }
        finally
        {
            await DeleteTempDirectoryAsync(directory);
        }
    }

    [Fact]
    public async Task WslRuntimeAppliesAddressSpaceCpuFileSizeAndProcessLimits()
    {
        if (!OperatingSystem.IsWindows()) return;
        var launcher = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe");
        if (!File.Exists(launcher)) return;

        var distribution = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_WSL_DISTRIBUTION") ?? "Ubuntu";
        var hash = await GetWslHashAsync(launcher, distribution, "/bin/sh");
        if (hash is null) return;

        var directory = Directory.CreateTempSubdirectory("corleon-wsl-limits-test-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "match.dem"),
                "while IFS= read -r line; do case \"$line\" in \"Max address space\"*|\"Max cpu time\"*|\"Max file size\"*|\"Max processes\"*) printf '%s\\n' \"$line\";; esac; done < /proc/self/limits > \"$2\"\n");
            var configuration = new ConfigurationManager
            {
                ["Telemetry:ExtractorRuntime"] = "wsl",
                ["Telemetry:ExtractorPath"] = "/bin/sh",
                ["Telemetry:ExtractorSha256"] = hash,
                ["Telemetry:WslExecutable"] = launcher,
                ["Telemetry:WslDistribution"] = distribution
            };

            var exitCode = await new NativeExtractorRunner(configuration)
                .ExtractAsync(directory.FullName, CancellationToken.None);
            Assert.Equal(0, exitCode);

            var limits = await File.ReadAllTextAsync(Path.Combine(directory.FullName, "native.json"));
            Assert.Contains("Max address space", limits);
            Assert.Contains("805306368", limits);
            Assert.Contains("Max cpu time", limits);
            Assert.Contains("120", limits);
            Assert.Contains("Max file size", limits);
            Assert.Contains("134217728", limits);
            Assert.Contains("Max processes", limits);
            Assert.Contains("1", limits);
        }
        finally
        {
            await DeleteTempDirectoryAsync(directory);
        }
    }

    [Fact]
    public async Task WslRuntimeCancellationStopsTheLinuxExtractorProcess()
    {
        if (!OperatingSystem.IsWindows()) return;
        var launcher = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe");
        if (!File.Exists(launcher)) return;

        var distribution = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_WSL_DISTRIBUTION") ?? "Ubuntu";
        var hash = await GetWslHashAsync(launcher, distribution, "/bin/sh");
        if (hash is null) return;

        var directory = Directory.CreateTempSubdirectory("corleon-wsl-cancel-test-");
        try
        {
            var full = Path.GetFullPath(directory.FullName);
            var wslDirectory = $"/mnt/{char.ToLowerInvariant(full[0])}{full[2..].Replace('\\', '/')}";
            var pidFile = $"{wslDirectory}/extractor.pid";
            var script = $"echo $$ > '{pidFile}'; while :; do :; done";
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "match.dem"), script);

            var configuration = new ConfigurationManager
            {
                ["Telemetry:ExtractorRuntime"] = "wsl",
                ["Telemetry:ExtractorPath"] = "/bin/sh",
                ["Telemetry:ExtractorSha256"] = hash,
                ["Telemetry:WslExecutable"] = launcher,
                ["Telemetry:WslDistribution"] = distribution
            };
            using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                new NativeExtractorRunner(configuration).ExtractAsync(directory.FullName, cancellation.Token));

            Assert.True(File.Exists(Path.Combine(directory.FullName, "extractor.pid")));
            var pid = (await File.ReadAllTextAsync(Path.Combine(directory.FullName, "extractor.pid"))).Trim();
            Assert.True(int.TryParse(pid, out var processId));

            var probeInfo = new System.Diagnostics.ProcessStartInfo(launcher)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            probeInfo.ArgumentList.Add("--distribution");
            probeInfo.ArgumentList.Add(distribution);
            probeInfo.ArgumentList.Add("--exec");
            probeInfo.ArgumentList.Add("ps");
            probeInfo.ArgumentList.Add("-p");
            probeInfo.ArgumentList.Add(processId.ToString());
            probeInfo.ArgumentList.Add("-o");
            probeInfo.ArgumentList.Add("stat=");
            using var probe = System.Diagnostics.Process.Start(probeInfo)
                ?? throw new InvalidOperationException("Unable to inspect WSL process state.");
            var state = (await probe.StandardOutput.ReadToEndAsync()).Trim();
            await probe.WaitForExitAsync();

            if (state.Length > 0 && !state.StartsWith('Z'))
            {
                var killInfo = new System.Diagnostics.ProcessStartInfo(launcher)
                {
                    UseShellExecute = false,
                    RedirectStandardError = true
                };
                killInfo.ArgumentList.Add("--distribution");
                killInfo.ArgumentList.Add(distribution);
                killInfo.ArgumentList.Add("--exec");
                killInfo.ArgumentList.Add("kill");
                killInfo.ArgumentList.Add("-KILL");
                killInfo.ArgumentList.Add(processId.ToString());
                using var kill = System.Diagnostics.Process.Start(killInfo);
                if (kill is not null) await kill.WaitForExitAsync();
            }

            Assert.True(state.Length == 0 || state.StartsWith('Z'),
                $"WSL extractor process survived cancellation (state {state}).");
        }
        finally
        {
            await DeleteTempDirectoryAsync(directory);
        }
    }

    private static async Task DeleteTempDirectoryAsync(DirectoryInfo directory)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (directory.Exists) directory.Delete(recursive: true);
                return;
            }
            catch (IOException) when (attempt < 9)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100));
            }
        }

        if (directory.Exists) directory.Delete(recursive: true);
    }

    private static async Task<string?> GetWslHashAsync(string launcher, string distribution, string executable)
    {
        var info = new System.Diagnostics.ProcessStartInfo(launcher)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        info.ArgumentList.Add("--distribution");
        info.ArgumentList.Add(distribution);
        info.ArgumentList.Add("--exec");
        info.ArgumentList.Add("sha256sum");
        info.ArgumentList.Add(executable);
        using var process = System.Diagnostics.Process.Start(info);
        if (process is null) return null;
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode == 0
            ? output.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
            : null;
    }

    [SupportedOSPlatform("windows")]
    private static void AssertWindowsWorkspaceAcl(DirectoryInfo directory)
    {
        var security = directory.GetAccessControl();
        Assert.True(security.AreAccessRulesProtected);
        var owner = WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("Current Windows user SID is unavailable.");
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Where(x => x.AccessControlType == AccessControlType.Allow)
            .ToArray();

        Assert.NotEmpty(rules);
        Assert.All(rules, rule =>
            Assert.True(rule.IdentityReference == owner || rule.IdentityReference == system,
                $"Unexpected workspace ACL principal: {rule.IdentityReference}"));
        Assert.Contains(rules, x => x.IdentityReference == owner &&
            x.FileSystemRights.HasFlag(FileSystemRights.FullControl));
        Assert.Contains(rules, x => x.IdentityReference == system &&
            x.FileSystemRights.HasFlag(FileSystemRights.FullControl));
    }

    [Fact]
    public void AnalysisWorkspaceRestrictsAccessToCurrentUserAndSystem()
    {
        var create = typeof(MatchExtraction).GetMethod("CreatePrivateWorkspace",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Private workspace factory was not found.");
        var directory = (DirectoryInfo)(create.Invoke(null, null)
            ?? throw new InvalidOperationException("Private workspace factory returned no directory."));
        try
        {
            if (OperatingSystem.IsWindows()) AssertWindowsWorkspaceAcl(directory);
            else
            {
                Assert.Equal(
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                    File.GetUnixFileMode(directory.FullName));
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task TrustedDevelopmentExtractionRequiresAnExplicitValidBinaryPin()
    {
        var directory = Directory.CreateTempSubdirectory("corleon-extractor-test-");
        try
        {
            var executable = Path.Combine(directory.FullName, "extractor.bin");
            await File.WriteAllTextAsync(executable, "synthetic extractor");
            var hash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(executable))).ToLowerInvariant();

            var configuration = new ConfigurationManager
            {
                ["Telemetry:EnableTrustedDevelopmentExtraction"] = "true",
                ["Telemetry:ExtractorRuntime"] = "direct",
                ["Telemetry:ExtractorPath"] = executable
            };
            var extraction = new MatchExtraction(configuration, new NativeExtractorRunner(configuration), null!);

            Assert.False(extraction.Enabled);

            configuration["Telemetry:ExtractorSha256"] = "not-a-sha256";
            Assert.False(extraction.Enabled);

            configuration["Telemetry:ExtractorSha256"] = hash;
            Assert.True(extraction.Enabled);
        }
        finally
        {
            await DeleteTempDirectoryAsync(directory);
        }
    }
}
