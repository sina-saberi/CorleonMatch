using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Realtime.Contracts.Protocol;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Realtime.Hubs;

[Authorize]
public sealed class AgentHub(IMessageBus bus, TournamentNotifications notifications, RemoteAgentOperations operations) : TournamentSubscriptionHub(bus)
{
    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
        operations.Connected(Context.ConnectionId, Context.UserIdentifier!);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        operations.Disconnected(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    [HubMethodName(RealtimeProtocol.GetTournaments)]
    public Task<RealtimeResult<IReadOnlyList<AgentTournamentSummary>>> GetTournamentsAsync() =>
        InvokeAsync<IReadOnlyList<AgentTournamentSummary>>(new GetAgentTournamentsQuery(), missingStatus: 401);

    [HubMethodName(RealtimeProtocol.GetTournament)]
    public Task<RealtimeResult<AgentTournamentDetail>> GetTournamentAsync(Guid tournamentId) =>
        InvokeAsync<AgentTournamentDetail>(new GetAgentTournamentQuery(tournamentId, UseGameNames: true));

    [HubMethodName(RealtimeProtocol.GetIdentity)]
    public Task<RealtimeResult<AgentGameIdentity>> GetIdentityAsync() =>
        InvokeAsync<AgentGameIdentity>(new GetGameIdentityQuery(), missingStatus: 401);

    [HubMethodName(RealtimeProtocol.LinkIdentity)]
    public async Task<RealtimeResult<AgentGameIdentity>> LinkIdentityAsync(LinkGameIdentityCommand link)
    {
        var outcome = await InvokeAsync<AgentGameIdentityResult>(link);
        if (outcome.Value is not { } result) return new(outcome.Status, Error: outcome.Error);
        if (result.Outcome == "Linked")
        {
            if (link.GameId != link.ExpectedGameId) await notifications.IdentityChangedAsync(Context.UserIdentifier!);
            return new(200, new(result.GameId));
        }
        return result.Outcome switch
        {
            "Unauthorized" => new(401),
            "Invalid" => new(400, Error: "Invalid LAN game ID."),
            "ActiveTournament" => new(409, Error: "Game identity cannot change during an ongoing tournament."),
            "Changed" => new(409, Error: "Game identity has changed. Reload the association."),
            _ => new(409, Error: "Game identity is already associated with another account.")
        };
    }

    [HubMethodName(RealtimeProtocol.ClaimRun)]
    public async Task<RealtimeResult<TournamentRunState>> ClaimRunAsync(ClaimTournamentRunCommand claim)
    {
        var outcome = await InvokeAsync<TournamentRunState>(claim);
        if (outcome.Value is { } run) await notifications.ChangedAsync(run.TournamentId, operational: true);
        return outcome;
    }

    [HubMethodName(RealtimeProtocol.ObserveRun)]
    public async Task<RealtimeResult<TournamentRunState>> ObserveRunAsync(ObserveTournamentRunCommand observation)
    {
        var outcome = await InvokeAsync<TournamentRunState>(observation);
        if (outcome.Value is { } run)
        {
            var store = Context.GetHttpContext()!.RequestServices.GetRequiredService<LivePlayerSnapshotStore>();
            if (run.Phase is not ("Live" or "Paused") ||
                store.Get(run.TournamentId) is { } snapshot && (snapshot.RunId != run.Id || snapshot.MapIndex != run.MapIndex))
                store.Clear(run.TournamentId);
            await notifications.ChangedAsync(run.TournamentId, operational: true, catalog: run.Phase is "MapComplete" or "Completed" or "Stopped");
        }
        return outcome;
    }

    /// <summary>Receives transient player evidence from the authorized run owner.</summary>
    [HubMethodName(RealtimeProtocol.PublishLivePlayers)]
    public async Task PublishLivePlayersAsync(TournamentLivePlayerSnapshot snapshot)
    {
        if (await Bus.InvokeAsync<bool>(new ValidateLivePlayers(snapshot), Context.ConnectionAborted))
            await notifications.LivePlayersAsync(snapshot);
    }

    private async Task<RealtimeResult<TResult>> InvokeAsync<TResult>(object message, int missingStatus = 404)
        where TResult : class
    {
        try
        {
            var result = await Bus.InvokeAsync<TResult?>(message, Context.ConnectionAborted);
            return result is null ? new(missingStatus) : new(200, result);
        }
        catch (UnauthorizedAccessException) { return new(403); }
        catch (KeyNotFoundException) { return new(404); }
        catch (ArgumentException error) { return new(400, Error: error.Message); }
        catch (TournamentOperationRejectedException error) { return new(409, Error: error.Message, ErrorCode: error.Code); }
        catch (InvalidOperationException error) { return new(409, Error: error.Message); }
        catch (DbUpdateConcurrencyException) { return new(409, Error: "The operation changed. Synchronize before retrying.", ErrorCode: "TournamentChanged"); }
        catch (DbUpdateException error) when (error.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        { return new(409, Error: "The requested association or active tournament slot is already in use."); }
    }
}
