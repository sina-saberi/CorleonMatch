using System.Collections.Concurrent;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Web.Realtime.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace CorleonMatch.Web.Realtime.Services;

// Transient control channel only. Commands are never queued or replayed after reconnect.
// The existing persisted run/checkpoint remains the source of truth after an uncertain reply.
public sealed class RemoteAgentOperations(IHubContext<AgentHub> hub) : IRemoteAgentOperations
{
    private readonly ConcurrentDictionary<string, string> _connections = new();
    private readonly ConcurrentDictionary<string, byte> _executing = new();
    public void Connected(string connectionId, string userId) => _connections[connectionId] = userId;
    public void Disconnected(string connectionId) => _connections.TryRemove(connectionId, out _);
    public int Connections(string userId) => _connections.Count(x => x.Value == userId);

    public async Task<AgentOperationControls?> ReadControlsAsync(string userId, Guid tournamentId, CancellationToken token)
    {
        var connections = _connections.Where(x => x.Value == userId).Select(x => x.Key).ToArray();
        if (connections.Length != 1) return null;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(4));
            return await hub.Clients.Client(connections[0]).InvokeAsync<AgentOperationControls>(
                "ReadOperationControls", tournamentId, timeout.Token);
        }
        catch (Exception error) when (error is HubException or OperationCanceledException or IOException)
        { return null; }
    }

    public async Task<AgentOperationReceipt> ExecuteAsync(string userId, AgentOperation operation, CancellationToken token)
    {
        var connections = _connections.Where(x => x.Value == userId).Select(x => x.Key).ToArray();
        if (connections.Length != 1)
            return new(false, connections.Length == 0 ? "AgentOffline" : "MultipleAgents");
        if (!_executing.TryAdd(userId, 0)) return new(false, "AgentBusy");
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(90));
            return await hub.Clients.Client(connections[0]).InvokeAsync<AgentOperationReceipt>(
                "ExecuteOperation", operation, timeout.Token);
        }
        catch (Exception error) when (error is HubException or OperationCanceledException or IOException)
        { return new(false, "OperationUnconfirmed"); }
        finally { _executing.TryRemove(userId, out _); }
    }
}
