using CorleonMatch.Agent.Authentication;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Updates;

/// <summary>Stages portable Agent updates.</summary>
internal static class PortableAgentUpdater
{
    public const string HelperArgument = "--replace-agent";
    private const long MaxBytes = 512L * 1024 * 1024;

    public static bool IsNewer(AgentRelease release) => Version.TryParse(release.Version, out var version) &&
        version.Build >= 0 && new Version(version.Major, version.Minor, version.Build, 0) > PortableAgent.Version;

    public static async Task<string> StageAsync(AuthenticationClient authentication, AgentRelease release, CancellationToken token)
    {
        if (release.Size is < 1 or > MaxBytes || release.Sha256.Length != 64 || !IsNewer(release))
            throw new InvalidDataException("Invalid Agent release metadata.");
        var current = Environment.ProcessPath ?? throw new IOException("Agent executable path unavailable.");
        var staged = Path.Combine(Path.GetDirectoryName(current)!, $".{Path.GetFileName(current)}.{Guid.NewGuid():N}.update.exe");
        try
        {
            using var response = await authentication.DownloadReleaseAsync(token);
            response.EnsureSuccessStatusCode();
            await using var input = await response.Content.ReadAsStreamAsync(token);
            await using (var output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[128 * 1024];
                long written = 0;
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                int read;
                while ((read = await input.ReadAsync(buffer, token)) != 0)
                {
                    written += read;
                    if (written > release.Size) throw new InvalidDataException("Unexpected update length.");
                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), token);
                }
                if (written != release.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Agent update integrity check failed.");
                await output.FlushAsync(token);
            }
            var info = FileVersionInfo.GetVersionInfo(staged);
            if (info.ProductName != "CorleonMatch.Agent" || $"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}" != release.Version || info.FilePrivatePart != 0)
                throw new InvalidDataException("Agent update version does not match the published release.");
            return staged;
        }
        catch { TryDelete(staged); throw; }
    }

    public static void BeginReplacement(string staged)
    {
        var current = Environment.ProcessPath ?? throw new IOException("Agent executable path unavailable.");
        var start = new ProcessStartInfo(staged) { UseShellExecute = true };
        start.ArgumentList.Add(HelperArgument);
        start.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        start.ArgumentList.Add(current);
        using var helper = Process.Start(start) ?? throw new IOException("Could not start the Agent update.");
    }

    public static int RunHelper(string[] args)
    {
        if (args.Length != 3 || !int.TryParse(args[1], out var pid) || pid <= 0) return 2;
        var staged = Environment.ProcessPath!;
        var target = Path.GetFullPath(args[2]);
        if (!IsSiblingArtifact(staged, target, "." + Path.GetFileName(target) + ".", ".update.exe")) return 2;
        var replacement = target + "." + Guid.NewGuid().ToString("N") + ".replacement";
        var backup = target + "." + Guid.NewGuid().ToString("N") + ".backup";
        try
        {
            try
            {
                using var parent = Process.GetProcessById(pid);
                if (!string.Equals(parent.MainModule?.FileName, target, StringComparison.OrdinalIgnoreCase) || !parent.WaitForExit(60_000)) return 3;
            }
            catch (ArgumentException) { }
            var installed = FileVersionInfo.GetVersionInfo(target);
            if (installed.ProductName != "CorleonMatch.Agent" ||
                new Version(installed.FileMajorPart, installed.FileMinorPart, installed.FileBuildPart, installed.FilePrivatePart) >= PortableAgent.Version)
                return 3;
            File.Copy(staged, replacement);
            File.Replace(replacement, target, backup);
            try
            {
                var start = new ProcessStartInfo(target) { UseShellExecute = true };
                start.ArgumentList.Add("--cleanup-update");
                start.ArgumentList.Add(staged);
                start.ArgumentList.Add(backup);
                using var restarted = Process.Start(start) ?? throw new IOException("Agent restart failed.");
            }
            catch { File.Replace(backup, target, null); throw; }
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            System.Windows.MessageBox.Show("The Agent update could not be completed. Start the existing Agent again.", "CorleonMatch Agent");
            return 3;
        }
        finally { TryDelete(replacement); }
    }

    public static async Task CleanupAsync(string[] args)
    {
        if (args.Length != 3) return;
        var current = Environment.ProcessPath!;
        if (IsSiblingArtifact(args[1], current, "." + Path.GetFileName(current) + ".", ".update.exe"))
        {
            for (var attempt = 0; attempt < 20 && File.Exists(args[1]); attempt++)
            { TryDelete(args[1]); await Task.Delay(250); }
        }
        if (IsSiblingArtifact(args[2], current, Path.GetFileName(current) + ".", ".backup")) TryDelete(args[2]);
    }

    private static bool IsSiblingArtifact(string path, string target, string prefix, string suffix)
    {
        if (!Path.IsPathFullyQualified(path) || !string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetDirectoryName(target), StringComparison.OrdinalIgnoreCase)) return false;
        var name = Path.GetFileName(path);
        return name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) &&
            name.Length == prefix.Length + 32 + suffix.Length && Guid.TryParseExact(name.Substring(prefix.Length, 32), "N", out _);
    }

    public static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
