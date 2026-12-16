using CorleonMatch.Domain.Matches.Enums;

namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchAnalysisRevision
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MatchCaptureId { get; init; }
    public required Guid MapMatchId { get; init; }
    public required string InputFingerprint { get; init; }
    public required string ExtractorVersion { get; init; }
    public required int SchemaVersion { get; init; }
    public required string PolicyVersion { get; init; }
    public required DateOnly CreatedDate { get; init; }
    public required TimeOnly CreatedTime { get; init; }
    public AnalysisStatus Status { get; private set; } = AnalysisStatus.Pending;
    public Guid Version { get; private set; } = Guid.NewGuid();
    public int AttemptCount { get; private set; }
    public DateOnly? StartedDate { get; private set; }
    public TimeOnly? StartedTime { get; private set; }
    public DateOnly? FinishedDate { get; private set; }
    public TimeOnly? FinishedTime { get; private set; }
    public string? DiagnosticsJson { get; private set; }
    public string? ResultObjectKey { get; private set; }
}
