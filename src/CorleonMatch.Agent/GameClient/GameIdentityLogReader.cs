using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Reads game identity evidence from logs.</summary>
public sealed record GameIdentity(string SteamId, string SteamId64, DateTime ObservedAt, string Source);

internal static class GameIdentityLogReader
{
    private static readonly Regex Connection = new(
        @"^(?<time>\d{4}/\d{2}/\d{2} \d{2}:\d{2}:\d{2})\s+UserConnect\s+SteamID\s*=\s*(?<id>STEAM_[01]:[01]:\d{1,10})(?=\s|$)",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static GameIdentity? Read(IEnumerable<string> paths)
    {
        GameIdentity? latest = null;
        string? observedAccount = null;
        foreach (var path in paths)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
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
                    var identity = new GameIdentity(id, (76561197960265728UL + account).ToString(CultureInfo.InvariantCulture), time, Path.GetFileName(path));
                    if (observedAccount is not null && observedAccount != identity.SteamId64) return null;
                    observedAccount = identity.SteamId64;
                    if (latest is null || time > latest.ObservedAt) latest = identity;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return latest;
    }
}
