namespace CorleonMatch.Application.Matches.Processing;

public sealed record AdvancedPlayerStatistics(Guid MatchPlayerId, int? RoundsSurvived, int? LongestStreak,
    int? EnemyHeDamage, decimal? Rating, string FormulaVersion, int? OpeningKills = null, int? OpeningDeaths = null,
    int? BombDefuses = null, int? FriendlyFireDamage = null, int? TradeKills = null, int? FlashThrows = null,
    int? PurchaseSpending = null, IReadOnlyList<WeaponAccuracyEvidence>? WeaponAccuracy = null,
    IReadOnlyList<RoundPurchaseEvidence>? RoundPurchases = null, IReadOnlyList<SpatialEvidence>? Locations = null);
public sealed record WeaponAccuracyEvidence(string Weapon, string Side, int Shots, int Hits);
public sealed record RoundPurchaseEvidence(int RoundSequence, string Side, int Spending, bool Won, IReadOnlyList<PurchaseCategoryEvidence>? Categories);
public sealed record PurchaseCategoryEvidence(string Category, int Spending);
public sealed record SpatialEvidence(string Kind, int RoundSequence, string Side, int X, int Y, int Z, int Count);
public sealed record ClutchEvidence(Guid MatchPlayerId, Guid TournamentTeamId, string Team, string Side,
    int RoundSequence, int StartTick, int Opponents, string Outcome);
public sealed record PlantEvidence(Guid MatchPlayerId, Guid TournamentTeamId, string Team, string Side,
    int RoundSequence, int Tick);
public sealed record UtilityEvidence(string Kind, Guid? ThrowerId, Guid? TournamentTeamId, string? Side,
    Guid? AffectedPlayerId, int? RoundSequence, bool Official, int Tick, int Sequence,
    double? X, double? Y, double? Z, double? DurationParameter, double? MaximumAlpha,
    string AttributionStatus, string EvidenceStatus, string RawJson);
public sealed record ExtractedStatistics(string FormulaVersion, bool OrderedCombatComplete, bool PlantsComplete,
    IReadOnlyList<AdvancedPlayerStatistics> Players, IReadOnlyList<ClutchEvidence> Clutches,
    IReadOnlyList<PlantEvidence> Plants, IReadOnlyList<UtilityEvidence> Utility, string AccuracyStatus = "NotRecorded",
    IReadOnlyList<DuelEvidence>? Duels = null, BodyHitCoverage? BodyHits = null,
    IReadOnlyList<OpeningDuelEvidence>? OpeningDuels = null);

/// <summary>Verified directional enemy kills between two match roster players.
/// Opening kills are a subset of total kills in official rounds.</summary>
public sealed record DuelEvidence(Guid AttackerMatchPlayerId, Guid VictimMatchPlayerId,
    int Kills, int OpeningKills);
