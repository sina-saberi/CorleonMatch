namespace CorleonMatch.Application.Matches.Replays;

public sealed record ListReplayAssets;
public sealed record GetReplayAssetUpload(string Name, string Sha256, long Bytes);
public sealed record StoreReplayAssetChunk(string Name, string Sha256, long Bytes, long Offset, long Length, Stream Content);

public sealed record ReplayAssetEntry(string Name, long Bytes);
public sealed record ReplayAssetCatalog(IReadOnlyList<ReplayAssetEntry> Assets, int ChunkBytes, long MaxBytes);
public sealed record ReplayAssetUploadProgress(long ReceivedBytes, bool Complete);
