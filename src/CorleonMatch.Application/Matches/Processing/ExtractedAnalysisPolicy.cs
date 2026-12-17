using System.Text.Json;
using CorleonMatch.Domain.Matches.Entities;

namespace CorleonMatch.Application.Matches.Processing;

// Validate the complete output before attaching normalized rows to the scoped unit of work.
// Extraction success is a draft artifact; it never grants competitive publication authority.
public static class ExtractedAnalysisPolicy
{
    public static void Validate(ExtractionResult result, IReadOnlyList<MatchPlayer> roster)
    {
        if (string.IsNullOrWhiteSpace(result.ObjectKey) || result.Rounds.Count > 256 ||
            result.PlayerResults.Count != roster.Count ||
            result.Rounds.Select(x => x.Sequence).Distinct().Count() != result.Rounds.Count ||
            result.PlayerResults.Select(x => x.MatchPlayerId).Distinct().Count() != roster.Count)
            throw new InvalidDataException("Invalid analysis result shape.");
        var players = roster.Select(x => x.Id).ToHashSet();
        using var diagnostics = JsonDocument.Parse(result.DiagnosticsJson);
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
                (player.EligibleRounds is not null && player.EligibleRounds != result.Rounds.Count(x => x.Eligible)) ||
                (player.EligibleRounds is null && (player.Kills is not null || player.Deaths is not null ||
                    player.Assists is not null || player.Headshots is not null || player.EffectiveEnemyDamage is not null)) ||
                (player.Headshots is not null && player.Kills is null) ||
                (player.EnemyHitShots is not null && player.EligibleShots is null))
                throw new InvalidDataException("Invalid player result.");
            using var coverage = JsonDocument.Parse(player.CoverageJson);
        }
    }
}
