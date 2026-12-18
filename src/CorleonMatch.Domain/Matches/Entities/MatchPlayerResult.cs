namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchPlayerResult
{
    public required Guid AnalysisRevisionId { get; init; }
    public required Guid MapMatchId { get; init; }
    public required Guid MatchPlayerId { get; init; }
    public int? EligibleRounds { get; init; }
    public int? Kills { get; init; }
    public int? Deaths { get; init; }
    public int? Assists { get; init; }
    public int? Headshots { get; init; }
    public int? EffectiveEnemyDamage { get; init; }
    public int? EligibleShots { get; init; }
    public int? EnemyHitShots { get; init; }
    public required string CoverageJson { get; init; }
    public string? CombatBreakdownJson { get; init; }
}
