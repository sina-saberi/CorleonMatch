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

/// <summary>Reconciles durable map reset and transition intents with observed server state.</summary>
public sealed partial class TournamentOperationalCoordinator
{
    private async Task ResetMapAsync(ServerEvidence before)
    {
        if (before.Phase is not ("Warmup" or "Live" or "Paused") || _saved!.PendingMapIndex is not null)
            throw new TournamentOperationException("Only a current map in warmup or official play can be reset.");
        if (before.Phase == "Live")
        {
            await _server!.CommandAsync("cm_pause", _lifetime.Token);
            before = await ReadStateAsync();
            if (before.Phase != "Paused" || !before.Paused)
                throw new TournamentOperationException("The live map could not be paused for reset.");
        }
        Evidence = before with { Phase = "Resetting" };
        _saved = _saved with { PendingReset = new(Guid.NewGuid(), before), RequestedStartMapIndex = null };
        Save();
        await ReconcileResetAsync();
    }

    private async Task ReconcileResetAsync()
    {
        var saved = _saved!;
        var reset = saved.PendingReset!;
        var tournament = saved.Detail.Tournament;
        var mapIndex = reset.Initial.MapIndex;
        var standalone = AgentWarmupFlow.IsStandalone(saved.Detail);
        var map = saved.Detail.Maps.OrderBy(m => m.Order).ElementAt(mapIndex);
        var current = await _api.GetTournamentAsync(tournament.Id, _lifetime.Token);
        if (current.Tournament.Status == "Aborted")
        {
            await StopCoreAsync("Stopped");
            return;
        }
        PublishedState = current.Run;
        if (PublishedState?.Id != saved.RunId || PublishedState.Active != true)
            throw new TournamentOperationException("The active backend run no longer belongs to this map reset.");
        if (!reset.PreviousAttemptClosed)
        {
            Evidence = reset.Initial with { Phase = "Resetting" };
            await ReportAsync();
            if (_server is null) _server = DedicatedServerSession.Recover(saved.Installation, _log);
            if (_server is { HasExited: false })
            {
                await _server.CommandAsync("cm_stop", _lifetime.Token);
                var stopped = await ReadStateAsync();
                if (stopped.Phase != "Stopped" || stopped.Recording)
                    throw new TournamentOperationException("The previous map attempt is still recording.");
            }

            var demo = Path.Combine(saved.Installation, "cstrike", $"corleon_{saved.RunId}_{mapIndex}.dem");
            if (File.Exists(demo))
            {
                var folder = Path.Combine(_storage(), "abandoned", saved.RunId.ToString("N"), "map-" + mapIndex, reset.AttemptId.ToString("N"));
                Directory.CreateDirectory(folder);
                File.Move(demo, Path.Combine(folder, Path.GetFileName(demo)), overwrite: false);
            }
            reset = reset with { PreviousAttemptClosed = true };
            _saved = _saved! with
            {
                PendingReset = reset, LogAttemptId = reset.AttemptId, OfficialStartMapIndex = null, OfficialMapIndex = null, PendingOfficialMapIndex = null,
                WarmupMaps = ObservedWarmupMaps.Where(index => index != mapIndex).ToArray(),
                HalftimeMaps = ObservedHalftimeMaps.Where(index => index != mapIndex).ToArray()
            };
            Save();
        }
        if (_server is null) _server = DedicatedServerSession.Recover(saved.Installation, _log);
        if (_server is null || _server.HasExited)
        {
            _server?.Dispose();
            _server = null;
            DedicatedServerSession.ClearStoppedMarker(saved.Installation, tournament.Id);
            _server = await DedicatedServerSession.StartAsync(saved.Installation, _storage(), tournament.Id,
                ServerMap(map), AvailablePortPair(), _log, _lifetime.Token, saved.Detail.Capacity + 2, reset.AttemptId);
        }
        if (_server.LogAttemptId != reset.AttemptId)
            await _server.SwitchLogAttemptAsync(tournament.Id, reset.AttemptId, _lifetime.Token);
        var status = await _server.CommandAsync("cm_status", _lifetime.Token);
        var stateLine = status.Split('\n').SingleOrDefault(line => line.TrimStart().StartsWith("CM_STATE ", StringComparison.Ordinal));
        if (stateLine is null) throw new TournamentOperationException("Server reset status is unavailable.");
        using (var state = JsonDocument.Parse(stateLine.Trim()[9..]))
        {
            var phase = state.RootElement.GetProperty("phase").GetString();
            if (phase == "Stopped")
            {
                if (standalone)
                {
                    // Keep the current level and connected clients. The plugin
                    // clears the discarded score, player totals and live timer.
                    var reply = await _server.CommandAsync("cm_reset", _lifetime.Token);
                    if (reply.Contains("CM_ERROR", StringComparison.Ordinal))
                        throw TournamentOperationException.FromServerReply(reply, "The standalone map could not reset.");
                    Evidence = await ReadStateAsync();
                }
                else
                {
                    // Reload the same map through the current dedicated server. Clients
                    // stay connected and the old recording/log attempt has already ended.
                    try { await _server.CommandAsync("changelevel " + ServerMap(map), _lifetime.Token); }
                    catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
                    { _log.Info("Waiting for the reset map reload."); }
                    return;
                }
            }
            else if (phase == "Idle")
                await ConfigureMapAsync(mapIndex, _saved!.ReportSequence + 1, report: false);
            else
                Evidence = await ReadStateAsync();
        }
        if (!standalone && Evidence?.Phase == "Prepared")
        {
            await _server.CommandAsync("cm_warmup", _lifetime.Token);
            Evidence = await ReadStateAsync();
        }
        if (Evidence is not { Alpha: 0, Bravo: 0, Recording: false } || Evidence.MapIndex != mapIndex ||
            Evidence.Phase != (standalone ? "Prepared" : "Warmup"))
            throw new TournamentOperationException("The reset server has not confirmed a fresh map attempt.");
        await ReportAsync();
        _saved = _saved! with { PendingReset = null, RequestedStartMapIndex = standalone ? mapIndex : null };
        Save();
        if (standalone) await StartStandaloneWhenReadyAsync(Evidence);
        _log.Success("Current map reset. Discarded attempt excluded from reporting; fresh map confirmed.");
    }

    private async Task ReconcileOfficialMapAsync()
    {
        var saved = _saved!;
        var index = saved.PendingOfficialMapIndex!.Value;
        var map = saved.Detail.Maps.OrderBy(m => m.Order).ElementAt(index);
        var status = await _server!.CommandAsync("status", _lifetime.Token);
        if (!Regex.IsMatch(status, @"(?m)^\s*map\s*:\s*" + Regex.Escape(map.Name) + @"(?:\s|$)", RegexOptions.IgnoreCase))
        {
            var state = await ReadStateAsync();
            if (state.MapIndex != index || state.Phase != "Warmup" || state.Recording ||
                !string.Equals(state.Map, AgentWarmupFlow.PracticeMap(map), StringComparison.OrdinalIgnoreCase))
                throw new TournamentOperationException("Official map transition requires the verified warmup server.");
            try { await _server.CommandAsync("changelevel " + map.Name, _lifetime.Token); }
            catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
            { _log.Info("Waiting for the official map to load."); }
            return;
        }
        // This records a map load, never an official start. A crash/lost response
        // can replay configuration, but the existing start-intent guard still applies.
        _saved = saved with { OfficialMapIndex = index };
        Save();
        var response = await _server.CommandAsync("cm_status", _lifetime.Token);
        var line = response.Split('\n').Single(item => item.TrimStart().StartsWith("CM_STATE ", StringComparison.Ordinal));
        using var document = JsonDocument.Parse(line.TrimStart()[9..]);
        if (document.RootElement.GetProperty("phase").GetString() == "Idle")
            await ConfigureMapAsync(index, _saved.ReportSequence + 1, report: false);
        var prepared = await ReadStateAsync();
        if (prepared.MapIndex != index || prepared.Recording || prepared.Phase is not ("Prepared" or "Warmup"))
            throw new TournamentOperationException("Official map has not confirmed a safe pre-start state.");
        if (prepared.Phase == "Prepared") await _server.CommandAsync("cm_warmup", _lifetime.Token);
        Evidence = await ReadStateAsync();
        _saved = _saved with { PendingOfficialMapIndex = null };
        Save();
        await ReportAsync();
        _log.Info("Official map loaded. Waiting for every required player to reconnect and spawn before the requested start.");
    }

    private async Task ReconcileMapAsync()
    {
        var next=_saved!.PendingMapIndex!.Value;
        var map=_saved.Detail.Maps.OrderBy(m=>m.Order).ElementAt(next);
        var target=ServerMap(map);
        var status=await _server!.CommandAsync("status",_lifetime.Token);
        var observed=await ReadStateAsync();
        var targetLoaded=Regex.IsMatch(status,@"(?m)^\s*map\s*:\s*"+Regex.Escape(target)+@"(?:\s|$)",RegexOptions.IgnoreCase);
        if(targetLoaded && (observed.Phase=="Idle" || observed.MapIndex==next)) {
            if(observed.Phase=="Idle")await ConfigureMapAsync(next,_saved.ReportSequence+1);
            else Evidence=observed;
            _saved=_saved with{PendingMapIndex=null,RequestedStartMapIndex=null};Save();
            if(Evidence?.Phase=="Prepared")await _server.CommandAsync("cm_warmup",_lifetime.Token);
            return;
        }
        if(observed.Phase!="MapComplete"||observed.MapIndex!=next-1||observed.Recording)
            throw new TournamentOperationException(targetLoaded ? "Unexpected server map configuration during recovery." : "Map transition requires operator reconciliation.");
        // Retry only a completed-map change, never an official start. The durable intent survives a lost RCON response.
        // The next warmup can reuse the previous map's BSP, so its name alone cannot confirm the transition.
        try { await _server.CommandAsync("changelevel "+target,_lifetime.Token); }
        catch(Exception e) when(e is IOException or SocketException or OperationCanceledException) { _log.Info("Waiting for the owned server's map transition."); }
    }
}
