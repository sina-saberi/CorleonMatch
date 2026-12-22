using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class NativeExtractorRunner(IConfiguration configuration)
{
    private readonly SemaphoreSlim _slot = new(1, 1);
    internal const long OutputLimit = 128L * 1024 * 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    // Caller owns the private job directory and must validate the output before use.
    // Resource guards are not an OS security sandbox. Direct mode's memory check is best-effort;
    // WSL mode applies hard per-process limits with prlimit and uses a Linux process group for cleanup.
    public async Task<int> ExtractAsync(string jobDirectory, CancellationToken cancellationToken)
    {
        var runtime = configuration["Telemetry:ExtractorRuntime"] ?? "direct";
        var executable = configuration["Telemetry:ExtractorPath"]
            ?? throw new InvalidOperationException("Native extractor is not configured.");
        var expectedHash = configuration["Telemetry:ExtractorSha256"];
        if (!IsSha256(expectedHash))
            throw new InvalidOperationException("A valid native extractor SHA-256 pin is required.");

        var useWsl = runtime.Equals("wsl", StringComparison.OrdinalIgnoreCase);
        var isolated = runtime.Equals("bubblewrap", StringComparison.OrdinalIgnoreCase);
        if (isolated && (Environment.UserName == "root" || !OperatingSystem.IsLinux() || !File.Exists("/usr/bin/bwrap") || !File.Exists("/usr/bin/prlimit")))
            throw new InvalidOperationException("Linux extraction sandbox prerequisites are unavailable.");
        if (useWsl)
        {
            if (!OperatingSystem.IsWindows() || !executable.StartsWith("/", StringComparison.Ordinal))
                throw new InvalidOperationException("WSL extraction requires a Linux absolute executable path on Windows.");
        }
        else if (runtime.Equals("direct", StringComparison.OrdinalIgnoreCase) || isolated)
        {
            if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable))
                throw new InvalidOperationException("Native extractor path is invalid.");
        }
        else throw new InvalidOperationException("Unsupported native extractor runtime.");

        var directory = Path.GetFullPath(jobDirectory);
        var input = Path.Combine(directory, "match.dem");
        var output = Path.Combine(directory, "native.json");
        var sandboxOutputDirectory = Path.Combine(directory, "extractor-output");
        var sandboxOutput = isolated ? Path.Combine(sandboxOutputDirectory, "native.json") : output;
        var pidFile = Path.Combine(directory, "extractor.pid");
        if (!File.Exists(input) || File.Exists(output) || File.Exists(pidFile))
            throw new InvalidOperationException("Extraction workspace is invalid.");

        await _slot.WaitAsync(cancellationToken);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(Timeout);
            var launcher = useWsl
                ? configuration["Telemetry:WslExecutable"] ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe")
                : isolated ? "/usr/bin/prlimit" : executable;
            if (!File.Exists(launcher))
                throw new InvalidOperationException("Native extractor launcher is unavailable.");

            var distribution = configuration["Telemetry:WslDistribution"] ?? "Ubuntu";
            if (useWsl)
                await VerifyWslExtractorAsync(launcher, distribution, executable, expectedHash!, timeout.Token);
            else
                await VerifyDirectExtractorAsync(executable, expectedHash!, timeout.Token);

            var info = new ProcessStartInfo(launcher)
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            if (isolated)
            {
                // No network, host home, application configuration or storage credentials are mounted.
                Directory.CreateDirectory(sandboxOutputDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                foreach (var argument in new[] { "--as=805306368", "--cpu=120", FormattableString.Invariant($"--fsize={OutputLimit}"), "--",
                    "/usr/bin/bwrap", "--unshare-all", "--unshare-user", "--unshare-net", "--die-with-parent", "--new-session", "--cap-drop", "ALL", "--clearenv" })
                    info.ArgumentList.Add(argument);
                foreach (var systemPath in new[] { "/usr", "/lib", "/lib64", "/etc/ld.so.cache" })
                {
                    if (!Directory.Exists(systemPath) && !File.Exists(systemPath)) continue;
                    info.ArgumentList.Add("--ro-bind"); info.ArgumentList.Add(systemPath); info.ArgumentList.Add(systemPath);
                }
                // Apply the process limit inside the sandbox's user namespace so it does not block namespace creation.
                foreach (var argument in new[] { "--proc", "/proc", "--dev", "/dev", "--tmpfs", "/tmp",
                    "--dir", "/input", "--ro-bind", input, "/input/match.dem", "--ro-bind", executable, "/extractor",
                    "--bind", sandboxOutputDirectory, "/job", "--chdir", "/job", "--setenv", "TMPDIR", "/tmp", "--",
                    "/usr/bin/prlimit", "--nproc=128", "--", "/extractor", "/input/match.dem", "--output", "/job/native.json" })
                    info.ArgumentList.Add(argument);
            }
            else if (useWsl)
            {
                var linuxDirectory = ToWslPath(directory);
                info.ArgumentList.Add("--distribution");
                info.ArgumentList.Add(distribution);
                info.ArgumentList.Add("--user");
                info.ArgumentList.Add("corleon-extractor");
                info.ArgumentList.Add("--cd");
                info.ArgumentList.Add(linuxDirectory);
                info.ArgumentList.Add("--exec");
                // setsid creates the extractor's process group. The shell records its PID, applies
                // hard limits to itself, then execs the extractor without changing PID or process group.
                info.ArgumentList.Add("/usr/bin/setsid");
                info.ArgumentList.Add("--wait");
                info.ArgumentList.Add("/bin/sh");
                info.ArgumentList.Add("-c");
                info.ArgumentList.Add(FormattableString.Invariant(
                    $"set -eu; echo $$ > \"$1\"; shift; /usr/bin/prlimit --pid $$ --as=805306368 --cpu=120 --fsize={OutputLimit} --nproc=1; exec \"$@\""));
                info.ArgumentList.Add("--");
                info.ArgumentList.Add(ToWslPath(pidFile));
                info.ArgumentList.Add(executable);
                info.ArgumentList.Add(ToWslPath(input));
                info.ArgumentList.Add("--output");
                info.ArgumentList.Add(ToWslPath(output));
            }
            else
            {
                info.ArgumentList.Add(input);
                info.ArgumentList.Add("--output");
                info.ArgumentList.Add(output);
            }

            info.Environment.Clear();
            if (OperatingSystem.IsWindows())
            {
                var systemRoot = Environment.GetEnvironmentVariable("SystemRoot");
                if (systemRoot is not null) info.Environment["SystemRoot"] = systemRoot;
            }
            info.Environment["TMP"] = directory;
            info.Environment["TEMP"] = directory;
            info.Environment["TMPDIR"] = directory;
            using var process = Process.Start(info) ?? throw new IOException("Unable to start native extractor.");
            var stdout = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, timeout.Token);
            var stderr = process.StandardError.BaseStream.CopyToAsync(Stream.Null, timeout.Token);
            Exception? cleanupFailure = null;
            try
            {
                while (!process.HasExited)
                {
                    timeout.Token.ThrowIfCancellationRequested();
                    process.Refresh();
                    if (process.HasExited) break;

                    long workingSet;
                    try { workingSet = process.WorkingSet64; }
                    catch (InvalidOperationException) when (process.HasExited) { break; }

                    if (workingSet > 768L * 1024 * 1024 ||
                        (File.Exists(sandboxOutput) && new FileInfo(sandboxOutput).Length > OutputLimit))
                        throw new IOException("Native extraction resource limit exceeded.");
                    await Task.Delay(100, timeout.Token);
                }
                await process.WaitForExitAsync(timeout.Token);
                await Task.WhenAll(stdout, stderr);
                if (File.Exists(sandboxOutput) && new FileInfo(sandboxOutput).Length > OutputLimit)
                    throw new IOException("Native extraction output limit exceeded.");
                if (isolated && process.ExitCode is 0 or 1)
                {
                    if (new FileInfo(sandboxOutput).LinkTarget is not null)
                        throw new IOException("Native extraction output must not be a symbolic link.");
                    File.Move(sandboxOutput, output);
                }
                return process.ExitCode;
            }
            finally
            {
                if (useWsl && File.Exists(pidFile) && (timeout.IsCancellationRequested || !process.HasExited))
                {
                    try { await KillWslProcessGroupAsync(launcher, distribution, pidFile); }
                    catch (Exception exception) { cleanupFailure = exception; }
                }

                if (!process.HasExited)
                {
                    try { process.Kill(entireProcessTree: true); }
                    catch (InvalidOperationException) when (process.HasExited) { }
                    await process.WaitForExitAsync(CancellationToken.None);
                }
                try { await Task.WhenAll(stdout, stderr); }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }

                if (cleanupFailure is not null)
                    throw new IOException("Unable to terminate the WSL extractor process group.", cleanupFailure);
            }
        }
        finally { _slot.Release(); }
    }

    private static bool IsSha256(string? value) =>
        value is { Length: 64 } && value.All(Uri.IsHexDigit);

    private static async Task VerifyDirectExtractorAsync(string executable, string expectedHash, CancellationToken token)
    {
        await using var stream = new FileStream(executable, FileMode.Open, FileAccess.Read, FileShare.Read);
        var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token)).ToLowerInvariant();
        if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Native extractor SHA-256 does not match the configured pin.");
    }

    private static async Task VerifyWslExtractorAsync(
        string launcher, string distribution, string executable, string expectedHash, CancellationToken token)
    {
        var info = new ProcessStartInfo(launcher)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        info.ArgumentList.Add("--distribution");
        info.ArgumentList.Add(distribution);
        info.ArgumentList.Add("--user");
        info.ArgumentList.Add("corleon-extractor");
        info.ArgumentList.Add("--exec");
        info.ArgumentList.Add("sha256sum");
        info.ArgumentList.Add(executable);
        info.Environment.Clear();
        var systemRoot = Environment.GetEnvironmentVariable("SystemRoot");
        if (systemRoot is not null) info.Environment["SystemRoot"] = systemRoot;

        using var process = Process.Start(info) ?? throw new IOException("Unable to verify WSL extractor.");
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);
        try
        {
            await process.WaitForExitAsync(token);
            var output = await stdout;
            _ = await stderr;
            var actualHash = output.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (process.ExitCode != 0 || !string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("WSL native extractor SHA-256 does not match the configured pin.");
        }
        finally
        {
            if (!process.HasExited)
            {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) when (process.HasExited) { }
                await process.WaitForExitAsync(CancellationToken.None);
            }
            try { await Task.WhenAll(stdout, stderr); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        }
    }

    private static async Task KillWslProcessGroupAsync(string launcher, string distribution, string pidFile)
    {
        var text = await File.ReadAllTextAsync(pidFile);
        if (!int.TryParse(text.Trim(), out var processId) || processId <= 1)
            throw new InvalidDataException("WSL extractor process ID file is invalid.");

        var info = new ProcessStartInfo(launcher)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        };
        info.ArgumentList.Add("--distribution");
        info.ArgumentList.Add(distribution);
        info.ArgumentList.Add("--user");
        info.ArgumentList.Add("corleon-extractor");
        info.ArgumentList.Add("--exec");
        info.ArgumentList.Add("/bin/kill");
        info.ArgumentList.Add("-KILL");
        info.ArgumentList.Add("--");
        info.ArgumentList.Add($"-{processId}");
        info.Environment.Clear();
        var systemRoot = Environment.GetEnvironmentVariable("SystemRoot");
        if (systemRoot is not null) info.Environment["SystemRoot"] = systemRoot;

        using var killer = Process.Start(info) ?? throw new IOException("Unable to start WSL process-group cleanup.");
        await killer.WaitForExitAsync(CancellationToken.None);
        // Exit code 1 is acceptable when the group already exited between the PID check and kill.
    }

    private static string ToWslPath(string windowsPath)
    {
        var full = Path.GetFullPath(windowsPath);
        if (full.Length < 3 || !char.IsAsciiLetter(full[0]) || full[1] != ':' || full[2] is not ('\\' or '/'))
            throw new InvalidOperationException("WSL extraction only supports local drive paths.");
        return $"/mnt/{char.ToLowerInvariant(full[0])}{full[2..].Replace('\\', '/')}";
    }
}
