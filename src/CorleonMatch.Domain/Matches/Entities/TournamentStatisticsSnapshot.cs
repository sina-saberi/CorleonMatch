namespace CorleonMatch.Domain.Matches.Entities;

public sealed class TournamentStatisticsSnapshot
{
    public required string Id { get; init; }
    public required Guid TournamentId { get; init; }
    public required string FormulaVersion { get; init; }
    public required string ReportJson { get; init; }
    public required DateOnly CreatedDate { get; init; }
    public required TimeOnly CreatedTime { get; init; }
}
