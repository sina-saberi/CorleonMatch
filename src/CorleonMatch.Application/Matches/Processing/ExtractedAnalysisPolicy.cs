using System.Text.Json;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Statistics;

namespace CorleonMatch.Application.Matches.Processing;

// Validate the complete output before attaching normalized rows to the scoped unit of work.
// Extraction success is a draft artifact; it never grants competitive publication authority.
public static class ExtractedAnalysisPolicy
{
    public const string CurrentVersion = "tournament-statistics-v19";
    public static void Validate(ExtractionResult result, IReadOnlyList<MatchPlayer> roster)
    {
        if (string.IsNullOrWhiteSpace(result.ObjectKey) || result.Rounds.Count > 256 ||
            result.PlayerResults.Count != roster.Count ||
            result.Rounds.Select(x => x.Sequence).Distinct().Count() != result.Rounds.Count ||
            result.PlayerResults.Select(x => x.MatchPlayerId).Distinct().Count() != roster.Count)
            throw new InvalidDataException("Invalid analysis result shape.");
        var players = roster.Select(x => x.Id).ToHashSet();
        if (result.Statistics is { } advanced)
        {
            ValidateOpeningDuels(result, roster, advanced);
            if (advanced.Players.Count != roster.Count || advanced.Players.Select(p => p.MatchPlayerId).Distinct().Count() != roster.Count ||
                advanced.Players.Any(p => !players.Contains(p.MatchPlayerId) || p.RoundsSurvived < 0 || p.LongestStreak < 0 || p.EnemyHeDamage < 0 || p.Rating < 0) ||
                advanced.Clutches.Any(c => !players.Contains(c.MatchPlayerId) || c.Opponents is < 1 or > 5 || c.Outcome is not ("Won" or "Lost") ||
                    !result.Rounds.Any(r => r.Sequence == c.RoundSequence && r.Eligible)) ||
                advanced.Clutches.GroupBy(c => (c.MatchPlayerId, c.RoundSequence)).Any(g => g.Count() > 1) ||
                advanced.Plants.Any(p => !players.Contains(p.MatchPlayerId) || !result.Rounds.Any(r => r.Sequence == p.RoundSequence && r.Eligible)) ||
                advanced.Utility.Any(u => u.Official && !result.Rounds.Any(r => r.Eligible && r.Sequence == u.RoundSequence)))
                throw new InvalidDataException("Invalid advanced statistics.");
            foreach (var p in advanced.Players)
            {
                var totals = result.PlayerResults.Single(t => t.MatchPlayerId == p.MatchPlayerId);
                if (p.WeaponAccuracy is { } weaponAccuracy && (weaponAccuracy.Any(w => string.IsNullOrWhiteSpace(w.Weapon) || w.Side is not ("ct" or "t") || w.Shots < 0 || w.Hits < 0 || w.Hits > w.Shots) ||
                    weaponAccuracy.Select(w => (w.Weapon, w.Side)).Distinct().Count() != weaponAccuracy.Count ||
                    weaponAccuracy.Sum(w => w.Shots) != totals.EligibleShots || weaponAccuracy.Sum(w => w.Hits) != totals.EnemyHitShots))
                    throw new InvalidDataException("Invalid weapon accuracy totals.");
                if (p.RoundPurchases is { } purchases && (purchases.Count != totals.EligibleRounds || purchases.Sum(r => r.Spending) != p.PurchaseSpending ||
                    purchases.Select(r => r.RoundSequence).Distinct().Count() != purchases.Count || purchases.Any(r => r.Side is not ("ct" or "t") || r.Spending < 0 ||
                        !result.Rounds.Any(round => round.Eligible && round.Sequence == r.RoundSequence &&
                            r.Won == ((r.Side == "ct") == (round.Winner == round.CounterTerroristTeam))) ||
                        (r.Categories is { } categories && (categories.Any(c => c.Spending < 0) || categories.Sum(c => c.Spending) != r.Spending)))))
                    throw new InvalidDataException("Invalid round purchase evidence.");
                if (p.Locations is { } locations && locations.Any(l => l.Kind is not ("movement" or "killLocations" or "deathLocations") ||
                    l.Side is not ("ct" or "t") || l.Count <= 0 || Math.Abs((long)l.X) > 256 || Math.Abs((long)l.Y) > 256 || Math.Abs((long)l.Z) > 256 ||
                    !result.Rounds.Any(r => r.Eligible && r.Sequence == l.RoundSequence)))
                    throw new InvalidDataException("Invalid spatial evidence.");
                if (p.FormulaVersion != CorleonRating.Version || p.RoundsSurvived > totals.EligibleRounds ||
                    p.LongestStreak > totals.Kills || p.EnemyHeDamage > totals.EffectiveEnemyDamage ||
                    (p.OpeningKills is null) != (p.OpeningDeaths is null) || p.OpeningKills < 0 || p.OpeningDeaths < 0 ||
                    p.BombDefuses < 0 || (p.BombDefuses is not null && (totals.EligibleRounds is null || p.BombDefuses > totals.EligibleRounds)) ||
                    p.FriendlyFireDamage < 0 || (p.FriendlyFireDamage is not null && totals.EligibleRounds is null) ||
                    p.TradeKills < 0 || (p.TradeKills is not null && (totals.Kills is null || p.TradeKills > totals.Kills)) ||
                    p.FlashThrows < 0 || (p.FlashThrows is not null && totals.EligibleRounds is null) ||
                    p.PurchaseSpending < 0 || (p.PurchaseSpending is not null && totals.EligibleRounds is null) ||
                    (p.OpeningKills is not null && (totals.Kills is null || totals.Deaths is null || totals.EligibleRounds is null ||
                        p.OpeningKills > totals.Kills || p.OpeningDeaths > totals.Deaths || p.OpeningKills + p.OpeningDeaths > totals.EligibleRounds)) ||
                    p.Rating != CorleonRating.Calculate(totals.Kills, totals.EligibleRounds, totals.Assists, totals.EffectiveEnemyDamage, p.RoundsSurvived))
                    throw new InvalidDataException("Advanced totals or formula do not match their source inputs.");
            }
            if (advanced.Players.Any(p => p.OpeningKills is not null) &&
                (advanced.Players.Any(p => p.OpeningKills is null) ||
                 advanced.Players.Sum(p => p.OpeningKills) != advanced.Players.Sum(p => p.OpeningDeaths) ||
                 advanced.Players.Sum(p => p.OpeningKills) > result.Rounds.Count(r => r.Eligible)))
                throw new InvalidDataException("Invalid opening duel coverage.");
            ValidateDuels(result, roster, advanced);
            ValidateBodyHits(result, roster, advanced.BodyHits);
            if (advanced.AccuracyStatus is not ("Complete" or "NoShots" or "NotRecorded" or "IncompleteEvidence") ||
                (advanced.AccuracyStatus is "Complete" or "NoShots" && result.PlayerResults.Any(p => p.EligibleShots is null || p.EnemyHitShots is null)) ||
                (advanced.AccuracyStatus == "NoShots" && result.PlayerResults.Any(p => p.EligibleShots != 0 || p.EnemyHitShots != 0)) ||
                (advanced.AccuracyStatus is "NotRecorded" or "IncompleteEvidence" && result.PlayerResults.Any(p => p.EligibleShots is not null || p.EnemyHitShots is not null)) ||
                (advanced.AccuracyStatus == "Complete" && !result.PlayerResults.Any(p => p.EligibleShots > 0)))
                throw new InvalidDataException("Invalid firearm accuracy coverage.");
        }
        using var diagnostics = JsonDocument.Parse(result.DiagnosticsJson);
        var participationVerified = diagnostics.RootElement.TryGetProperty("participationVerified", out var participation) &&
            participation.ValueKind == JsonValueKind.True;
        var eligibleRoundCount = result.Rounds.Count(x => x.Eligible);
        foreach (var round in result.Rounds)
        {
            if (round.Sequence <= 0 || round.Segment < 0 || round.StartTick < 0 || round.EndTick < round.StartTick ||
                (round.Eligible && (round.StartTick is null || round.EndTick is null ||
                    round.Winner is not ("Alpha" or "Bravo") || round.CounterTerroristTeam is not ("Alpha" or "Bravo"))))
                throw new InvalidDataException("Invalid round result.");
            using var provenance = JsonDocument.Parse(round.ProvenanceJson);
        }
        foreach (var player in result.PlayerResults)
        {
            if (!players.Contains(player.MatchPlayerId) || player.EligibleRounds < 0 || player.Kills < 0 ||
                player.Deaths < 0 || player.Assists < 0 || player.Headshots < 0 || player.EffectiveEnemyDamage < 0 ||
                player.EligibleShots < 0 || player.EnemyHitShots < 0 || player.Headshots > player.Kills ||
                player.EnemyHitShots > player.EligibleShots ||
                (player.EligibleRounds is not null && (player.EligibleRounds > eligibleRoundCount ||
                    !participationVerified && player.EligibleRounds != eligibleRoundCount)) ||
                (player.EligibleRounds == 0 && (player.Kills > 0 || player.Deaths > 0 || player.Assists > 0 ||
                    player.Headshots > 0 || player.EffectiveEnemyDamage > 0 || player.EligibleShots > 0 || player.EnemyHitShots > 0)) ||
                (player.EligibleRounds is null && (player.Kills is not null || player.Deaths is not null ||
                    player.Assists is not null || player.Headshots is not null || player.EffectiveEnemyDamage is not null)) ||
                (player.Headshots is not null && player.Kills is null) ||
                (player.EnemyHitShots is not null && player.EligibleShots is null))
                throw new InvalidDataException("Invalid player result.");
            using var coverage = JsonDocument.Parse(player.CoverageJson);
            if (player.CombatBreakdown is { } breakdown)
            {
                static bool InvalidWeapons(IReadOnlyList<PlayerWeaponResult> weapons) =>
                    weapons.Select(w => w.Weapon).Distinct(StringComparer.Ordinal).Count() != weapons.Count ||
                    weapons.Any(w => string.IsNullOrWhiteSpace(w.Weapon) || w.Weapon.Length > 128 ||
                        w.Kills < 0 || w.Headshots < 0 || w.Headshots > w.Kills);
                if (player.Kills is null || player.Deaths is null || player.Headshots is null ||
                    breakdown.Sides.Count != 2 || breakdown.Sides.Select(s => s.Side).Distinct().Count() != 2 ||
                    breakdown.Sides.Any(s => s.Side is not ("ct" or "t") || s.Rounds < 0 || s.Kills < 0 ||
                        s.Deaths < 0 || s.Headshots < 0 || (s.Rounds == 0 && (s.Kills != 0 || s.Deaths != 0 || s.Headshots != 0)) || InvalidWeapons(s.Weapons) ||
                        s.Weapons.Sum(w => w.Kills) != s.Kills || s.Weapons.Sum(w => w.Headshots) != s.Headshots) ||
                    InvalidWeapons(breakdown.Weapons) ||
                    breakdown.Weapons.Sum(w => w.Kills) != player.Kills ||
                    breakdown.Weapons.Sum(w => w.Headshots) != player.Headshots ||
                    breakdown.Sides.Sum(s => s.Rounds) != player.EligibleRounds ||
                    breakdown.Sides.Sum(s => s.Kills) != player.Kills ||
                    breakdown.Sides.Sum(s => s.Deaths) != player.Deaths ||
                    breakdown.Sides.Sum(s => s.Headshots) != player.Headshots ||
                    !breakdown.Weapons.OrderBy(w => w.Weapon).SequenceEqual(breakdown.Sides.SelectMany(s => s.Weapons)
                        .GroupBy(w => w.Weapon).OrderBy(g => g.Key)
                        .Select(g => new PlayerWeaponResult(g.Key, g.Sum(w => w.Kills), g.Sum(w => w.Headshots)))))
                    throw new InvalidDataException("Invalid combat breakdown.");
            }
        }
    }

    /// <summary>Rejects body observations outside the frozen roster, eligible rounds or verified HP totals.</summary>
    private static void ValidateBodyHits(ExtractionResult result, IReadOnlyList<MatchPlayer> roster, BodyHitCoverage? body)
    {
        if (body is null) return; // Historical revisions predate body evidence.
        if (body.HitStatus is not ("Complete" or "IncompleteEvidence") ||
            body.DamageStatus is not ("Complete" or "IncompleteEvidence") ||
            body.HitStatus != "Complete" && (body.Hits.Count != 0 || body.DamageStatus == "Complete"))
            throw new InvalidDataException("Invalid body evidence coverage.");
        var teams = roster.ToDictionary(p => p.Id, p => p.TournamentTeamId);
        if (body.Hits.Any(h => !teams.ContainsKey(h.AttackerMatchPlayerId) || !teams.ContainsKey(h.VictimMatchPlayerId) ||
            teams[h.AttackerMatchPlayerId] == teams[h.VictimMatchPlayerId] || h.Hits <= 0 ||
            !BodyRegions.All.Contains(h.Region) || string.IsNullOrWhiteSpace(h.Weapon) || h.Weapon.Length > 128 ||
            h.EffectiveEnemyDamage < 0 || (body.DamageStatus == "Complete") != (h.EffectiveEnemyDamage is not null) ||
            !result.Rounds.Any(r => r.Eligible && r.Sequence == h.RoundSequence)) ||
            body.Hits.GroupBy(h => (h.AttackerMatchPlayerId, h.VictimMatchPlayerId, h.RoundSequence, h.Weapon, h.Region)).Any(g => g.Count() > 1))
            throw new InvalidDataException("Invalid body hit evidence.");
        if (body.DamageStatus == "Complete" && result.PlayerResults.Any(p =>
            p.EffectiveEnemyDamage is null || body.Hits.Where(h => h.AttackerMatchPlayerId == p.MatchPlayerId)
                .Sum(h => h.EffectiveEnemyDamage) != p.EffectiveEnemyDamage))
            throw new InvalidDataException("Body damage does not match verified enemy damage.");
    }

    /// <summary>Checks selected official events, paired coordinates and existing opening totals.</summary>
    private static void ValidateOpeningDuels(ExtractionResult result, IReadOnlyList<MatchPlayer> roster, ExtractedStatistics advanced)
    {
        if (advanced.OpeningDuels is not { } events) return;
        var teams = roster.ToDictionary(p => p.Id, p => p.TournamentTeamId);
        static bool Valid(WorldPosition p) => new[] { p.X, p.Y, p.Z }.All(v => double.IsFinite(v) && Math.Abs(v) <= 32768);
        if (events.Select(e => e.RoundSequence).Distinct().Count() != events.Count || events.Any(e =>
            !teams.ContainsKey(e.AttackerMatchPlayerId) || !teams.ContainsKey(e.VictimMatchPlayerId) ||
            teams[e.AttackerMatchPlayerId] == teams[e.VictimMatchPlayerId] || string.IsNullOrWhiteSpace(e.Weapon) ||
            !result.Rounds.Any(r => r.Eligible && r.Sequence == e.RoundSequence && e.Tick >= r.StartTick && e.Tick <= r.EndTick) ||
            (e.KillerPosition is null) != (e.VictimPosition is null) ||
            (e.KillerPosition is null) != (e.CaptureSequence is null) ||
            (e.CaptureSequence is null) != (e.CaptureTick is null) || e.CaptureSequence <= 0 || e.CaptureTick < 0 ||
            e.KillerPosition is { } k && !Valid(k) || e.VictimPosition is { } v && !Valid(v)) ||
            advanced.Players.Any(p => p.OpeningKills is null || p.OpeningDeaths is null ||
                events.Count(e => e.AttackerMatchPlayerId == p.MatchPlayerId) != p.OpeningKills ||
                events.Count(e => e.VictimMatchPlayerId == p.MatchPlayerId) != p.OpeningDeaths))
            throw new InvalidDataException("Invalid opening duel evidence.");
    }

    /// <summary>Checks directional enemy kill evidence against the frozen roster and verified totals.</summary>
    private static void ValidateDuels(ExtractionResult result, IReadOnlyList<MatchPlayer> roster, ExtractedStatistics advanced)
    {
        if (advanced.Duels is not { } duels) return;
        var teams = roster.ToDictionary(p => p.Id, p => p.TournamentTeamId);
        if (duels.Select(d => (d.AttackerMatchPlayerId, d.VictimMatchPlayerId)).Distinct().Count() != duels.Count ||
            duels.Any(d => !teams.ContainsKey(d.AttackerMatchPlayerId) || !teams.ContainsKey(d.VictimMatchPlayerId) ||
                teams[d.AttackerMatchPlayerId] == teams[d.VictimMatchPlayerId] ||
                d.Kills <= 0 || d.OpeningKills < 0 || d.OpeningKills > d.Kills))
            throw new InvalidDataException("Invalid duel evidence.");

        foreach (var player in advanced.Players)
        {
            var totals = result.PlayerResults.Single(p => p.MatchPlayerId == player.MatchPlayerId);
            var outgoing = duels.Where(d => d.AttackerMatchPlayerId == player.MatchPlayerId).ToArray();
            var incoming = duels.Where(d => d.VictimMatchPlayerId == player.MatchPlayerId).ToArray();
            if (totals.Kills is null || totals.Deaths is null ||
                outgoing.Sum(d => d.Kills) != totals.Kills || incoming.Sum(d => d.Kills) > totals.Deaths ||
                outgoing.Sum(d => d.OpeningKills) != player.OpeningKills ||
                incoming.Sum(d => d.OpeningKills) != player.OpeningDeaths)
                throw new InvalidDataException("Duel totals do not match verified player statistics.");
        }
    }

}
