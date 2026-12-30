namespace CorleonMatch.Application.Matches.Replays;

public sealed record GetTournamentReplayAssetQuery(Guid TournamentId, string Name);
public sealed record TournamentReplayAssetResult(ReplayAsset? Asset);
public sealed record ReplayAsset(Stream Content, string Version);

public interface IReplayAssetStorage
{
    ReplayAsset? Open(string name);
    IReadOnlyList<ReplayAssetEntry> List();
    Task<ReplayAssetUploadProgress> GetUploadAsync(string owner, string name, string sha256, long bytes, CancellationToken token);
    Task<ReplayAssetUploadProgress> StoreChunkAsync(string owner, StoreReplayAssetChunk command, CancellationToken token);
}
