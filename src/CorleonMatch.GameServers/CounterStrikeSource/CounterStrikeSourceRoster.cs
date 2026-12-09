using System.Globalization;

namespace CorleonMatch.GameServers.CounterStrikeSource;

public sealed record ObservedPlayerSide(string GameId, int Team);

public static class CounterStrikeSourceRoster
{
    // Reject incomplete or ambiguous snapshots. Team numbers are Source engine values:
    // 0 unassigned, 1 spectator, 2 terrorist, 3 counter-terrorist.
    public static IReadOnlyList<ObservedPlayerSide> Parse(string response)
    {
        var players = new List<ObservedPlayerSide>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ended = false;
        foreach (var raw in response.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (ended || !line.StartsWith("CMR1 ", StringComparison.Ordinal))
                throw new InvalidOperationException("Unrecognized roster response.");
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 3 || !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                throw new InvalidOperationException("Malformed roster response.");
            if (fields[1] == "END")
            {
                if (value != players.Count) throw new InvalidOperationException("Incomplete roster response.");
                ended = true;
                continue;
            }
            var id = fields[1];
            if (id.Length != 17 || !ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var numeric) ||
                numeric <= 76561197960265728UL || numeric > 76561197960265728UL + uint.MaxValue ||
                value is < 0 or > 3 || !seen.Add(id) || players.Count >= 64)
                throw new InvalidOperationException("Invalid or ambiguous roster identity.");
            players.Add(new(id, value));
        }
        if (!ended) throw new InvalidOperationException("Roster terminator missing.");
        return players.AsReadOnly();
    }
}
