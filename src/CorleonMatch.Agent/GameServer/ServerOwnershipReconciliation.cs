using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace CorleonMatch.Agent.GameServer;

/// <summary>Archives exited-server markers after the coordinator verifies an authorized abort.</summary>
internal static class ServerOwnershipReconciliation
{
    public static Guid? ReadPreviousTournament(string installation)
    {
        var path = Path.Combine(installation, ".corleon-server.lock");
        if (!File.Exists(path)) return null;
        using var lease = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        if (lease.Length == 0) return null;
        return ReadTournament(lease);
    }

    public static string ArchiveStopped(string installation, Guid expectedTournamentId)
    {
        if (expectedTournamentId == Guid.Empty) throw new ArgumentException("A previous tournament is required.");
        var path = Path.Combine(installation, ".corleon-server.lock");
        using var lease = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        EnsureNoDedicatedServer();
        if (ReadTournament(lease) != expectedTournamentId)
            throw new InvalidOperationException("Server ownership changed during reconciliation.");

        var archive = Path.Combine(installation, ".corleon-aborted", expectedTournamentId.ToString("N"), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(archive);
        lease.Position = 0;
        using (var backup = new FileStream(Path.Combine(archive, "server.lock"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            lease.CopyTo(backup);
            backup.Flush(true);
        }
        var configuration = Path.Combine(installation, "cstrike", "cfg", $"corleon_{expectedTournamentId:N}.cfg");
        if (File.Exists(configuration))
            // Same-volume move preserves the private file's ACL and its credential contents.
            File.Move(configuration, Path.Combine(archive, Path.GetFileName(configuration)));
        lease.SetLength(0);
        lease.Flush(true);
        return archive;
    }

    private static Guid ReadTournament(FileStream lease)
    {
        if (lease.Length is 0 or > 16384) throw new InvalidDataException("Invalid server ownership marker size.");
        lease.Position = 0;
        using var marker = JsonDocument.Parse(lease);
        if (!marker.RootElement.TryGetProperty("TournamentId", out var value) ||
            value.ValueKind != JsonValueKind.String || !value.TryGetGuid(out var id) || id == Guid.Empty)
            throw new InvalidDataException("Invalid server ownership tournament.");
        return id;
    }

    private static void EnsureNoDedicatedServer()
    {
        foreach (var name in new[] { "srcds", "srcds_win64" })
            foreach (var process in Process.GetProcessesByName(name))
                using (process)
                    if (!process.HasExited)
                        throw new InvalidOperationException("A dedicated server is still running; reconcile its ownership before starting another.");
    }
}
