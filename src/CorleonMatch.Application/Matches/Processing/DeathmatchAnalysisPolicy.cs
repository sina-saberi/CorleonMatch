using System.Text.Json;
using CorleonMatch.Domain.Matches.Entities;

namespace CorleonMatch.Application.Matches.Processing;

/// <summary>Validates individual session evidence without manufacturing competitive rounds.</summary>
public static class DeathmatchAnalysisPolicy
{
    public const string Version = "deathmatch-v1";

    public static void Validate(ExtractionResult result, IReadOnlyList<MatchPlayer> roster)
    {
        var ids = roster.Select(p => p.Id).ToHashSet();
        var stats = result.Statistics ?? throw new InvalidDataException("Deathmatch statistics missing.");
        if (string.IsNullOrWhiteSpace(result.ObjectKey) || result.Rounds.Count != 0 ||
            stats.FormulaVersion != Version || stats.OrderedCombatComplete || stats.PlantsComplete ||
            stats.Clutches.Count != 0 || stats.Plants.Count != 0 || stats.Utility.Count != 0 ||
            stats.OpeningDuels is not null ||
            result.PlayerResults.Count != ids.Count || !result.PlayerResults.Select(p => p.MatchPlayerId).ToHashSet().SetEquals(ids) ||
            stats.Players.Count != ids.Count || !stats.Players.Select(p => p.MatchPlayerId).ToHashSet().SetEquals(ids))
            throw new InvalidDataException("Invalid Deathmatch report scope.");
        using var diagnostics = JsonDocument.Parse(result.DiagnosticsJson);
        foreach (var p in result.PlayerResults)
        {
            var advanced = stats.Players.Single(a => a.MatchPlayerId == p.MatchPlayerId);
            if (p.EligibleRounds is not null || p.Assists is not null || p.Kills is null or < 0 ||
                p.Deaths is null or < 0 || p.Headshots is null or < 0 || p.Headshots > p.Kills ||
                p.EffectiveEnemyDamage is null or < 0 || p.EligibleShots < 0 || p.EnemyHitShots < 0 ||
                (p.EligibleShots is null) != (p.EnemyHitShots is null) || p.EnemyHitShots > p.EligibleShots ||
                advanced.FormulaVersion != Version || advanced.Rating is not null || advanced.RoundsSurvived is not null ||
                advanced.OpeningKills is not null || advanced.OpeningDeaths is not null ||
                advanced.LongestStreak is null or < 0 || advanced.LongestStreak > p.Kills ||
                p.CombatBreakdown is not { } weapons || weapons.Sides.Count != 0 ||
                weapons.Weapons.Any(w => string.IsNullOrWhiteSpace(w.Weapon) || w.Kills < 0 || w.Headshots < 0 || w.Headshots > w.Kills) ||
                weapons.Weapons.Select(w => w.Weapon).Distinct().Count() != weapons.Weapons.Count ||
                weapons.Weapons.Sum(w => w.Kills) != p.Kills || weapons.Weapons.Sum(w => w.Headshots) != p.Headshots)
                throw new InvalidDataException("Invalid Deathmatch player totals.");
            using var coverage = JsonDocument.Parse(p.CoverageJson);
            if (advanced.Locations is not { } locations || locations.Any(l =>
                    l.Kind is not ("killLocations" or "deathLocations") || l.RoundSequence != 0 ||
                    l.Side is not ("ct" or "t") || l.Count <= 0 ||
                    Math.Abs((long)l.X) > 256 || Math.Abs((long)l.Y) > 256 || Math.Abs((long)l.Z) > 256) ||
                locations.Where(l => l.Kind == "killLocations").Sum(l => l.Count) != p.Kills ||
                locations.Where(l => l.Kind == "deathLocations").Sum(l => l.Count) > p.Deaths)
                throw new InvalidDataException("Invalid Deathmatch locations.");
        }
        var duels = stats.Duels ?? throw new InvalidDataException("Missing Deathmatch duels.");
        if (duels.Any(d => !ids.Contains(d.AttackerMatchPlayerId) || !ids.Contains(d.VictimMatchPlayerId) ||
                d.AttackerMatchPlayerId == d.VictimMatchPlayerId || d.Kills <= 0 || d.OpeningKills != 0) ||
            duels.Select(d => (d.AttackerMatchPlayerId, d.VictimMatchPlayerId)).Distinct().Count() != duels.Count ||
            result.PlayerResults.Any(p => duels.Where(d => d.AttackerMatchPlayerId == p.MatchPlayerId).Sum(d => d.Kills) != p.Kills ||
                duels.Where(d => d.VictimMatchPlayerId == p.MatchPlayerId).Sum(d => d.Kills) > p.Deaths))
            throw new InvalidDataException("Invalid Deathmatch duel totals.");
        var body = stats.BodyHits ?? throw new InvalidDataException("Missing Deathmatch body evidence.");
        if (body.HitStatus != "Complete" || body.DamageStatus != "Complete" ||
            body.Hits.Any(h => !ids.Contains(h.AttackerMatchPlayerId) || !ids.Contains(h.VictimMatchPlayerId) ||
                h.AttackerMatchPlayerId == h.VictimMatchPlayerId || h.RoundSequence != 0 || h.Hits <= 0 ||
                !BodyRegions.All.Contains(h.Region) || string.IsNullOrWhiteSpace(h.Weapon) || h.EffectiveEnemyDamage is null or < 0) ||
            body.Hits.GroupBy(h => (h.AttackerMatchPlayerId, h.VictimMatchPlayerId, h.Weapon, h.Region)).Any(g => g.Count() > 1) ||
            result.PlayerResults.Any(p => body.Hits.Where(h => h.AttackerMatchPlayerId == p.MatchPlayerId).Sum(h => h.EffectiveEnemyDamage) != p.EffectiveEnemyDamage))
            throw new InvalidDataException("Invalid Deathmatch body totals.");
        if (stats.AccuracyStatus is not ("Complete" or "NoShots" or "IncompleteEvidence") ||
            result.PlayerResults.Any(p => (stats.AccuracyStatus == "IncompleteEvidence") != (p.EligibleShots is null)) ||
            stats.AccuracyStatus == "NoShots" && result.PlayerResults.Any(p => p.EligibleShots != 0 || p.EnemyHitShots != 0) ||
            stats.AccuracyStatus == "Complete" && !result.PlayerResults.Any(p => p.EligibleShots > 0))
            throw new InvalidDataException("Invalid Deathmatch accuracy coverage.");
    }
}
