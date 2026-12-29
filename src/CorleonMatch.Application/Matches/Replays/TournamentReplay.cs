namespace CorleonMatch.Application.Matches.Replays;

public sealed record TournamentReplay(Guid CaptureId, Guid TournamentMapId, string MapName, int MapIndex,
    long Bytes, string Sha256, DateOnly CreatedDate, TimeOnly CreatedTime);
public sealed record ReplayRosterPlayer(Guid TournamentMapId, string UserId, string Name, string? SteamId64, bool IsBot, string Team);
public sealed record TournamentReplayCatalog(Guid TournamentId, string TournamentName,
    IReadOnlyList<TournamentReplay> Replays, IReadOnlyList<ReplayRosterPlayer> Players);

public interface ITournamentReplayStorage
{
    Task<TournamentReplayDownload?> OpenAsync(string key, CancellationToken token, ReplayByteRange? range = null);
}

public sealed record TournamentReplayDownload(Stream Content, IDisposable Owner) : IDisposable
{
    public void Dispose() => Owner.Dispose();
}

public sealed record TournamentReplayDownloadResult(TournamentReplayDownload? Download, long Bytes,
    string Sha256, ReplayByteRange? Range = null, bool RangeUnsatisfiable = false);

public sealed record ReplayByteRange(long Start, long End)
{
    public long Length => End - Start + 1;
}

public sealed record ReplayByteRangeRequest(long? From, long? To)
{
    public ReplayByteRange? Resolve(long length)
    {
        if (length <= 0 || From < 0 || To < 0) return null;
        if (From is null)
            return To is > 0 ? new(Math.Max(0, length - To.Value), length - 1) : null;
        if (From >= length || To < From) return null;
        return new(From.Value, Math.Min(To ?? length - 1, length - 1));
    }
}
