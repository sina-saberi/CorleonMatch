using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Tournaments;

public sealed partial class TournamentOperationalCoordinator
{
    /// <summary>Publishes fresh live evidence independently of durable match reporting.</summary>
    private async Task PublishLivePlayersAsync()
    {
        if (_saved is null || Evidence is not { Phase: "Live" or "Paused", SnapshotTick: int tick, RoundSerial: int round } state ||
            !LivePlayerSnapshot.IsCurrent(state, _playerSnapshot, _playersReceivedUtc, DateTime.UtcNow))
            return;

        var players = LivePlayers.Select(p => new TournamentLivePlayerState(p.PlayerId, p.Alive!.Value)).ToArray();
        var snapshot = new TournamentLivePlayerSnapshot(_saved.Detail.Tournament.Id, state.RunId,
            state.MapIndex, round, tick, players);
        try
        {
            await _realtime.PublishLivePlayersAsync(snapshot, _lifetime.Token);
        }
        catch (Exception error) when (IsOperationalError(error) || error is Microsoft.AspNetCore.SignalR.HubException)
        {
            // Transient evidence expires on the panel; never interrupt match operations.
        }
    }
}