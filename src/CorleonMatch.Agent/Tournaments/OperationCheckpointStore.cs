using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Handles encrypted, durable operation checkpoints without deciding tournament recovery policy.</summary>
internal sealed class OperationCheckpointStore(Func<string> storage)
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private string? _currentPath;

    /// <summary>Pins the active checkpoint location on first access, as required during an operation.</summary>
    internal string CurrentPath => _currentPath ??= Path.Combine(storage(), "operations", "current.dat");

    /// <summary>Writes a DPAPI-protected checkpoint and flushes it before replacing the previous file.</summary>
    internal void Save(OperationCheckpoint? checkpoint)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(CurrentPath)!);
        var bytes = ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(checkpoint, Json), null, DataProtectionScope.CurrentUser);
        var temp = CurrentPath + ".tmp";
        using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            file.Write(bytes);
            file.Flush(true);
        }
        File.Move(temp, CurrentPath, true);
    }

    private string PendingStopPath(string origin)
    {
        var key = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(origin)));
        return Path.Combine(Path.GetDirectoryName(CurrentPath)!, $"pending-stop-{key}.dat");
    }

    /// <summary>Keep a stopped server's pending acknowledgement with its original backend.</summary>
    internal async Task<OperationCheckpoint?> ReadCurrentAsync(string origin)
    {
        var current = await ReadAsync(CurrentPath);
        if (current is { Stopped: true } && current.Origin != origin)
        {
            File.Move(CurrentPath, PendingStopPath(current.Origin));
            current = null;
        }
        if (current is not null) return current;

        var pendingPath = PendingStopPath(origin);
        var pending = await ReadAsync(pendingPath);
        if (pending is null) return null;
        if (!pending.Stopped || pending.Origin != origin)
            throw new IOException("Invalid pending server stop checkpoint.");
        File.Move(pendingPath, CurrentPath);
        return pending;
    }

    private static async Task<OperationCheckpoint?> ReadAsync(string path)
    {
        if (!File.Exists(path)) return null;
        if (new FileInfo(path).Length > MaxBytes)
            throw new IOException("Operational checkpoint exceeds size limit.");
        return Decode(await File.ReadAllBytesAsync(path))
            ?? throw new IOException("Invalid operational checkpoint.");
    }

    /// <summary>Reads archived progress from the currently configured storage directory.</summary>
    internal OperationCheckpoint? ReadEnded(Guid runId)
    {
        var path = Path.Combine(storage(), "operations", runId.ToString("N") + ".ended.dat");
        if (!File.Exists(path) || new FileInfo(path).Length > MaxBytes) return null;
        return Decode(File.ReadAllBytes(path));
    }

    /// <summary>Moves the active checkpoint into the completed-run archive in its pinned directory.</summary>
    internal void Archive(Guid runId) =>
        File.Move(CurrentPath, Path.Combine(Path.GetDirectoryName(CurrentPath)!, runId.ToString("N") + ".ended.dat"), true);

    private static OperationCheckpoint? Decode(byte[] bytes) =>
        JsonSerializer.Deserialize<OperationCheckpoint>(ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser), Json);
}
