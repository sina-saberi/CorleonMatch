using System.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class NativeExtractorRunner(IConfiguration configuration)
{
    private readonly SemaphoreSlim _slot = new(1, 1);
    private const long OutputLimit = 512L * 1024 * 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    // Caller owns the private job directory and must validate the output before use.
    // Resource guards are not an OS security sandbox.
    public async Task<int> ExtractAsync(string jobDirectory, CancellationToken cancellationToken)
    {
        var runtime = configuration["Telemetry:ExtractorRuntime"] ?? "direct";
        var executable = configuration["Telemetry:ExtractorPath"]
            ?? throw new InvalidOperationException("Native extractor is not configured.");
        var useWsl = runtime.Equals("wsl", StringComparison.OrdinalIgnoreCase);
        if (useWsl)
        {
            if (!OperatingSystem.IsWindows() || !executable.StartsWith("/", StringComparison.Ordinal))
                throw new InvalidOperationException("WSL extraction requires a Linux absolute executable path on Windows.");
        }
        else if (runtime.Equals("direct", StringComparison.OrdinalIgnoreCase))
        {
            if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable))
                throw new InvalidOperationException("Native extractor path is invalid.");
        }
        else throw new InvalidOperationException("Unsupported native extractor runtime.");

        var directory = Path.GetFullPath(jobDirectory);
        var input = Path.Combine(directory, "match.dem");
        var output = Path.Combine(directory, "native.json");
        if (!File.Exists(input) || File.Exists(output))
            throw new InvalidOperationException("Extraction workspace is invalid.");

        await _slot.WaitAsync(cancellationToken);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(Timeout);
            var launcher = useWsl
                ? configuration["Telemetry:WslExecutable"] ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe")
                : executable;
            if (!File.Exists(launcher))
                throw new InvalidOperationException("Native extractor launcher is unavailable.");

            var info = new ProcessStartInfo(launcher)
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            if (useWsl)
            {
                var linuxDirectory = ToWslPath(directory);
                info.ArgumentList.Add("--distribution");
                info.ArgumentList.Add(configuration["Telemetry:WslDistribution"] ?? "Ubuntu");
                info.ArgumentList.Add("--cd");
                info.ArgumentList.Add(linuxDirectory);
                info.ArgumentList.Add("--exec");
                info.ArgumentList.Add("/usr/bin/prlimit");
                info.ArgumentList.Add("--as=805306368");
                info.ArgumentList.Add("--cpu=120");
                info.ArgumentList.Add("--fsize=536870912");
                info.ArgumentList.Add("--nproc=1");
                info.ArgumentList.Add("--");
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
            try
            {
                while (!process.HasExited)
                {
                    timeout.Token.ThrowIfCancellationRequested();
                    process.Refresh();
                    if (process.WorkingSet64 > 768L * 1024 * 1024 ||
                        (File.Exists(output) && new FileInfo(output).Length > OutputLimit))
                        throw new IOException("Native extraction resource limit exceeded.");
                    await Task.Delay(100, timeout.Token);
                }
                await process.WaitForExitAsync(timeout.Token);
                await Task.WhenAll(stdout, stderr);
                if (File.Exists(output) && new FileInfo(output).Length > OutputLimit)
                    throw new IOException("Native extraction output limit exceeded.");
                return process.ExitCode;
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
                catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
            }
        }
        finally { _slot.Release(); }
    }

    private static string ToWslPath(string windowsPath)
    {
        var full = Path.GetFullPath(windowsPath);
        if (full.Length < 3 || !char.IsAsciiLetter(full[0]) || full[1] != ':' || full[2] is not ('\\' or '/'))
            throw new InvalidOperationException("WSL extraction only supports local drive paths.");
        return $"/mnt/{char.ToLowerInvariant(full[0])}{full[2..].Replace('\\', '/')}";
    }
}
