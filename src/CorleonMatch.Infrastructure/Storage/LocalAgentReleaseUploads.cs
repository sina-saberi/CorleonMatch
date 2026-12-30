using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application.Agent.Releases;

namespace CorleonMatch.Infrastructure.Storage;

public sealed class LocalAgentReleaseUploads(LocalReplayAssetStorage assets) : IAgentReleaseUploads
{
    // The Web deployment has one replica and one current Agent release.
    private readonly SemaphoreSlim writer = new(1, 1);
    private string DirectoryPath => Path.Combine(assets.UploadRoot, ".uploads", "agent");

    private string PendingPath(string owner, string version, string sha256, long bytes)
    {
        var key = Encoding.UTF8.GetBytes($"{owner}/{version}/{sha256.ToLowerInvariant()}/{bytes}");
        return Path.Combine(DirectoryPath, Convert.ToHexString(SHA256.HashData(key)) + ".part");
    }

    private static long Offset(string path, long bytes)
    {
        var file = new FileInfo(path);
        if (!file.Exists) return 0;
        // A crash can leave a partial chunk or all bytes without a successful publication.
        const int size = AgentReleaseHandler.ChunkBytes;
        return Math.Min(file.Length, bytes - 1) / size * size;
    }

    public async Task<long> GetOffsetAsync(string owner, GetAgentReleaseUpload upload, CancellationToken token)
    {
        await writer.WaitAsync(token);
        try
        {
            if (Directory.Exists(DirectoryPath))
            {
                var expired = DateTime.UtcNow.AddDays(-7);
                foreach (var part in new DirectoryInfo(DirectoryPath).EnumerateFiles("*.part"))
                    if (part.LastWriteTimeUtc < expired) part.Delete();
            }
            return Offset(PendingPath(owner, upload.Version, upload.Sha256, upload.Bytes), upload.Bytes);
        }
        finally { writer.Release(); }
    }

    public async Task<AgentReleaseUploadProgress> StoreAsync(string owner, StoreAgentReleaseChunk chunk,
        Func<Stream, Task> publish, CancellationToken token)
    {
        await writer.WaitAsync(token);
        try
        {
            var path = PendingPath(owner, chunk.Version, chunk.Sha256, chunk.Bytes);
            var offset = Offset(path, chunk.Bytes);
            if (offset != chunk.Offset) return new(offset, false);

            Directory.CreateDirectory(DirectoryPath);
            try
            {
                await using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite,
                    FileShare.None, 65536, FileOptions.Asynchronous);
                file.SetLength(offset);
                file.Position = offset;
                await chunk.Content.CopyToAsync(file, token);
                if (file.Length != offset + chunk.Length) throw new ArgumentException("Unexpected Agent chunk size.");
                await file.FlushAsync(token);
                if (file.Length < chunk.Bytes) return new(file.Length, false);

                file.Position = 0;
                await publish(file);
            }
            catch (Exception error) when (error is ArgumentException or AgentReleaseConflictException)
            {
                File.Delete(path);
                throw;
            }
            File.Delete(path);
            return new(chunk.Bytes, true);
        }
        finally { writer.Release(); }
    }
}
