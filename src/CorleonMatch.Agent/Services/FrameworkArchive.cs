using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace CorleonMatch.Agent.Services;

internal static class FrameworkArchive
{
    internal static void RejectReparsePoints(string path)
    {
        for (var current = path; current is not null; current = Path.GetDirectoryName(current))
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Dependency path contains a symbolic link or junction.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
    }

    internal static bool IsInstalled(string root, string name, bool x64)
    {
        var markers = name switch
        {
            "metamod" => x64
                ? new[] { "addons/metamod_x64.vdf", "addons/metamod/bin/win64/server.dll", "addons/metamod/bin/win64/metamod.2.css.dll" }
                : new[] { "addons/metamod.vdf", "addons/metamod/bin/server.dll", "addons/metamod/bin/metamod.2.css.dll" },
            "sourcemod" => x64
                ? new[] { "addons/metamod/sourcemod.vdf", "addons/sourcemod/bin/sourcemod_mm.x64.dll", "addons/sourcemod/bin/x64/sourcemod.2.css.dll" }
                : new[] { "addons/metamod/sourcemod.vdf", "addons/sourcemod/bin/sourcemod_mm.dll", "addons/sourcemod/bin/sourcemod.2.css.dll" },
            _ => throw new InvalidOperationException("Unknown framework.")
        };
        return markers.All(marker =>
        {
            var path = Path.Combine(root, marker);
            RejectReparsePoints(path);
            return File.Exists(path) && new FileInfo(path).Length > 0;
        });
    }

    internal static async Task InstallMissingAsync(string root, string name, byte[] bytes, CancellationToken token)
    {
        using var buffer = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(buffer, ZipArchiveMode.Read);
        if (archive.Entries.Count is < 1 or > 4096) throw new InvalidOperationException("Invalid framework archive entry count.");
        var planned = new List<(ZipArchiveEntry Entry, string Path)>();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var total = 0L;
        foreach (var entry in archive.Entries)
        {
            var relative = entry.FullName;
            var directory = relative.EndsWith('/');
            var parts = relative.TrimEnd('/').Split('/');
            if (parts.Any(p => p.Length == 0 || p is "." or ".." || p.EndsWith('.') || p.EndsWith(' ') ||
                p.Any(c => char.IsControl(c) || c is ':' or '\\' or '<' or '>' or '"' or '|' or '?' or '*') ||
                IsReserved(p)) || ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000 ||
                (entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("Unsafe framework archive entry.");
            if (!Allowed(name, relative))
                throw new InvalidOperationException("Unexpected framework archive path.");
            var target = Path.GetFullPath(Path.Combine(root, Path.Combine(parts)));
            if (!target.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !paths.Add(target))
                throw new InvalidOperationException("Ambiguous framework archive path.");
            RejectReparsePoints(target);
            if (directory) continue;
            total = checked(total + entry.Length);
            if (entry.Length < 0 || entry.Length > 64L * 1024 * 1024 || total > 384L * 1024 * 1024)
                throw new InvalidOperationException("Framework archive exceeds extraction limit.");
            planned.Add((entry, target));
        }
        // A partial installation must not mix incompatible native binaries.
        // Existing configuration, translations and third-party files are preserved.
        foreach (var (entry, target) in planned)
        {
            token.ThrowIfCancellationRequested();
            if (!File.Exists(target) || !target.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
            RejectReparsePoints(target);
            await using var source = entry.Open();
            await using var installed = File.OpenRead(target);
            var sourceHash = await SHA256.HashDataAsync(source, token);
            var installedHash = await SHA256.HashDataAsync(installed, token);
            if (installed.Length != entry.Length || !CryptographicOperations.FixedTimeEquals(sourceHash, installedHash))
                throw new InvalidOperationException("Partial framework contains a conflicting native binary; repair the existing installation before continuing.");
        }
        // Never replace an existing framework file. Roll back only files created by this attempt.
        var created = new List<string>();
        var directories = new List<string>();
        try
        {
            foreach (var (entry, target) in planned)
            {
                token.ThrowIfCancellationRequested();
                RejectReparsePoints(target);
                if (File.Exists(target)) continue;
                GameDependencyInstaller.EnsureServerStopped();
                var parent = Path.GetDirectoryName(target)!;
                var missing = new Stack<string>();
                for (var p = parent; !Directory.Exists(p); p = Path.GetDirectoryName(p)!)
                    missing.Push(p);
                while (missing.TryPop(out var dir))
                {
                    RejectReparsePoints(dir);
                    Directory.CreateDirectory(dir);
                    directories.Add(dir);
                }
                var temporary = Path.Combine(parent, ".corleon-" + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    await using (var input = entry.Open())
                    await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        var chunk = new byte[81920];
                        long written = 0;
                        int read;
                        while ((read = await input.ReadAsync(chunk, token)) != 0)
                        {
                            written += read;
                            if (written > entry.Length) throw new InvalidOperationException("Archive entry size mismatch.");
                            await output.WriteAsync(chunk.AsMemory(0, read), token);
                        }
                        if (written != entry.Length) throw new InvalidOperationException("Archive entry size mismatch.");
                    }
                    token.ThrowIfCancellationRequested();
                    GameDependencyInstaller.EnsureServerStopped();
                    RejectReparsePoints(target);
                    File.Move(temporary, target, false);
                    created.Add(target);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
        }
        catch
        {
            foreach (var path in created.AsEnumerable().Reverse()) File.Delete(path);
            foreach (var path in directories.AsEnumerable().Reverse())
                if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path);
            throw;
        }
    }

    private static bool IsReserved(string part)
    {
        var stem = part.Split('.')[0].ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
            (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) &&
                "123456789¹²³".Contains(stem[3]));
    }

    private static bool Allowed(string name, string path) => name switch
    {
        "metamod" => path.StartsWith("addons/metamod/", StringComparison.Ordinal) ||
            path is "addons/" or "addons/metamod.vdf" or "addons/metamod_x64.vdf",
        "sourcemod" => path.StartsWith("addons/sourcemod/", StringComparison.Ordinal) ||
            path.StartsWith("cfg/sourcemod/", StringComparison.Ordinal) ||
            path is "addons/" or "addons/metamod/" or "addons/metamod/sourcemod.vdf" or "cfg/",
        _ => false
    };
}
