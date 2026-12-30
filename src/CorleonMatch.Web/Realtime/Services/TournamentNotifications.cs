using CorleonMatch.Realtime.Contracts.Protocol;
using CorleonMatch.Web.Realtime.Hubs;
using Microsoft.AspNetCore.SignalR;
using CorleonMatch.Application.Tournaments;

namespace CorleonMatch.Web.Realtime.Services;

public sealed class TournamentNotifications(
    IHubContext<TournamentsHub, ITournamentEvents> tournaments,
    IHubContext<AgentHub, ITournamentEvents> agents,
    LivePlayerSnapshotStore livePlayers, ILogger<TournamentNotifications> logger) : ITournamentChangeNotification
{
    public async Task ChangedAsync(Guid tournamentId, bool operational = false, bool catalog = true)
    {
        // Events are invalidations. Clients retrieve payloads through the existing authorization checks.
        var change = new TournamentChange(tournamentId, operational);
        var group = TournamentSubscriptionHub.Group(tournamentId);
        try
        {
            var detail = Task.WhenAll(tournaments.Clients.Group(group).TournamentChanged(change),
                agents.Clients.Group(group).TournamentChanged(change));
            await (catalog ? Task.WhenAll(detail, tournaments.Clients.All.CatalogChanged(), agents.Clients.All.CatalogChanged()) : detail);
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "A committed tournament invalidation could not be delivered.");
        }
    }


    public async Task SessionVisibilityChangedAsync()
    {
        try { await tournaments.Clients.All.SessionVisibilityChanged(); }
        catch (Exception error) { logger.LogWarning(error, "Could not refresh session visibility after an archive change."); }
    }

    /// <summary>Stores and broadcasts accepted transient evidence.</summary>
    public async Task LivePlayersAsync(CorleonMatch.Realtime.Contracts.Models.TournamentLivePlayerSnapshot snapshot)
    {
        if (livePlayers.TryPublish(snapshot))
            await tournaments.Clients.Group(TournamentSubscriptionHub.Group(snapshot.TournamentId)).LivePlayersChanged(snapshot);
    }

    public async Task IdentityChangedAsync(string userId)
    {
        try
        {
            await Task.WhenAll(agents.Clients.User(userId).IdentityChanged(), agents.Clients.All.CatalogChanged());
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "A committed game identity invalidation could not be delivered.");
        }
    }
}
