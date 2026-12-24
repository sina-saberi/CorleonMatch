using CorleonMatch.Agent.GameClient;
using System.IO;

namespace CorleonMatch.Agent.Persistence;

/// <summary>Manages local Agent storage.</summary>
public sealed record StorageCheck(string? Path, long? AvailableBytes, string? Error)
{
    public bool IsValid => Error is null && Path is not null;
}

public static class LocalStorage
{
    private static readonly string Preferences = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch");
    private static readonly string PreferencePath = Path.Combine(Preferences, "storage-path.txt");
    public static string DefaultPath => Path.Combine(Preferences, "Data");

    public static string Load()
    {
        if (!File.Exists(PreferencePath)) return DefaultPath;
        if (new FileInfo(PreferencePath).Length > 32768)
            throw new IOException("Stored data path is too large.");
        return File.ReadAllText(PreferencePath).Trim();
    }

    public static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            var value = path.Trim().Trim('"');
            if (!Path.IsPathFullyQualified(value)) return null;
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
        }
        catch (ArgumentException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (IOException) { return null; }
    }

    // Check write access only on startup or explicit save, never on each keystroke.
    public static StorageCheck Check(string? path, string? gamePath)
    {
        var root = Normalize(path);
        if (root is null) return new(null, null, "Select a valid absolute data folder.");
        var game = GameInstallation.Normalize(gamePath);
        if (game is not null && (root.Equals(game, StringComparison.OrdinalIgnoreCase) ||
            root.StartsWith(game + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
            return new(root, null, "Select a data folder outside the game installation.");
        try
        {
            Directory.CreateDirectory(root);
            var probe = Path.Combine(root, ".corleon-write-" + Guid.NewGuid().ToString("N") + ".tmp");
            using (var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.DeleteOnClose))
            {
                stream.WriteByte(0);
                stream.Flush(true);
            }

            long? free = null;
            try { free = new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace; }
            catch (IOException) { }
            catch (ArgumentException) { }
            catch (UnauthorizedAccessException) { }
            if (free == 0) return new(root, free, "The data folder has no free disk space.");
            return new(root, free, null);
        }
        catch (IOException) { return new(root, null, "Cannot write to the data folder."); }
        catch (UnauthorizedAccessException) { return new(root, null, "Cannot write to the data folder."); }
        catch (System.Security.SecurityException) { return new(root, null, "Cannot write to the data folder."); }
    }

    public static void Save(string path)
    {
        var normalized = Normalize(path) ?? throw new InvalidOperationException("Invalid data folder.");
        Directory.CreateDirectory(Preferences);
        var temporary = Path.Combine(Preferences, "storage-path-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temporary, normalized);
            File.Move(temporary, PreferencePath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
