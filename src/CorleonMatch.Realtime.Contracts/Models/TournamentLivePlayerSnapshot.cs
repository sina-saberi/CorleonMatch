namespace CorleonMatch.Realtime.Contracts.Models;

/// <summary>A transient, complete player-state snapshot for one run, map and round.
/// Players absent from the snapshot have unknown state.</summary>
public sealed record TournamentLivePlayerSnapshot(
    Guid TournamentId,
    Guid RunId,
    int MapIndex,
    int RoundSerial,
    int SnapshotTick,
    IReadOnlyList<TournamentLivePlayerState> Players);

/// <summary>Observed state of a connected roster player, identified by roster player ID.</summary>
public sealed record TournamentLivePlayerState(string PlayerId, bool Alive);