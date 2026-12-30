using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Application.Agent.Releases;

public interface IAgentReleaseUploads
{
    Task<long> GetOffsetAsync(string owner, GetAgentReleaseUpload upload, CancellationToken token);
    Task<AgentReleaseUploadProgress> StoreAsync(string owner, StoreAgentReleaseChunk chunk,
        Func<Stream, Task> publish, CancellationToken token);
}

public interface IAgentReleaseStorage
{
    Task<AgentRelease?> GetLatestAsync(CancellationToken token);
    Task<AgentRelease> PublishAsync(string version, Stream content, long length, string sha256, CancellationToken token);
    Task<AgentReleaseDownload?> OpenAsync(CancellationToken token);
}

public sealed record AgentReleaseDownload(Stream Content, IDisposable Owner) : IDisposable
{
    public void Dispose() => Owner.Dispose();
}

public sealed record AgentReleaseDownloadResult(AgentReleaseDownload? Download);

public sealed class AgentReleaseConflictException(string message, Exception? inner = null) : InvalidOperationException(message, inner);
