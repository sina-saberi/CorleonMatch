namespace CorleonMatch.Application.Matches.Replays;

public sealed record DownloadTournamentReplayQuery(Guid TournamentId, Guid CaptureId, ReplayByteRangeRequest? Range = null,
    string? ExpectedSha256 = null);
