using CorleonMatch.Realtime.Contracts.Models;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace CorleonMatch.Agent.Tournaments;

// Cache is display/recovery evidence, not permission to begin a match offline.
/// <summary>Persists cached tournament snapshots.</summary>
internal static class TournamentSnapshotStore
{
    internal sealed record Snapshot(string UserId, string Origin, DateTimeOffset FetchedAt, AgentTournamentDetail Detail);
    private const int MaxBytes = 2 * 1024 * 1024;

    private static string PathFor(string root, string userId, string origin, Guid id)
    {
        var scope = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(origin + "|" + userId)));
        return Path.Combine(root, "Snapshots", scope, id.ToString("D") + ".dat");
    }

    public static void Save(string root, Snapshot snapshot)
    {
        var path = PathFor(root, snapshot.UserId, snapshot.Origin, snapshot.Detail.Tournament.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(snapshot);
        try
        {
            if (bytes.Length > MaxBytes) throw new IOException("Snapshot too large.");
            var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(protectedBytes);
                    stream.Flush(true);
                }
                File.Move(temporary, path, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    public static Snapshot? Load(string root, string userId, string origin, Guid id)
    {
        var path = PathFor(root, userId, origin, id);
        if (!File.Exists(path) || new FileInfo(path).Length > MaxBytes + 65536) return null;
        var bytes = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
        try
        {
            var snapshot = JsonSerializer.Deserialize<Snapshot>(bytes);
            return snapshot is not null && snapshot.UserId == userId && snapshot.Origin == origin &&
                snapshot.Detail.Tournament.Id == id ? snapshot : null;
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    public static void Remove(string root, string userId, string origin, Guid id) =>
        File.Delete(PathFor(root, userId, origin, id));
}
