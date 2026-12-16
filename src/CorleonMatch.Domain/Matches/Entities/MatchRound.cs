using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchRound
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid AnalysisRevisionId { get; init; }
    public required int Sequence { get; init; }
    public required int Segment { get; init; }
    public int? StartTick { get; init; }
    public int? EndTick { get; init; }
    public required bool Eligible { get; init; }
    public TeamSide? CounterTerroristTeam { get; init; }
    public TeamSide? Winner { get; init; }
    public string? Reason { get; init; }
    public required string ProvenanceJson { get; init; }
}
