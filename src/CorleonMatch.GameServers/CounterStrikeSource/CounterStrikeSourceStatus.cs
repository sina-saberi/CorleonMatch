using System.Globalization;
using System.Text.RegularExpressions;

namespace CorleonMatch.GameServers.CounterStrikeSource;

// Only active, unambiguous human identities are positive connection evidence.
// Source status does not contain CT/T, and is not proof of account ownership.
public static class CounterStrikeSourceStatus
{
    private static readonly Regex Row = new(
        @"^\s*#\s*(?<userid>\d+)\s+""[^\r\n]*""\s+(?<id>STEAM_[01]:[01]:\d{1,10})\s+\S+\s+\d+\s+\d+\s+active(?:\s|$)",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static IReadOnlyList<string> ActiveGameIds(string status)
    {
        if (!status.Contains("uniqueid", StringComparison.OrdinalIgnoreCase) ||
            !status.Contains("players", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unrecognized server status response.");

        var ids = new List<string>();
        foreach (var line in status.Split('\n'))
        {
            if (line.Length > 4096) continue;
            var match = Row.Match(line);
            if (!match.Success) continue;
            var parts = match.Groups["id"].Value.Split(':');
            if (!uint.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var number)) continue;
            var account = 2UL * number + (parts[1] == "1" ? 1UL : 0UL);
            if (account == 0 || account > uint.MaxValue) continue;
            ids.Add((76561197960265728UL + account).ToString(CultureInfo.InvariantCulture));
        }

        return ids.GroupBy(id => id, StringComparer.Ordinal)
            .Where(group => group.Count() == 1).Select(group => group.Key).ToArray();
    }
}
