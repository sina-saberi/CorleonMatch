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
    public string? StatisticsJson { get; private set; }

    public void ReserveReprocessing()
    {
        if (Status is AnalysisStatus.Pending or AnalysisStatus.Processing)
            throw new InvalidOperationException("Analysis is still active.");
        Version = Guid.NewGuid();
    }

    public void RecordReprocessing(Guid sourceRevisionId, string requestedBy, Guid requestId)
    {
        if (Status != AnalysisStatus.Pending || AttemptCount != 0)
            throw new InvalidOperationException("Only a new revision may record its request.");
        // Keep the request envelope through subsequent diagnostics updates.
        DiagnosticsJson = System.Text.Json.JsonSerializer.Serialize(new { request = new { sourceRevisionId, requestedBy, requestId } });
    }

    public void Begin(DateTime utcNow)
    {
        if (Status != AnalysisStatus.Pending)
            throw new InvalidOperationException("Only pending analysis can begin.");
        Status = AnalysisStatus.Processing;
        AttemptCount++;
        StartedDate = DateOnly.FromDateTime(utcNow);
        StartedTime = TimeOnly.FromDateTime(utcNow);
        FinishedDate = null;
        FinishedTime = null;
        Version = Guid.NewGuid();
    }

    public void Recover(DateTime utcNow)
    {
        if (Status != AnalysisStatus.Processing || StartedDate is null || StartedTime is null ||
            StartedDate.Value.ToDateTime(StartedTime.Value) > utcNow.AddMinutes(-15))
            throw new InvalidOperationException("Analysis lease has not expired.");
        Status = AttemptCount >= 3 ? AnalysisStatus.Failed : AnalysisStatus.Pending;
        SetDiagnostics("{\"reason\":\"Expired processing lease\"}");
        if (Status == AnalysisStatus.Failed)
        {
            FinishedDate = DateOnly.FromDateTime(utcNow);
            FinishedTime = TimeOnly.FromDateTime(utcNow);
        }
        Version = Guid.NewGuid();
    }

    public void Finish(DateTime utcNow, string objectKey, string diagnostics, string? statisticsJson = null)
    {
        DemandProcessing();
        ArgumentException.ThrowIfNullOrWhiteSpace(objectKey);
        ResultObjectKey = objectKey;
        StatisticsJson = statisticsJson;
        SetDiagnostics(diagnostics);
        Status = AnalysisStatus.Succeeded;
        Complete(utcNow);
    }

    public void Fail(DateTime utcNow, string diagnostics)
    {
        DemandProcessing();
        SetDiagnostics(diagnostics);
        Status = AnalysisStatus.Failed;
        Complete(utcNow);
    }

    public void DiscardMissingInput(DateTime utcNow)
    {
        if (Status != AnalysisStatus.Pending)
            throw new InvalidOperationException("Only pending analysis can be discarded.");
        SetDiagnostics("{\"reason\":\"A required recording or manifest was removed.\"}");
        Status = AnalysisStatus.Failed;
        Complete(utcNow);
    }

    private void SetDiagnostics(string diagnostics)
    {
        if (DiagnosticsJson is not null)
        {
            using var previous = System.Text.Json.JsonDocument.Parse(DiagnosticsJson);
            if (previous.RootElement.TryGetProperty("request", out var request))
            {
                using var current = System.Text.Json.JsonDocument.Parse(diagnostics);
                DiagnosticsJson = System.Text.Json.JsonSerializer.Serialize(new { request, analysis = current.RootElement });
                return;
            }
        }
        DiagnosticsJson = diagnostics;
    }

    private void DemandProcessing()
    {
        if (Status != AnalysisStatus.Processing)
            throw new InvalidOperationException("Analysis is not processing.");
    }

    private void Complete(DateTime now)
    {
        FinishedDate = DateOnly.FromDateTime(now);
        FinishedTime = TimeOnly.FromDateTime(now);
        Version = Guid.NewGuid();
    }
}
