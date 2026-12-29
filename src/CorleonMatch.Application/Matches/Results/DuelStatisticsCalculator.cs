namespace CorleonMatch.Application.Matches.Results;

public sealed record DuelPair(string AttackerUserId, string VictimUserId, int Kills, int OpeningKills);
public sealed record DuelReport(string Status, IReadOnlyList<DuelPair> Pairs);

/// <summary>Aggregates verified map duel evidence using frozen roster identities.</summary>
public static class DuelStatisticsCalculator
{
    /// <summary>Returns complete tournament totals or an explicit unavailable status.</summary>
    public static DuelReport Build(IReadOnlyList<TournamentMapResult> maps, bool individual = false)
    {
        if (maps.Count == 0 || maps.Any(m => !m.Completed ||
            m.AnalysisStatus is "Pending" or "Processing" or "AwaitingUpload" or "NotCaptured"))
            return new("PendingAnalysis", []);

        var pairs = new List<DuelPair>();
        foreach (var map in maps)
        {
            if (map.Statistics?.Duels is not { } duels || map.Players.Count == 0)
                return new("IncompleteEvidence", []);
            var roster = map.Players.ToDictionary(p => p.MatchPlayerId);
            foreach (var duel in duels)
            {
                if (!roster.TryGetValue(duel.AttackerMatchPlayerId, out var attacker) ||
                    !roster.TryGetValue(duel.VictimMatchPlayerId, out var victim) ||
                    attacker.UserId == victim.UserId || !individual && attacker.Team == victim.Team)
                    return new("IncompleteEvidence", []);
                pairs.Add(new(attacker.UserId, victim.UserId, duel.Kills, duel.OpeningKills));
            }
        }

        return new("Complete", pairs.GroupBy(p => (p.AttackerUserId, p.VictimUserId))
            .Select(g => new DuelPair(g.Key.AttackerUserId, g.Key.VictimUserId,
                g.Sum(p => p.Kills), g.Sum(p => p.OpeningKills)))
            .OrderBy(p => p.AttackerUserId, StringComparer.Ordinal)
            .ThenBy(p => p.VictimUserId, StringComparer.Ordinal).ToArray());
    }

    /// <summary>Aggregates distinct historical maps across the caller's authorized report scope.</summary>
    public static DuelReport BuildGlobal(IReadOnlyList<HistoricalMapResult> history)
    {
        var maps = history.Where(h => h.Result.Completed && h.Result.MapMatchId != null)
            .GroupBy(h => h.Result.MapMatchId)
            .Select(g => g.First().Result).ToArray();
        return Build(maps);
    }

}