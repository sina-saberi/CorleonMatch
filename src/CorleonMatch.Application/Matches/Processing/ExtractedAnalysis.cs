namespace CorleonMatch.Application.Matches.Processing;

public sealed record ExtractedRound(
    int Sequence, int Segment, int? StartTick, int? EndTick, bool Eligible,
    string? CounterTerroristTeam, string? Winner, string? Reason, string ProvenanceJson);

public sealed record ExtractedPlayerResult(
    Guid MatchPlayerId, int? EligibleRounds, int? Kills, int? Deaths, int? Assists,
    int? Headshots, int? EffectiveEnemyDamage, int? EligibleShots, int? EnemyHitShots,
    string CoverageJson, PlayerCombatBreakdown? CombatBreakdown = null);

public sealed record PlayerWeaponResult(string Weapon, int Kills, int Headshots);
public sealed record PlayerSideResult(string Side, int Rounds, int Kills, int Deaths, int Headshots,
    IReadOnlyList<PlayerWeaponResult> Weapons);
public sealed record PlayerCombatBreakdown(IReadOnlyList<PlayerWeaponResult> Weapons,
    IReadOnlyList<PlayerSideResult> Sides);
