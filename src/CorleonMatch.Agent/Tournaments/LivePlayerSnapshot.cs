using System.Text.Json;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Represents observed live player state.</summary>
public sealed record LivePlayerState(Guid RunId, int MapIndex, int SnapshotTick, int RoundSerial,
    string PlayerId, int UserId, int Serial, int Team, bool? Alive, bool? Ready = null);
public sealed record PlayerAbsence(string PlayerId, bool Absent, bool RequestedAbsent);

public static class LivePlayerSnapshot
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static LivePlayerState[] Parse(string response, ServerEvidence state, IReadOnlyList<AgentRosterMember> roster)
    {
        if (state.PlayerCount is null || state.SnapshotTick is null || state.RoundSerial is null) return [];
        if (state.PlayerCount is < 0 or > 32 || state.SnapshotTick < 0 || state.RoundSerial < 0) return [];
        var players = new List<LivePlayerState>();
        foreach (var line in response.Split('\n').Select(l => l.Trim()))
        {
            if (!line.StartsWith("CM_PLAYER_STATE ", StringComparison.Ordinal)) continue;
            LivePlayerState? player;
            try { player = JsonSerializer.Deserialize<LivePlayerState>(line[16..], Json); }
            catch (JsonException) { return []; }
            if (player is null || player.RunId != state.RunId || player.MapIndex != state.MapIndex ||
                player.SnapshotTick != state.SnapshotTick || player.RoundSerial != state.RoundSerial ||
                player.Alive is null || player.UserId <= 0 || player.Serial <= 0 || player.Team is not (2 or 3) ||
                !roster.Any(p => p.UserId == player.PlayerId)) return [];
            players.Add(player);
        }
        return players.Count == state.PlayerCount && players.Select(p => p.PlayerId).Distinct().Count() == players.Count &&
            players.Select(p => p.UserId).Distinct().Count() == players.Count &&
            players.Select(p => p.Serial).Distinct().Count() == players.Count ? players.ToArray() : [];
    }

    public static bool RosterReady(IReadOnlyList<AgentRosterMember> roster, IReadOnlyList<LivePlayerState> players,
        IReadOnlyCollection<string>? absent = null)
    {
        var requiredRoster = roster.Where(p => absent?.Contains(p.UserId) != true).ToArray();
        return requiredRoster.Any(p => p.Team == "Alpha") && requiredRoster.Any(p => p.Team == "Bravo") &&
        players.Count == requiredRoster.Length &&
        roster.Select(p => p.UserId).Distinct().Count() == roster.Count &&
        requiredRoster.All(required => players.Count(p => p.PlayerId == required.UserId && p.Ready == true &&
            p.Team == (required.Team == "Alpha" ? 3 : required.Team == "Bravo" ? 2 : -1)) == 1);
    }

    public static PlayerAbsence[]? ParseAttendance(string response, ServerEvidence state, IReadOnlyList<AgentRosterMember> roster)
    {
        if (state.AbsenceCount is null || state.AbsenceCount < 0 || state.AbsenceCount > roster.Count) return null;
        var result = new List<PlayerAbsence>();
        foreach (var line in response.Split('\n').Select(l => l.Trim()))
        {
            if (!line.StartsWith("CM_ABSENCE ", StringComparison.Ordinal)) continue;
            PlayerAbsence? absence;
            try { absence = JsonSerializer.Deserialize<PlayerAbsence>(line[11..], Json); }
            catch (JsonException) { return null; }
            if (absence is null || (!absence.Absent && !absence.RequestedAbsent) ||
                !roster.Any(p => p.UserId == absence.PlayerId) || result.Any(p => p.PlayerId == absence.PlayerId)) return null;
            result.Add(absence);
        }
        return result.Count == state.AbsenceCount ? result.ToArray() : null;
    }

    public static bool IsCurrent(ServerEvidence? current, ServerEvidence? snapshot, DateTime receivedUtc, DateTime nowUtc) =>
        current is not null && snapshot is not null && nowUtc >= receivedUtc && nowUtc - receivedUtc <= TimeSpan.FromSeconds(5) &&
        current.RunId == snapshot.RunId && current.MapIndex == snapshot.MapIndex && current.RoundSerial == snapshot.RoundSerial &&
        current.SnapshotTick == snapshot.SnapshotTick && current.Phase is "Warmup" or "Live" or "Paused" or "Finalizing" or "MapComplete";
}
