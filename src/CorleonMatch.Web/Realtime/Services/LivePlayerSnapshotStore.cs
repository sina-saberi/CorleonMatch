using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Web.Realtime.Services;

/// <summary>Retains only the latest transient snapshot for the single active tournament.</summary>
public sealed class LivePlayerSnapshotStore
{
    private readonly object _gate = new();
    private TournamentLivePlayerSnapshot? _latest;
    private DateTimeOffset _received;

    public bool TryPublish(TournamentLivePlayerSnapshot snapshot)
    {
        lock (_gate)
        {
            if (_latest is { } previous && previous.RunId == snapshot.RunId &&
                (snapshot.MapIndex < previous.MapIndex ||
                 snapshot.MapIndex == previous.MapIndex &&
                 (snapshot.RoundSerial < previous.RoundSerial ||
                  snapshot.RoundSerial == previous.RoundSerial && snapshot.SnapshotTick <= previous.SnapshotTick)))
                return false;
            _latest = snapshot;
            _received = DateTimeOffset.UtcNow;
            return true;
        }
    }

    public TournamentLivePlayerSnapshot? Get(Guid tournamentId)
    {
        lock (_gate)
        {
            if (DateTimeOffset.UtcNow - _received > TimeSpan.FromSeconds(5)) return null;
            return _latest?.TournamentId == tournamentId ? _latest : null;
        }
    }

    public void Clear(Guid tournamentId)
    {
        lock (_gate)
        {
            if (_latest?.TournamentId == tournamentId) _latest = null;
        }
    }
}