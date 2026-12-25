using System.Net;
using System.Net.Http;
using System.IO;
using System.Windows.Threading;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Realtime.Contracts.Protocol;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace CorleonMatch.Agent.Realtime.Connections;

/// <summary>Contains typed realtime requests and subscription acknowledgement handling.</summary>
public sealed partial class AgentRealtimeConnection
{
    /// <summary>Updates the desired subscription and requests acknowledgement from the current connection.</summary>
    public async Task<bool> SubscribeAsync(Guid? tournamentId, CancellationToken token)
    {
        _subscription = tournamentId;
        var connection = _connection;
        if (connection?.State != HubConnectionState.Connected) return false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            var accepted = await connection.InvokeAsync<bool>(RealtimeProtocol.Subscribe, tournamentId, timeout.Token);
            if (!accepted && _subscription == tournamentId) _subscription = null;
            return accepted;
        }
        catch (Exception error) when (error is HubException or InvalidOperationException or IOException)
        {
            throw new HttpRequestException("The tournament subscription could not be acknowledged.", error);
        }
    }

    public Task<IReadOnlyList<AgentTournamentSummary>> GetTournamentsAsync(CancellationToken token) =>
        InvokeAsync<IReadOnlyList<AgentTournamentSummary>>(RealtimeProtocol.GetTournaments, [], token);
    public Task<AgentTournamentDetail> GetTournamentAsync(Guid id, CancellationToken token) =>
        InvokeAsync<AgentTournamentDetail>(RealtimeProtocol.GetTournament, [id], token);
    public Task<AgentGameIdentity> GetIdentityAsync(CancellationToken token) =>
        InvokeAsync<AgentGameIdentity>(RealtimeProtocol.GetIdentity, [], token);
    public Task<AgentGameIdentity> LinkIdentityAsync(LinkGameIdentityCommand link, CancellationToken token) =>
        InvokeAsync<AgentGameIdentity>(RealtimeProtocol.LinkIdentity, [link], token);
    public Task<TournamentRunState> ClaimAsync(ClaimTournamentRunCommand claim, CancellationToken token) =>
        InvokeAsync<TournamentRunState>(RealtimeProtocol.ClaimRun, [claim], token);
    public Task<TournamentRunState> ObserveAsync(ObserveTournamentRunCommand observation, CancellationToken token) =>
        InvokeAsync<TournamentRunState>(RealtimeProtocol.ObserveRun, [observation], token);

    /// <summary>Sends transient player evidence without durable retries.</summary>
    public async Task PublishLivePlayersAsync(TournamentLivePlayerSnapshot snapshot, CancellationToken token)
    {
        var connection = _connection;
        if (connection?.State != HubConnectionState.Connected) return;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(1));
        await connection.SendAsync(RealtimeProtocol.PublishLivePlayers, snapshot, timeout.Token);
    }

    /// <summary>Invokes a typed realtime operation with the existing timeout and rejection mapping.</summary>
    private async Task<TResult> InvokeAsync<TResult>(string method, object?[] arguments, CancellationToken token)
        where TResult : class
    {
        var connection = _connection;
        if (connection?.State != HubConnectionState.Connected)
            throw new HttpRequestException("The realtime connection is offline.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        RealtimeResult<TResult> reply;
        try { reply = await connection.InvokeCoreAsync<RealtimeResult<TResult>>(method, arguments, timeout.Token); }
        catch (Exception error) when (error is HubException or InvalidOperationException or IOException)
        { throw new HttpRequestException("The realtime operation could not be acknowledged.", error); }
        if (reply.Value is { } value) return value;
        var message = reply.Error ?? "The server rejected the realtime operation.";
        var status = (HttpStatusCode)reply.Status;
        if (reply.ErrorCode is { } code) throw new AgentRealtimeRejection(message, status, code);
        throw new HttpRequestException(message, null, status);
    }
}
