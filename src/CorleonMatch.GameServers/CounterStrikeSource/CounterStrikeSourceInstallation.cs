using System.Text.RegularExpressions;
namespace CorleonMatch.GameServers.CounterStrikeSource;
public static class CounterStrikeSourceInstallation
{
    public static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Trim().Trim('"')));
            if (Path.GetFileName(root).Equals("cstrike", StringComparison.OrdinalIgnoreCase))
                root = Path.GetDirectoryName(root) ?? root;
            return root;
        }
        catch (ArgumentException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (IOException) { return null; }
    }

    public static bool IsValid(string? path)
    {
        var root = Normalize(path);
        if (root is null) return false;
        bool Exists(string relative) => File.Exists(Path.Combine(root, relative));
        var server32 = Exists("srcds.exe") && Exists(@"bin\engine.dll") && Exists(@"cstrike\bin\server.dll");
        var server64 = Exists("srcds_win64.exe") && Exists(@"bin\x64\engine.dll") && Exists(@"cstrike\bin\x64\server.dll");
        if (!server32 && !server64) return false;
        try
        {
            var info = Path.Combine(root, "cstrike", "gameinfo.txt");
            if (!File.Exists(info) || new FileInfo(info).Length > 1024 * 1024) return false;
            var text = File.ReadAllText(info);
            return Regex.IsMatch(text, @"(?im)^\s*""?SteamAppId""?\s+""?240""?(?:\s|$)")
                && Directory.Exists(Path.Combine(root, "cstrike", "maps"))
                && Directory.Exists(Path.Combine(root, "cstrike", "cfg"));
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

}
