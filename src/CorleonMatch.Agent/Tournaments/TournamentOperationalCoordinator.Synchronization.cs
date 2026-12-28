using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.GameServer;
using CorleonMatch.Agent.Persistence;
using CorleonMatch.Agent.Updates;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Agent.Realtime.Connections;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Threading;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Contains the shared operation gates, polling loop and cancellation lifetime.</summary>
public sealed partial class TournamentOperationalCoordinator
{
    private readonly SemaphoreSlim _gate=new(1,1);
    private readonly SemaphoreSlim _joinGate=new(1,1);
    private readonly CancellationTokenSource _lifetime=new();
    private readonly DispatcherTimer _timer=new() { Interval=TimeSpan.FromSeconds(2) };
    private bool _disposed;
    private bool _recovering;
    private bool _checkBackendState = true;
    private DateTime _nextBackendCheckUtc;

    /// <summary>Requests a backend refresh through the existing serialized polling path.</summary>
    public Task SynchronizeAsync()
    {
        _checkBackendState = HasActive;
        return PollAsync();
    }
    /// <summary>Polls owned server state without waiting behind an active operation.</summary>
    private async Task PollAsync()
    {
        if(_disposed||_saved==null||!OwnsCheckpoint||!await _gate.WaitAsync(0))return;
        try {
            Evidence ??= _saved.LastEvidence ?? new(_saved.RunId,"Interrupted",0,0,0,0,"",false);
            if(_saved.Stopped) {
                if (!_realtime.CanInvoke) return;
                var pendingRun=await _api.GetRunAsync(_saved.Detail.Tournament.Id,_lifetime.Token);
                if(_saved.EndPhase=="Completed") { var current=await _api.GetTournamentAsync(_saved.Detail.Tournament.Id,_lifetime.Token);if(current.Tournament.Status=="Aborted") { _saved=_saved with{EndPhase="Stopped"};Save(); } }
                Evidence=Evidence! with{Phase=_saved.EndPhase};
                if(pendingRun?.Id==_saved.RunId&&(pendingRun.Active || _saved.PendingObservation is { Phase: "Stopped" }))await ReportAsync();
                Finish();return;
            }
            AgentTournamentDetail? fresh = null;
            if (_realtime.CanInvoke && (_checkBackendState || DateTime.UtcNow >= _nextBackendCheckUtc))
            {
                fresh = await _realtime.GetTournamentAsync(_saved.Detail.Tournament.Id, _lifetime.Token);
                _checkBackendState = false;
                _nextBackendCheckUtc = DateTime.UtcNow.AddSeconds(5);
                if (fresh.Tournament.Status == "Aborted") { await StopCoreAsync("Stopped"); return; }
            }
            // A stopped score snapshot is also durable shutdown intent. Resume
            // teardown if the Agent exited after snapshotting but before archiving.
            if (_saved.Detail.Tournament.Kind == "Deathmatch" && _saved.PendingObservation is { Phase: "Stopped" })
            {
                await StopCoreAsync("Stopped");
                return;
            }
            if (_saved.PendingReset is not null)
            {
                await ReconcileResetAsync();
                return;
            }
            if (_server is null || _server.HasExited)
            {
                var first = Evidence.Phase != "Interrupted";
                Evidence = Evidence with { Phase = "Interrupted", Recording = false };
                if (first)
                {
                    var target = _saved.PendingMapIndex is { } pendingMap
                        ? _saved.Detail.Maps.OrderBy(map => map.Order).ElementAtOrDefault(pendingMap)?.Name
                        : null;
                    _log.Error(target is not null
                        ? $"Owned server exited during transition to {target}. The previous map result is retained; the tournament is interrupted. Exit code: {_server?.ExitCode?.ToString() ?? "unavailable"}."
                        : $"Owned server exited before tournament completion. Exit code: {_server?.ExitCode?.ToString() ?? "unavailable"}.");
                    _saved = _saved with { RequestedStartMapIndex = null };
                    Save();
                    if (_saved.LaunchAttempted) await PreserveArtifactsAsync("Interrupted");
                }
                if (_saved.LaunchAttempted && _realtime.CanInvoke) await ReportAsync();
                return;
            }
            if(_saved.PendingMapIndex!=null) { await ReconcileMapAsync();return; }
            if(_saved.PendingOfficialMapIndex!=null) { await ReconcileOfficialMapAsync();return; }
            var observed=await ReadStateAsync();if(observed.Phase=="Paused"&&!observed.Paused)return;Evidence=observed;
            if (fresh is not null)
            {
                Evidence = await SynchronizeLinkedIdentitiesAsync(fresh, observed);
                Evidence = await SynchronizeWithdrawalsAsync(fresh, Evidence);
            }
            if (AgentWarmupFlow.IsStandalone(_saved.Detail) && _saved.RequestedStartMapIndex == Evidence.MapIndex &&
                Evidence.Phase is "Restarting" or "Live" or "Paused" or "MapComplete")
                MarkStandaloneStarted(Evidence);
            if (AgentWarmupFlow.IsStandalone(_saved.Detail) && Evidence.Phase == "Restarting")
            {
                await ProcessGameLinkCodesAsync(Evidence);
                return;
            }
            if(Evidence.Phase is "Idle" or "Restarting" or "Finalizing")return;
            await File.AppendAllTextAsync(EvidencePath(_saved.RunId),JsonSerializer.Serialize(Evidence,Json)+"\n",_lifetime.Token);
            if (_saved.RequestedStartMapIndex is not null)
            {
                if (AgentWarmupFlow.IsStandalone(_saved.Detail)) await StartStandaloneWhenReadyAsync(Evidence);
                else await StartRequestedBotsAsync(Evidence);
            }
            if (!_realtime.CanInvoke)
            {
                if (_saved.LastEvidence != Evidence) Save();
                return;
            }
            await ReportAsync();
            await PublishLivePlayersAsync();
            await ProcessGameLinkCodesAsync(Evidence);
            if(Evidence.Phase=="MapComplete") {
                await PreserveArtifactsAsync("MapComplete");
                if(Evidence.MapIndex+1>=_saved.Detail.Maps.Count) { await StopCoreAsync("Completed");return; }
                _saved=_saved with{PendingMapIndex=Evidence.MapIndex+1,OfficialMapIndex=null};Save();
                await ReconcileMapAsync();
            }
        }
        catch(Exception e) when(IsOperationalError(e)) { _log.Warning("Operational synchronization pending: "+e.Message); }
        finally { _gate.Release();Changed?.Invoke(); }
    }
    /// <summary>Stops polling, cancels outstanding work and releases owned runtime resources in the existing order.</summary>
    public void Dispose() { _disposed=true;_timer.Stop();_lifetime.Cancel();_server?.Dispose();StopDownloadsAsync().GetAwaiter().GetResult();_lifetime.Dispose(); }
    /// <summary>Starts the UI-dispatcher polling loop at its existing interval.</summary>
    private void StartPolling()
    {
        _timer.Tick+=async(_,_)=>{ await PollAsync();Changed?.Invoke(); };_timer.Start();
    }
}
