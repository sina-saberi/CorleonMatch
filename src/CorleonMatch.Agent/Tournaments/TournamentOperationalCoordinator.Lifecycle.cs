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

/// <summary>Coordinates startup, interrupted server recovery and safe shutdown.</summary>
public sealed partial class TournamentOperationalCoordinator
{
    public async Task RecoverAsync()
    {
        if(_recovering)return;
        _recovering=true;
        try {

        if(_saved!=null) { if(OwnsCheckpoint && _server==null && !_saved.Stopped) { _server=DedicatedServerSession.Recover(_saved.Installation,_log); if(_server is not null)await ConfigureDownloadsAsync(); }return; }
        _saved = await _checkpoints.ReadCurrentAsync(_api.Origin);
        if (_saved is null) return;
        if(_saved.Owner!=_user()||_saved.Origin!=_api.Origin) { throw new TournamentOperationException("This operational checkpoint belongs to another account or backend. Sign in with its operator account."); }
        if (!_saved.Stopped)
            _server = DedicatedServerSession.Recover(_saved.Installation, _log);
        if (_server is not null) await ConfigureDownloadsAsync();
        if (_saved.LastServerEvidence is null && _saved.LastEvidence is { Phase: not "Interrupted" } lastServerEvidence)
            _saved = _saved with { LastServerEvidence = lastServerEvidence };
        Evidence=(_saved.LastEvidence ?? new(_saved.RunId,"Interrupted",0,0,0,0,"",false)) with{Phase=_saved.Stopped?_saved.EndPhase:"Interrupted",Recording=false};
        _log.Warning("Recovered active operation. Reconciling server evidence; match-start commands will not be replayed.");Changed?.Invoke();
        await PollAsync();

        } catch(Exception e) when(IsOperationalError(e)) { _log.Error("Operational recovery requires operator attention: "+e.Message); }
        finally { _recovering=false;Changed?.Invoke(); }
    }
    private async Task ReconcileAbortedOwnershipAsync(string installation, Guid currentTournamentId)
    {
        if (_server is not null) return;
        var root = GameInstallation.Normalize(installation) ?? throw new TournamentOperationException("Invalid game installation.");
        var previousId = ServerOwnershipReconciliation.ReadPreviousTournament(root);
        if (previousId is null || previousId == currentTournamentId) return;
        var previous = await _api.GetTournamentAsync(previousId.Value, _lifetime.Token);
        if (!previous.Tournament.CanManage || previous.Tournament.Status != "Aborted")
            throw new TournamentOperationException("The previous server belongs to a tournament that has not been aborted. Stop or recover that tournament first.");
        ServerOwnershipReconciliation.ArchiveStopped(root, previousId.Value);
        _log.Info($"Archived exited-server ownership for aborted tournament {previousId.Value}.");
    }

    private async Task StartClaimedServerAsync()
    {
        var saved = _saved!;
        ValidateInstallation(saved.Detail, saved.Installation);
        await ReconcileAbortedOwnershipAsync(saved.Installation, saved.Detail.Tournament.Id);
        // A lost response can only be retried with the persisted claim ID.
        PublishedState = await _realtime.ClaimAsync(
            new(saved.Detail.Tournament.Id, saved.RunId, saved.Detail.Tournament.Version), _lifetime.Token);
        if (PublishedState.Id != saved.RunId || !PublishedState.Active || PublishedState.MapIndex != 0 ||
            PublishedState.Phase is not ("Starting" or "Interrupted"))
            throw new TournamentOperationException("The backend did not confirm the original startup claim.");
        await InstallPluginAsync();
        _saved = saved with { LaunchAttempted = true, ReportSequence = Math.Max(saved.ReportSequence, PublishedState.Sequence) };
        Save();
        var map = saved.Detail.Maps.OrderBy(item => item.Order).First();
        _server = await DedicatedServerSession.StartAsync(saved.Installation, _storage(), saved.Detail.Tournament.Id,
            ServerMap(map), AvailablePortPair(), _log, _lifetime.Token, saved.Detail.Capacity + 2);
        await ConfigureMapAsync(0, 0);
    }

    private async Task RestartInterruptedServerAsync(AgentTournamentDetail detail)
    {
        var saved = _saved!;
        var evidence = Evidence!;
        var run = detail.Run;
        if (!CanRecoverServer || detail.Tournament.Status != "Ongoing" ||
            run is not { Active: true, Phase: "Interrupted", Alpha: 0, Bravo: 0 } ||
            run.Id != saved.RunId || run.MapIndex != evidence.MapIndex)
            throw new TournamentOperationException("Only a server interrupted before the current map officially started can be restarted.");

        await ReconcileAbortedOwnershipAsync(saved.Installation, saved.Detail.Tournament.Id);
        var demo = Path.Combine(saved.Installation, "cstrike", $"corleon_{saved.RunId}_{run.MapIndex}.dem");
        var history = EvidencePath(saved.RunId);
        var previous = saved.LastServerEvidence;
        if (File.Exists(history))
        {
            await foreach (var line in File.ReadLinesAsync(history, _lifetime.Token))
            {
                var entry = JsonSerializer.Deserialize<ServerEvidence>(line, Json);
                if (entry?.RunId == saved.RunId && entry.MapIndex == run.MapIndex)
                {
                    if (entry.Phase is not ("Prepared" or "Warmup") || entry.Recording)
                        throw new TournamentOperationException("The interrupted map has official play evidence and requires operator review.");
                    if (previous is null || entry.Sequence > previous.Sequence)
                        previous = entry;
                }
            }
        }
        if (File.Exists(demo))
            throw new TournamentOperationException("The interrupted map has an official recording and requires operator review.");
        var currentPlayers = detail.Roster.Where(player => !player.IsBot)
            .ToDictionary(player => player.UserId);
        var roster = saved.Detail.Roster.Select(player => player.IsBot ? player :
            currentPlayers.TryGetValue(player.UserId, out var current)
                ? player with { GameId = current.GameId, DisplayName = current.DisplayName }
                : player with { GameId = null }).ToArray();
        var restored = saved.Detail with { Roster = roster };
        ValidateInstallation(restored, saved.Installation);
        var map = restored.Maps.OrderBy(item => item.Order).ElementAt(run.MapIndex);
        var restartFirstStartup = false;
        if (previous is null && run.MapIndex == 0 && saved.LaunchAttempted)
        {
            _server?.Dispose();
            _server=DedicatedServerSession.Recover(saved.Installation,_log);
            if(_server is not null)
            {
                await FinishInterruptedStartupAsync(saved, restored, run, map);
                return;
            }
            var logRoot=Path.Combine(saved.Installation,"cstrike","logs","corleon_"+saved.Detail.Tournament.Id.ToString("N"));
            var logs=Directory.Exists(logRoot)?Directory.GetFiles(logRoot,"*.log")
                .Where(p=>Regex.IsMatch(Path.GetFileName(p),@"\A[lL][0-9]{7}\.log\z")).ToArray():[];
            if(logs.Length>256 || logs.Any(p=>new FileInfo(p).Length>16L*1024*1024) ||
                logs.Sum(p=>new FileInfo(p).Length)>32L*1024*1024 ||
                !StartupRecoveryPolicy.CanRestartFirstStartup(evidence,saved.LaunchAttempted,saved.OfficialStartMapIndex,
                    File.Exists(demo),previous,logs.SelectMany(File.ReadLines)))
                throw new TournamentOperationException("Startup evidence does not establish a safe pre-match restart. Operator review required.");
            restartFirstStartup=true;
        }
        if (!restartFirstStartup && (previous?.MapIndex != run.MapIndex || previous.Phase is not ("Prepared" or "Warmup") || previous.Recording))
            throw new TournamentOperationException("No verified pre-match state is available for the interrupted map.");
        await PreserveArtifactsAsync("Interrupted");
        _server?.Dispose();
        _server = null;
        DedicatedServerSession.ClearStoppedMarker(saved.Installation, saved.Detail.Tournament.Id);
        _saved = saved with { Detail = restored, LaunchAttempted = true, ReportSequence = Math.Max(saved.ReportSequence, run.Sequence) };
        Save();
        await InstallPluginAsync();
        _server = await DedicatedServerSession.StartAsync(saved.Installation, _storage(), detail.Tournament.Id,
            ServerMap(map), AvailablePortPair(), _log, _lifetime.Token, restored.Capacity + 2, saved.LogAttemptId);
        try
        {
            await ConfigureMapAsync(run.MapIndex, evidence.Sequence, report: false);
        }
        catch (Exception error) when (IsOperationalError(error))
        {
            // Return to the interrupted checkpoint if configuration fails before the replacement is usable.
            await _server.StopAsync(_lifetime.Token);
            _server.Dispose();
            _server = null;
            Evidence = evidence;
            Save();
            throw;
        }
        await ReportAsync();
        _log.Success(previous?.Phase == "Warmup"
            ? "Tournament server recovered. Start warmup when players reconnect."
            : "Tournament server recovered. Players can reconnect to the same tournament.");
    }

    private async Task FinishInterruptedStartupAsync(OperationCheckpoint saved, AgentTournamentDetail detail,
        TournamentRunState run, AgentMap map)
    {
        _server ??= DedicatedServerSession.Recover(saved.Installation, _log)
            ?? throw new TournamentOperationException("The startup server is gone and there is no verified pre-match state.");
        try
        {
            var response = await _server.CommandAsync("cm_status", _lifetime.Token);
            var line = response.Split('\n').SingleOrDefault(item => item.TrimStart().StartsWith("CM_STATE ", StringComparison.Ordinal))
                ?? throw new TournamentOperationException("The owned server did not report startup state.");
            using var state = JsonDocument.Parse(line.TrimStart()[9..]);
            var fields = state.RootElement;
            if (fields.GetProperty("runId").GetString() != "" ||
                fields.GetProperty("phase").GetString() != "Idle" ||
                !string.Equals(fields.GetProperty("map").GetString(), ServerMap(map), StringComparison.OrdinalIgnoreCase) ||
                fields.GetProperty("recording").GetBoolean())
                throw new TournamentOperationException("The owned server is no longer in its original unconfigured startup state.");
            _saved = saved with { Detail = detail, ReportSequence = Math.Max(saved.ReportSequence, run.Sequence) };
            Save();
            await ConfigureMapAsync(run.MapIndex, 0, report: false);
        }
        catch (Exception error) when (IsOperationalError(error))
        {
            _server.Dispose();
            _server = null;
            throw;
        }
        await ReportAsync();
        _log.Success("Recovered the owned startup server under the existing tournament run.");
    }

    public async Task<bool> StopAsync(Guid? expectedTournamentId = null) => (await StopOperationAsync(expectedTournamentId)).Succeeded;

    private async Task<AgentOperationReceipt> StopOperationAsync(Guid? expectedTournamentId)
    {
        await _gate.WaitAsync();Busy=true;Changed?.Invoke();
        try { if (expectedTournamentId is { } id && TournamentId != id) throw new TournamentOperationException("The active tournament changed."); if(_saved!=null&&!OwnsCheckpoint)throw new TournamentOperationException("Sign in with the recorded operator account to stop its server."); if(_saved!=null)await StopCoreAsync("Stopped");return CompletedOperation; }
        catch(Exception e) when(IsOperationalError(e)) { return FailOperation(expectedTournamentId ?? TournamentId, "Safe shutdown blocked", e); }
        finally { Busy=false;_gate.Release();Changed?.Invoke(); }
    }
    private async Task StopCoreAsync(string end)
    {
        if(_saved==null)return;
        if(_server!=null&&!_server.HasExited)
        {
            await _server.CommandAsync("cm_stop",_lifetime.Token);
            if (end == "Stopped" && _saved.Detail.Tournament.Kind == "Deathmatch")
            {
                Evidence = await ReadStateAsync();
                if (Evidence.Phase != "Stopped") throw new TournamentOperationException("The server has not confirmed Deathmatch shutdown.");
                // Snapshot totals durably before terminating the process. Reconnection retries
                // this stopped observation without turning an administrative abort into completion.
                var scores = await ReadStandaloneScoresAsync();
                var observation = new ObserveTournamentRunCommand(_saved.RunId, "Stopped", Evidence.MapIndex,
                    _saved.ReportSequence + 1, Evidence.Alpha, Evidence.Bravo, "", scores);
                _saved = _saved with { ReportSequence = observation.Sequence, PendingObservation = observation };
                Save();
            }
            await _server.CommandAsync("tv_stoprecord",_lifetime.Token);
            await Task.Delay(1500,_lifetime.Token);
            await PreserveArtifactsAsync(end);
            await _server.StopAsync(_lifetime.Token);
        }
        else
        {
            await PreserveArtifactsAsync("Interrupted");
            _server?.Dispose();
            _server = null;
            if (_saved.LaunchAttempted) DedicatedServerSession.ClearStoppedMarker(_saved.Installation, _saved.Detail.Tournament.Id);
        }
        _server?.Dispose();_server=null;
        await StopDownloadsAsync();
        _saved=_saved with{Stopped=true,EndPhase=end};Save();
        Evidence=(Evidence??new(_saved.RunId,end,0,0,0,0,"",false)) with{Phase=end,Recording=false};
        try { var run=await _api.GetRunAsync(_saved.Detail.Tournament.Id,_lifetime.Token); if(run?.Id==_saved.RunId && (run.Active || _saved.PendingObservation is { Phase: "Stopped" }))await ReportAsync();Finish(); }
        catch(Exception e) when(e is System.Net.Http.HttpRequestException or OperationCanceledException) { _log.Warning("Server stopped; backend acknowledgement pending. Synchronization will resume after reconnecting."); }
    }
    private void Finish() { _checkpoints.Archive(_saved!.RunId);_saved=null;_server?.Dispose();_server=null;Changed?.Invoke(); }
}
