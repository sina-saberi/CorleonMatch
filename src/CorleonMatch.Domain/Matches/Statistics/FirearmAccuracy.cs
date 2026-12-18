namespace CorleonMatch.Domain.Matches.Statistics;

public sealed record FirearmDischarge(string Id, bool Eligible, bool? HitEnemy);

public static class FirearmAccuracy
{
    // Call only with actual, stable discharge IDs supplied by a verified source.
    // Damage observations must never be turned into synthetic discharge IDs.
    public static (int? Shots, int? Hits, string Status) Calculate(IReadOnlyList<FirearmDischarge> evidence, bool captured, bool complete)
    {
        if (!captured) return (null, null, "NotRecorded");
        if (!complete || evidence.Any(e => string.IsNullOrWhiteSpace(e.Id))) return (null, null, "IncompleteEvidence");
        var groups = evidence.GroupBy(e => e.Id).ToArray();
        if (groups.Any(g => g.Select(e => (e.Eligible, e.HitEnemy)).Distinct().Count() != 1)) return (null, null, "IncompleteEvidence");
        var shots = groups.Select(g => g.First()).Where(e => e.Eligible).ToArray();
        if (shots.Any(e => e.HitEnemy == null)) return (null, null, "IncompleteEvidence");
        return (shots.Length, shots.Count(e => e.HitEnemy == true), shots.Length == 0 ? "NoShots" : "Complete");
    }
}
