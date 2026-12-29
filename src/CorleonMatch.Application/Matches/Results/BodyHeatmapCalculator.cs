using CorleonMatch.Application.Matches.Processing;

namespace CorleonMatch.Application.Matches.Results;

/// <summary>Region counts and fractions of all recorded eligible enemy observations, including non-body buckets.</summary>
public sealed record BodyRegionStatistics(string Region, int? Hits, decimal? HitPercentage,
    int? EffectiveEnemyDamage, decimal? DamagePercentage);
/// <summary>Selected tournament body statistics with independent evidence states for hits and HP damage.</summary>
public sealed record BodyHeatmapReport(string HitStatus, string DamageStatus, int? TotalHits,
    int? TotalDamage, IReadOnlyList<BodyRegionStatistics> Regions);

/// <summary>Combines immutable revision evidence, applying filters before calculating denominators.</summary>
public static class BodyHeatmapCalculator
{
    /// <summary>Returns verified zeros only when every selected map has complete evidence.</summary>
    public static BodyHeatmapReport Build(IReadOnlyList<TournamentMapResult> source, Guid? mapId = null,
        string? team = null, string? player = null, string? weapon = null)
    {
        var maps = source.Where(m => mapId is null || m.TournamentMapId == mapId).ToArray();
        var hitStatus = Status(maps, false);
        var damageStatus = Status(maps, true);
        var observations = maps.SelectMany(m =>
        {
            var roster = m.Players.ToDictionary(p => p.MatchPlayerId);
            return (m.Statistics?.BodyHits?.Hits ?? []).Where(h =>
                roster.TryGetValue(h.AttackerMatchPlayerId, out var attacker) &&
                roster.TryGetValue(h.VictimMatchPlayerId, out var victim) &&
                attacker.UserId != victim.UserId &&
                (m.Statistics?.FormulaVersion == DeathmatchAnalysisPolicy.Version || attacker.Team != victim.Team) &&
                (m.Statistics?.FormulaVersion == DeathmatchAnalysisPolicy.Version || m.Rounds.Any(r => r.Sequence == h.RoundSequence && r.Eligible)) &&
                (team is null || attacker.Team == team) && (player is null || attacker.UserId == player) &&
                (weapon is null || h.Weapon == weapon));
        }).ToArray();
        int? totalHits = hitStatus == "Complete" ? observations.Sum(h => h.Hits) : null;
        int? totalDamage = damageStatus == "Complete" ? observations.Sum(h => h.EffectiveEnemyDamage!.Value) : null;
        var regions = BodyRegions.All.Select(region =>
        {
            var selected = observations.Where(h => h.Region == region).ToArray();
            int? hits = totalHits is null ? null : selected.Sum(h => h.Hits);
            int? damage = totalDamage is null ? null : selected.Sum(h => h.EffectiveEnemyDamage!.Value);
            return new BodyRegionStatistics(region, hits, totalHits > 0 ? (decimal)hits!.Value / totalHits.Value : null,
                damage, totalDamage > 0 ? (decimal)damage!.Value / totalDamage.Value : null);
        }).ToArray();
        return new(hitStatus, damageStatus, totalHits, totalDamage, regions);
    }

    /// <summary>A missing selected map or old revision cannot establish a zero observation count.</summary>
    private static string Status(IReadOnlyList<TournamentMapResult> maps, bool damage)
    {
        if (maps.Count == 0) return "NotRecorded";
        if (maps.Any(m => !m.Completed || m.AnalysisStatus is "Pending" or "Processing" or "AwaitingUpload" or "NotCaptured"))
            return "PendingAnalysis";
        if (maps.Any(m => m.Statistics?.BodyHits is null)) return "NotRecorded";
        return maps.All(m => (damage ? m.Statistics!.BodyHits!.DamageStatus : m.Statistics!.BodyHits!.HitStatus) == "Complete")
            ? "Complete" : "IncompleteEvidence";
    }
}
