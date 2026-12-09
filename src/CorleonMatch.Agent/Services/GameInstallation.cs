using CorleonMatch.GameServers.CounterStrikeSource;
using Microsoft.Win32;
using System.IO;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.Services;

public static class GameInstallation
{
    private static readonly string PreferencePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CorleonMatch", "game-path.txt");

    public static string? Normalize(string? path) => CounterStrikeSourceInstallation.Normalize(path);

    public static bool IsValid(string? path) => CounterStrikeSourceInstallation.IsValid(path);

    public static string? Discover()
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? Check(string? candidate)
        {
            var path = Normalize(candidate);
            return path is not null && candidates.Add(path) && IsValid(path) ? path : null;
        }

        try
        {
            if (File.Exists(PreferencePath) && Check(File.ReadAllText(PreferencePath)) is { } saved)
                return saved;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        if (Check(Environment.GetEnvironmentVariable("CORLEONMATCH_GAME_PATH")) is { } configured)
            return configured;

        var steamRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void AddSteam(string? path)
        {
            if (Normalize(path) is { } normalized) steamRoots.Add(normalized);
        }

        AddSteam(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        AddSteam(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));
        try
        {
            using var userSteam = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            AddSteam(userSteam?.GetValue("SteamPath") as string);
            using var machineSteam = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
            AddSteam(machineSteam?.GetValue("InstallPath") as string);
        }
        catch (System.Security.SecurityException) { }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }

        var relativeRoots = new[] { "", "Games", "Game", "Steam", "SteamLibrary", "SteamLibrary\\steamapps\\common", "Program Files", "Program Files (x86)" };
        var names = new[] { "Counter-Strike Source", "Counter-Strike Source Dedicated Server", "Counter-Strike Source Dedicated", "CSS", "CS Source", "Counter Strike Source", "css-server", "srcds" };
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                var root = drive.RootDirectory.FullName;
                AddSteam(Path.Combine(root, "Steam"));
                AddSteam(Path.Combine(root, "SteamLibrary"));
                foreach (var relative in relativeRoots)
                {
                    var parent = Path.Combine(root, relative);
                    foreach (var name in names)
                        if (Check(Path.Combine(parent, name)) is { } match) return match;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        var libraries = new HashSet<string>(steamRoots, StringComparer.OrdinalIgnoreCase);
        foreach (var steam in steamRoots)
        {
            try
            {
                var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf) || new FileInfo(vdf).Length > 2 * 1024 * 1024) continue;
                foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\\\"path\\\"\\s+\\\"([^\\\"]+)\\\""))
                    if (Normalize(match.Groups[1].Value.Replace(@"\\", @"\")) is { } library)
                        libraries.Add(library);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        foreach (var library in libraries)
        {
            foreach (var name in names)
                if (Check(Path.Combine(library, "steamapps", "common", name)) is { } match) return match;
        }

        return null;
    }

    public static void Save(string path)
    {
        if (!IsValid(path)) throw new InvalidOperationException("Invalid game installation.");
        Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath)!);
        File.WriteAllText(PreferencePath, Normalize(path)!);
    }
}
