using CorleonMatch.Domain.Matches.Enums;

namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchCapture
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MatchAttemptId { get; init; }
    public required Guid MapMatchId { get; init; }
    public required string ManifestSha256 { get; init; }
    public required DateOnly CreatedDate { get; init; }
    public required TimeOnly CreatedTime { get; init; }
    public CaptureIntegrity Integrity { get; private set; } = CaptureIntegrity.Unverified;
    public string? BoundaryProvenanceJson { get; private set; }

    public void MarkValidated(CaptureIntegrity integrity, string provenanceJson)
    {
        if (Integrity != CaptureIntegrity.Unverified)
            throw new InvalidOperationException("Capture integrity has already been assessed.");
        if (integrity is not (CaptureIntegrity.Complete or CaptureIntegrity.Partial))
            throw new ArgumentOutOfRangeException(nameof(integrity));
        ArgumentException.ThrowIfNullOrWhiteSpace(provenanceJson);
        Integrity = integrity;
        BoundaryProvenanceJson = provenanceJson;
    }
}
