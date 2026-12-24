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

internal enum AgentConnectionState { Offline, Connecting, Synchronizing, Connected, Reconnecting }

internal sealed class AgentRealtimeRejection(string message, HttpStatusCode statusCode, string errorCode) :
    HttpRequestException(message, null, statusCode)
{
    public string ErrorCode { get; } = errorCode;
}

/// <summary>Owns the authenticated SignalR connection, reconnect loop and dispatcher callbacks.</summary>
public sealed partial class AgentRealtimeConnection(AuthenticationClient authentication, Dispatcher dispatcher)
{
    private CancellationTokenSource? _lifetime;
    private Task? _loop;
    private HubConnection? _connection;
    private Guid? _subscription;
    internal AgentConnectionState State { get; private set; }
    internal event Action<AgentConnectionState>? StateChanged;
    public event Action? CatalogChanged;
    public event Action<TournamentChange>? TournamentChanged;
    public event Action? IdentityChanged;
    internal event Action? SessionHeartbeat;
    public Func<Task<bool>>? SynchronizeAsync { get; set; }
    public Func<AgentOperation, Task<AgentOperationReceipt>>? ExecuteOperationAsync { get; set; }
    public Func<Guid, Task<AgentOperationControls>>? ReadOperationControlsAsync { get; set; }
    public bool CanInvoke => _connection?.State == HubConnectionState.Connected;

    public void Start()
    {
        if (_loop is { IsCompleted: false }) return;
        _lifetime?.Dispose();
        _lifetime = new CancellationTokenSource();
        _loop = RunAsync(_lifetime.Token);
    }

    public void Stop() => _lifetime?.Cancel();

    public async Task StopAsync()
    {
        Stop();
        if (_loop is not null) await _loop;
        _subscription = null;
    }

    /// <summary>Reconnects transport and reconciles subscriptions and snapshots without replaying commands.</summary>
    private async Task RunAsync(CancellationToken token)
    {
        var reconnecting = false;
        try
        {
            while (!token.IsCancellationRequested)
            {
                SetState(reconnecting ? AgentConnectionState.Reconnecting : AgentConnectionState.Connecting);
                try
                {
                    await using var connection = new HubConnectionBuilder()
                        .WithUrl(authentication.Origin + RealtimeProtocol.AgentHubPath,
                            options => options.Cookies = authentication.SessionCookies)
                        .Build();
                    _connection = connection;
                    using var controls = connection.On<Guid, AgentOperationControls>("ReadOperationControls",
                        id => dispatcher.InvokeAsync(() => ReadOperationControlsAsync is { } read
                            ? read(id) : Task.FromResult(new AgentOperationControls(null, false, false, false, false, false))).Task.Unwrap());
                    using var operations = connection.On<AgentOperation, AgentOperationReceipt>("ExecuteOperation",
                        operation => dispatcher.InvokeAsync(() => ExecuteOperationAsync is { } execute
                            ? execute(operation) : Task.FromResult(new AgentOperationReceipt(false, "AgentNotReady"))).Task.Unwrap());
                    using var catalog = connection.On(RealtimeProtocol.CatalogChanged,
                        () => dispatcher.InvokeAsync(() => CatalogChanged?.Invoke()).Task);
                    using var detail = connection.On<TournamentChange>(RealtimeProtocol.TournamentChanged,
                        change => dispatcher.InvokeAsync(() => TournamentChanged?.Invoke(change)).Task);
                    using var identity = connection.On(RealtimeProtocol.IdentityChanged,
                        () => dispatcher.InvokeAsync(() => IdentityChanged?.Invoke()).Task);
                    await connection.StartAsync(token);
                    SetState(AgentConnectionState.Synchronizing);
                    if (_subscription is { } id && !await connection.InvokeAsync<bool>(RealtimeProtocol.Subscribe, id, token))
                        _subscription = null;
                    if (SynchronizeAsync is not null && !await SynchronizeAsync()) return;
                    token.ThrowIfCancellationRequested();
                    SetState(AgentConnectionState.Connected);

                    // This verifies the authenticated application session in addition to the protocol keepalive.
                    using var disconnected = CancellationTokenSource.CreateLinkedTokenSource(token);
                    connection.Closed += _ => { disconnected.Cancel(); return Task.CompletedTask; };
                    try
                    {
                        while (connection.State == HubConnectionState.Connected)
                        {
                            await Task.Delay(TimeSpan.FromSeconds(30), disconnected.Token);
                            await connection.InvokeAsync(RealtimeProtocol.Heartbeat, disconnected.Token);
                            SessionHeartbeat?.Invoke();
                        }
                    }
                    finally
                    {
                        await connection.StopAsync(CancellationToken.None);
                    }
                }
                catch (HttpRequestException error) when (error.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    if (SynchronizeAsync is not null && !await SynchronizeAsync()) return;
                }
                catch (Exception error) when (error is HttpRequestException or HubException or IOException or
                    InvalidOperationException or OperationCanceledException or TimeoutException or System.Net.WebSockets.WebSocketException)
                {
                    // Retry the transport and reconcile snapshots. Commands are never replayed here.
                }
                finally { _connection = null; }
                reconnecting = true;
                SetState(AgentConnectionState.Offline);
                await Task.Delay(TimeSpan.FromSeconds(3), token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { SetState(AgentConnectionState.Offline); }
    }

    private void SetState(AgentConnectionState state)
    {
        if (State == state) return;
        State = state;
        StateChanged?.Invoke(state);
    }

}
