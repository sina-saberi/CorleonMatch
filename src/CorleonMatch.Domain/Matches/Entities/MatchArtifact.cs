using CorleonMatch.Domain.Matches.Enums;

namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchArtifact
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MatchCaptureId { get; init; }
    public required MatchArtifactRole Role { get; init; }
    public required int Ordinal { get; init; }
    public required string ObjectKey { get; init; }
    public required long Bytes { get; init; }
    public required string Sha256 { get; init; }
    public required string ContentType { get; init; }
}
