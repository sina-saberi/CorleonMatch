namespace CorleonMatch.Application.Matches.Replays;

public sealed record TournamentReplay(Guid CaptureId, Guid TournamentMapId, string MapName, int MapIndex,
    long Bytes, string Sha256, DateOnly CreatedDate, TimeOnly CreatedTime);
public sealed record ReplayRosterPlayer(Guid TournamentMapId, string UserId, string Name, string? SteamId64, bool IsBot, string Team);
public sealed record TournamentReplayCatalog(Guid TournamentId, string TournamentName,
    IReadOnlyList<TournamentReplay> Replays, IReadOnlyList<ReplayRosterPlayer> Players);

public interface ITournamentReplayStorage
{
    Task<TournamentReplayDownload?> OpenAsync(string key, CancellationToken token);
}

public sealed record TournamentReplayDownload(Stream Content, IDisposable Owner) : IDisposable
{
    public void Dispose() => Owner.Dispose();
}

public sealed record TournamentReplayDownloadResult(TournamentReplayDownload? Download, long Bytes);
