namespace CorleonMatch.Application.Matches.Results;

public static class MapHeatmapCalculator
{
    public static MapHeatmapReport Build(IReadOnlyList<TournamentMapResult> source, GetTournamentMapHeatmap query)
    {
        var maps = source.Where(m => query.MapId is null || m.TournamentMapId == query.MapId).ToArray();
        if (maps.Length == 0) return new("NotRecorded", 128, 0, 0, null, []);
        var entries = maps.SelectMany(m => m.Players
            .Where(p => (query.Team is null || p.Team == query.Team) && (query.Player is null || p.UserId == query.Player))
            .Select(p => (Map: m, Locations: m.Statistics?.Players.SingleOrDefault(a => a.MatchPlayerId == p.MatchPlayerId)?.Locations))).ToArray();
        var covered = entries.Count(e => e.Locations is not null);
        if (maps.Any(m => !m.Completed || m.AnalysisStatus is "Pending" or "Processing" or "AwaitingUpload" or "NotCaptured"))
            return new("PendingAnalysis", 128, covered, entries.Length, null, []);
        // Unknown evidence must not appear as a complete or verified empty heatmap.
        if (maps.Any(m => m.Statistics is null) || covered != entries.Length)
            return new("NotRecorded", 128, covered, entries.Length, null, []);
        var kind = query.Mode == "Deaths" ? "deathLocations" : "killLocations";
        var cells = entries.SelectMany(e => e.Locations!
            .Where(l => l.Kind == kind && (e.Map.Statistics?.FormulaVersion == CorleonMatch.Application.Matches.Processing.DeathmatchAnalysisPolicy.Version ||
                e.Map.Rounds.Any(r => r.Eligible && r.Sequence == l.RoundSequence)) &&
                (query.Side is null || string.Equals(l.Side, query.Side, StringComparison.OrdinalIgnoreCase))))
            .GroupBy(l => (l.X, l.Y)).Select(g => new MapHeatmapCell(g.Key.X, g.Key.Y, g.Sum(l => l.Count)))
            .OrderBy(c => c.X).ThenBy(c => c.Y).ToArray();
        return new("Complete", 128, covered, entries.Length, cells.Sum(c => c.Count), cells);
    }
}
