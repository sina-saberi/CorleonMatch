namespace CorleonMatch.Application.Agent.Releases;

public sealed record GetAgentRelease;
public sealed record DownloadAgentRelease;
public sealed record PublishAgentRelease(string Version, Stream Content, long Length);
public sealed record GetAgentReleaseUpload(string Version, string Sha256, long Bytes);
public sealed record StoreAgentReleaseChunk(string Version, string Sha256, long Bytes, long Offset, long Length, Stream Content);
public sealed record AgentReleaseUploadProgress(long ReceivedBytes, bool Complete);
