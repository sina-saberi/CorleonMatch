namespace CorleonMatch.Application.Matches.Processing;

/// <summary>Exact captured world coordinates, never spatial-bin centers or interpolated samples.</summary>
public sealed record WorldPosition(double X, double Y, double Z);

/// <summary>An opening selected by the existing ordered official enemy-death calculation.
/// Null positions mean event-time spatial evidence could not be certified.</summary>
public sealed record OpeningDuelEvidence(int RoundSequence, int Tick, Guid AttackerMatchPlayerId,
    Guid VictimMatchPlayerId, string Weapon, WorldPosition? KillerPosition, WorldPosition? VictimPosition,
    int? CaptureSequence = null, int? CaptureTick = null);
