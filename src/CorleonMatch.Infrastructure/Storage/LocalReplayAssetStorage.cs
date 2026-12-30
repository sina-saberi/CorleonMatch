using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application.Matches.Replays;
using CorleonMatch.Application.Settings.Monitoring;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace CorleonMatch.Infrastructure.Storage;

public sealed class LocalReplayAssetStorage(IConfiguration configuration, IHostEnvironment environment) : IReplayAssetStorage
{
    // One writer per asset, including publication. Fixed stripes bound the lock count.
    private readonly SemaphoreSlim[] uploadLocks = Enumerable.Range(0, 32).Select(_ => new SemaphoreSlim(1)).ToArray();
    private const int ChunkBytes = ReplayAssetUploadHandler.ChunkBytes;

    internal string UploadRoot
    {
        get
        {
            var configured = configuration["ReplayAssets:UploadDirectory"];
            var fallback = environment.IsDevelopment() ? "ClientApp/.local/replay-assets/.uploaded" : "ReplayAssetUploads";
            return Path.GetFullPath(string.IsNullOrWhiteSpace(configured) ? fallback : configured, environment.ContentRootPath);
        }
    }

    public ReplayAsset? Open(string name)
    {
        if (!ReplayAssetUploadHandler.IsAssetName(name)) return null;

        var stream = OpenFile(AssetPath(UploadRoot, name));
        if (stream is null) return null;

        try
        {
            var modified = File.GetLastWriteTimeUtc(stream.SafeFileHandle);
            return new ReplayAsset(stream, Version(modified, stream.Length));
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public IReadOnlyList<ReplayAssetEntry> List() =>
        Enumerate(UploadRoot).OrderBy(asset => asset.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    internal IEnumerable<StorageFile> MonitoringFiles() =>
        Enumerate(UploadRoot).Select(asset =>
        {
            var file = new FileInfo(AssetPath(UploadRoot, asset.Name));
            return new StorageFile(asset.Name + ".glb", asset.Bytes, Version(file.LastWriteTimeUtc, asset.Bytes));
        });

    internal FileStream? OpenForBackup(string file) =>
        OpenFile(AssetPath(UploadRoot, Path.GetFileNameWithoutExtension(file)));

    internal async Task RemoveUploadAsync(string key, string version, CancellationToken token)
    {
        var name = Path.GetFileNameWithoutExtension(key);
        if (key != name + ".glb" || !ReplayAssetUploadHandler.IsAssetName(name))
            throw new ArgumentException("Invalid asset name.");
        var gate = GetLock(name);
        await gate.WaitAsync(token);
        try
        {
            var file = new FileInfo(AssetPath(UploadRoot, name));
            if (!file.Exists) return;
            if (file.Attributes.HasFlag(FileAttributes.ReparsePoint) || version != Version(file.LastWriteTimeUtc, file.Length))
                throw new InvalidOperationException("The asset has changed.");
            file.Delete();
        }
        finally { gate.Release(); }
    }

    private static string Version(DateTime modified, long bytes) => $"{modified.Ticks:x}-{bytes:x}";

    public async Task<ReplayAssetUploadProgress> GetUploadAsync(string owner, string name, string sha256, long bytes,
        CancellationToken token)
    {
        var gate = GetLock(name);
        await gate.WaitAsync(token);
        try { return await GetProgressAsync(owner, name, sha256, bytes, token); }
        finally { gate.Release(); }
    }

    public async Task<ReplayAssetUploadProgress> StoreChunkAsync(string owner, StoreReplayAssetChunk command,
        CancellationToken token)
    {
        var gate = GetLock(command.Name);
        await gate.WaitAsync(token);
        try
        {
            var progress = await GetProgressAsync(owner, command.Name, command.Sha256, command.Bytes, token);
            if (progress.Complete || progress.ReceivedBytes != command.Offset) return progress;

            var pending = PendingPath(owner, command.Name, command.Sha256);
            Directory.CreateDirectory(Path.GetDirectoryName(pending)!);
            await using (var stream = new FileStream(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite,
                FileShare.None, 65536, FileOptions.Asynchronous))
            {
                stream.SetLength(command.Offset);
                stream.Position = command.Offset;
                try
                {
                    await command.Content.CopyToAsync(stream, token);
                    if (stream.Length != command.Offset + command.Length)
                        throw new ArgumentException("Chunk length does not match.");
                    await stream.FlushAsync(token);
                }
                catch
                {
                    stream.SetLength(command.Offset);
                    throw;
                }

                if (stream.Length < command.Bytes) return new(stream.Length, false);

                stream.Position = 0;
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
                if (!hash.Equals(command.Sha256, StringComparison.OrdinalIgnoreCase) || !await IsGlbAsync(stream, token))
                {
                    // Clear this failed attempt so selecting the file again can start at zero.
                    stream.SetLength(0);
                    throw new ArgumentException("Invalid GLB or checksum.");
                }
            }

            // The staging directory lives on the same filesystem as the published asset.
            File.Move(pending, AssetPath(UploadRoot, command.Name), overwrite: true);
            return new(command.Bytes, true);
        }
        finally { gate.Release(); }
    }

    private async Task<ReplayAssetUploadProgress> GetProgressAsync(string owner, string name, string sha256, long bytes,
        CancellationToken token)
    {
        var pending = new FileInfo(PendingPath(owner, name, sha256));
        if (pending.Exists && pending.Length > 0)
        {
            // Recover from a process interruption mid-write or just before publication.
            var lastChunkStart = (bytes - 1) / ChunkBytes * ChunkBytes;
            return new(Math.Min(pending.Length / ChunkBytes * ChunkBytes, lastChunkStart), false);
        }

        await using var published = Open(name)?.Content;
        if (published?.Length == bytes)
        {
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(published, token));
            if (hash.Equals(sha256, StringComparison.OrdinalIgnoreCase)) return new(bytes, true);
        }
        return new(0, false);
    }

    private static async Task<bool> IsGlbAsync(FileStream stream, CancellationToken token)
    {
        stream.Position = 0;
        var header = new byte[12];
        await stream.ReadExactlyAsync(header, token);
        if (!header.AsSpan(0, 4).SequenceEqual("glTF"u8) ||
            BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4)) != 2 ||
            BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(8)) != stream.Length) return false;

        var chunkHeader = new byte[8];
        if (!await ReadChunkAsync("JSON", required: true)) return false;
        return stream.Position == stream.Length ||
            (await ReadChunkAsync("BIN\0", required: false) && stream.Position == stream.Length);

        async Task<bool> ReadChunkAsync(string type, bool required)
        {
            if (stream.Length - stream.Position < chunkHeader.Length) return false;
            await stream.ReadExactlyAsync(chunkHeader, token);
            var length = BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader);
            if (!chunkHeader.AsSpan(4).SequenceEqual(Encoding.ASCII.GetBytes(type)) ||
                (required && length == 0) || length % 4 != 0 || length > stream.Length - stream.Position) return false;
            stream.Position += length;
            return true;
        }
    }

    private static IEnumerable<ReplayAssetEntry> Enumerate(string root)
    {
        if (!Directory.Exists(root)) yield break;
        foreach (var file in new DirectoryInfo(root).EnumerateFiles("*.glb"))
        {
            var name = Path.GetFileNameWithoutExtension(file.Name);
            if (!file.Attributes.HasFlag(FileAttributes.ReparsePoint) && ReplayAssetUploadHandler.IsAssetName(name))
                yield return new(name, file.Length);
        }
    }

    private static FileStream? OpenFile(string path)
    {
        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 65536,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private string PendingPath(string owner, string name, string sha256) =>
        Path.Combine(UploadRoot, ".uploads", $"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{owner}/{name}/{sha256}")))}.part");

    private SemaphoreSlim GetLock(string name) =>
        uploadLocks[(int)((uint)StringComparer.OrdinalIgnoreCase.GetHashCode(name) % (uint)uploadLocks.Length)];

    private static string AssetPath(string root, string name) => Path.Combine(root, name + ".glb");
}
