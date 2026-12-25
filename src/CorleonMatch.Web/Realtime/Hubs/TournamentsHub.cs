using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Protocol;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Wolverine;

namespace CorleonMatch.Web.Realtime.Hubs;

[Authorize]
public sealed class TournamentsHub(IMessageBus bus) : TournamentSubscriptionHub(bus) { }

[Authorize]
public abstract class TournamentSubscriptionHub(IMessageBus bus) : Hub<ITournamentEvents>
{
    private const string SubscriptionKey = "tournament";
    protected IMessageBus Bus { get; } = bus;
    internal static string Group(Guid tournamentId) => $"tournament:{tournamentId:N}";

    [HubMethodName(RealtimeProtocol.Subscribe)]
    public async Task<bool> SubscribeAsync(Guid? tournamentId)
    {
        if (Context.Items.Remove(SubscriptionKey, out var previous) && previous is Guid old)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(old), Context.ConnectionAborted);

        if (tournamentId is null) return true;
        var detail = await Bus.InvokeAsync<AgentTournamentDetail?>(
            new GetAgentTournamentQuery(tournamentId.Value), Context.ConnectionAborted);
        if (detail is null) return false;
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(tournamentId.Value), Context.ConnectionAborted);
        Context.Items[SubscriptionKey] = tournamentId.Value;
        var store = Context.GetHttpContext()!.RequestServices.GetRequiredService<CorleonMatch.Web.Realtime.Services.LivePlayerSnapshotStore>();
        if (store.Get(tournamentId.Value) is { } snapshot)
            await Clients.Caller.LivePlayersChanged(snapshot);
        return true;
    }

    [HubMethodName(RealtimeProtocol.Heartbeat)]
    public void Heartbeat() { }
}
