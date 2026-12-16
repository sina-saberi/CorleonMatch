using System.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class NativeExtractorRunner(IConfiguration configuration)
{
    private readonly SemaphoreSlim _slot = new(1, 1);
    private const long OutputLimit = 512L * 1024 * 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    // Caller owns the private job directory and must validate the output before use.
    // This runner is a resource guard, not an OS security sandbox.
    public async Task<int> ExtractAsync(string jobDirectory, CancellationToken cancellationToken)
    {
        var executable = configuration["Telemetry:ExtractorPath"]
            ?? throw new InvalidOperationException("Native extractor is not configured.");
        if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable))
            throw new InvalidOperationException("Native extractor path is invalid.");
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
            var info = new ProcessStartInfo(executable)
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            info.ArgumentList.Add(input);
            info.ArgumentList.Add("--output");
            info.ArgumentList.Add(output);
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
                // Observe both drain tasks even on cancellation or resource limit.
                try { await Task.WhenAll(stdout, stderr); }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
            }
        }
        finally { _slot.Release(); }
    }
}