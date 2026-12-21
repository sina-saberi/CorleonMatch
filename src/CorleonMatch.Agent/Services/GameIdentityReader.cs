using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.Services;

public sealed record GameIdentity(string SteamId, string SteamId64, DateTime ObservedAt, string Source);

public static class GameIdentityReader
{
    private static readonly Regex Connection = new(
        @"^(?<time>\d{4}/\d{2}/\d{2} \d{2}:\d{2}:\d{2})\s+UserConnect\s+SteamID\s*=\s*(?<id>STEAM_[01]:[01]:\d{1,10})(?=\s|$)",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    // The local dedicated server may write remote clients' identities into the same RevEmu log.
    public static bool HasLocalDedicatedServer()
    {
        foreach (var name in new[] { "srcds", "srcds_win64" })
        {
            var processes = Process.GetProcessesByName(name);
            var running = processes.Length > 0;
            foreach (var process in processes) process.Dispose();
            if (running) return true;
        }
        return false;
    }

    // Only read the selected installation's local client logs. No account secrets,
    // hardware identifiers, unrelated Steam accounts or remote requests are needed.
    public static GameIdentity? Read(string? installation)
    {
        var root = GameInstallation.Normalize(installation);
        if (root is null || !GameInstallation.IsValid(root)) return null;
        GameIdentity? latest = null;
        bool ambiguous = false;
        foreach (var relative in new[] { "rev-client.log", @"bin\x64\rev-client.log", @"bin\rev-client.log" })
        {
            try
            {
                using var stream = new FileStream(Path.Combine(root, relative), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                const int limit = 1024 * 1024;
                if (stream.Length > limit) stream.Seek(-limit, SeekOrigin.End);
                using var reader = new StreamReader(stream);
                if (stream.Position != 0) reader.ReadLine();
                while (reader.ReadLine() is { } line)
                {
                    if (line.Length > 4096) continue;
                    var match = Connection.Match(line);
                    if (!match.Success || !DateTime.TryParseExact(match.Groups["time"].Value, "yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) continue;
                    var id = match.Groups["id"].Value;
                    var parts = id.Split(':');
                    if (!uint.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var number)) continue;
                    var account = 2UL * number + (parts[1] == "1" ? 1UL : 0UL);
                    if (account == 0 || account > uint.MaxValue) continue;
                    var identity = new GameIdentity(id, (76561197960265728UL + account).ToString(CultureInfo.InvariantCulture), time, relative);
                    if (latest is null || time > latest.ObservedAt) { latest = identity; ambiguous = false; }
                    else if (time == latest.ObservedAt && latest.SteamId64 != identity.SteamId64) ambiguous = true;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return ambiguous ? null : latest;
    }
}
