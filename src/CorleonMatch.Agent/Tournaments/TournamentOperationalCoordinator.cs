using System.Security.Cryptography;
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
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Threading;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Coordinates authorized tournament operations, server lifecycle and recovery.</summary>
public sealed partial class TournamentOperationalCoordinator : IDisposable
{
    private readonly AuthenticationClient _api;
    private readonly AgentRealtimeConnection _realtime;
    private readonly Func<string> _game, _storage, _user;
    private readonly AgentLog _log;
    public bool Joining { get; private set; }
    private DedicatedServerSession? _server;
    private FastMapDownloads? _downloads;
    private bool _downloadChecked;
    private OperationCheckpoint? _saved;
    private readonly OperationCheckpointStore _checkpoints;
    private readonly MatchArtifactPreserver _artifactPreserver;
    private readonly TournamentServerProvisioner _provisioner;
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    public ServerEvidence? Evidence { get; private set; }
    private ServerEvidence? _playerSnapshot;
    private LivePlayerState[] _livePlayers = [];
    private DateTime _playersReceivedUtc;
    private PlayerAbsence[]? _attendance;
    private GameLinkRequest[] _linkRequests = [];
    private sealed record GameLinkRequest(int Serial, int Account, string? Proof)
    {
        public override string ToString() => "Game linking request";
    }
    public IReadOnlyList<PlayerAbsence> Attendance => _attendance ?? [];
    public bool CanChangeAttendance(AgentTournamentDetail? detail) => detail?.Tournament.CanManage == true &&
        OwnsCheckpoint && TournamentId == detail.Tournament.Id && !Busy && _saved?.PendingReset is null && _saved?.PendingOfficialMapIndex is null &&
        _server is { HasExited: false } && _attendance is not null &&
        Evidence?.Phase is "Warmup" or "Live" or "Paused";
    private bool ReadyToStart(IReadOnlyList<LivePlayerState> players) =>
        _saved is not null && (_playerSnapshot?.AbsenceCount is null || _attendance is not null) &&
        LivePlayerSnapshot.RosterReady(_saved.Detail.Roster, players, Attendance.Where(a => a.Absent).Select(a => a.PlayerId).ToArray());
    public IReadOnlyList<LivePlayerState> LivePlayers => _server is { HasExited: false } &&
        LivePlayerSnapshot.IsCurrent(Evidence,_playerSnapshot,_playersReceivedUtc,DateTime.UtcNow) ? _livePlayers : [];
    public IReadOnlyCollection<int> ObservedWarmupMaps => _saved?.WarmupMaps ?? [];
    public IReadOnlyCollection<int> ObservedHalftimeMaps => _saved?.HalftimeMaps ?? [];
    public (IReadOnlyCollection<int> Warmups,IReadOnlyCollection<int> Halftimes) ReadCompletedPhaseProgress(AgentTournamentDetail detail)
    {
        if(detail.Run is not {} run || string.IsNullOrWhiteSpace(_storage()))return ([],[]);

        try
        {
            var saved = _checkpoints.ReadEnded(run.Id);
            if(saved is null || !saved.Stopped || saved.RunId!=run.Id || saved.Detail.Tournament.Id!=detail.Tournament.Id ||
                saved.Owner!=_user() || saved.Origin!=_api.Origin)return ([],[]);
            return (saved.WarmupMaps??[],saved.HalftimeMaps??[]);
        }
        catch(Exception e) when(IsOperationalError(e)){ return ([],[]); }
    }
    public Guid? JoinTournamentId { get; private set; }
    public string JoinCommand { get; private set; } = "";
    public TournamentRunState? PublishedState { get; private set; }
    public Guid? TournamentId=>_saved?.Detail.Tournament.Id;
    public Guid? RunId=>_saved?.RunId;
    public bool HasActive=>_saved!=null||_recovering;
    public bool OwnsCheckpoint=>_saved!=null&&_saved.Owner==_user()&&_saved.Origin==_api.Origin;
    public bool CanRecoverServer => OwnsCheckpoint && !_saved!.Stopped &&
        Evidence is { Phase: "Interrupted", Alpha: 0, Bravo: 0 } evidence &&
        _saved.PendingMapIndex is null && _saved.OfficialStartMapIndex != evidence.MapIndex &&
        (_server is null || _server.HasExited);
    public bool Busy { get; private set; }
    public AgentOperationControls Controls(AgentTournamentDetail? detail, bool stale = false)
    {
        if (detail is null) return new(null, false, false, false, false, false);
        var selected = TournamentId == detail.Tournament.Id;
        var phase = selected ? Evidence?.Phase ?? "Starting" : detail.Run?.Phase ?? detail.Tournament.Status;
        var canOperate = detail.Tournament.CanManage && !Busy && (!stale || selected) &&
            (!HasActive || (OwnsCheckpoint && selected && _saved?.PendingReset is null && _saved?.PendingOfficialMapIndex is null && _saved?.RequestedStartMapIndex is null)) &&
            (detail.Run?.Active != true || (OwnsCheckpoint && selected));
        var standalone = AgentWarmupFlow.IsStandalone(detail);
        var joinablePhase = phase is "Prepared" or "Warmup" or "Live" or "Paused" ||
            (standalone && phase == "Restarting");
        var action = AgentWarmupFlow.NextAction(phase, standalone);
        if (standalone && detail.Roster.Count == 0) action = null;
        var canJoin = !Joining && ((!stale && detail.Tournament.CanJoin &&
            !string.IsNullOrWhiteSpace(detail.ServerEndpoint) && joinablePhase) || (selected && joinablePhase));
        return new(action, canOperate && (standalone || AgentWarmupFlow.IsConfigured(detail)) && action is not null &&
                (standalone || action != "start" || (selected && ReadyToStart(LivePlayers))),
            canOperate && phase == "Live", canOperate && phase == "Paused", canJoin,
            canOperate && selected && CanRecoverServer,
            canOperate && selected && phase is "Warmup" or "Live" or "Paused",
            canOperate && detail.Tournament.Kind == "Deathmatch" && phase is "Live" or "Paused");
    }

    public async Task<AgentOperationControls> ReadRemoteControlsAsync(Guid tournamentId)
    {
        try { return Controls(await _api.GetTournamentAsync(tournamentId, _lifetime.Token)); }
        catch (Exception error) when (IsOperationalError(error))
        { return new(null, false, false, false, false, false); }
    }
    public event Action? Changed;
    public event Action<Guid, AgentOperationReceipt>? OperationFailed;
    private static readonly AgentOperationReceipt CompletedOperation = new(true, "OperationFinished");
    public event Action? DemoPreserved;

    private string ServerMap(AgentMap map) => _saved?.OfficialMapIndex == map.Order - 1 || _saved?.PendingOfficialMapIndex == map.Order - 1
        ? map.Name : AgentWarmupFlow.PracticeMap(map);
    public TournamentOperationalCoordinator(AuthenticationClient api,AgentRealtimeConnection realtime,Func<string> game,Func<string> storage,Func<string> user,AgentLog log)
    {
        _api=api;_realtime=realtime;_game=game;_storage=storage;_user=user;_log=log;
        _checkpoints = new OperationCheckpointStore(storage);
        _artifactPreserver = new MatchArtifactPreserver(storage, log);
        _provisioner = new TournamentServerProvisioner(game, storage, log);
        StartPolling();
    }

    private string CheckpointPath => _checkpoints.CurrentPath;
    private string EvidencePath(Guid runId) =>
        Path.Combine(Path.GetDirectoryName(CheckpointPath)!, $"{runId:N}{(_saved?.LogAttemptId is Guid attempt ? "_" + attempt.ToString("N") : "")}.evidence.jsonl");
    /// <summary>Updates recovery evidence before persisting the current operation.</summary>
    private void Save()
    {
        if (_saved is not null)
            _saved = _saved with
            {
                LastEvidence = Evidence,
                LastServerEvidence = Evidence is { Phase: not "Interrupted" } ? Evidence : _saved.LastServerEvidence
            };
        _checkpoints.Save(_saved);
    }
    public async Task<AgentOperationReceipt> ExecuteRemoteAsync(AgentOperation operation)
    {
        try
        {
            var detail = await _api.GetTournamentAsync(operation.TournamentId, _lifetime.Token);
            if (!detail.Tournament.CanManage || detail.Tournament.Version != operation.ExpectedVersion)
                return FailOperation(operation.TournamentId, "TournamentChanged");
            if (operation.Action == "withdraw")
            {
                return operation.PlayerId is { } playerId
                    ? await SetAttendanceAsync(detail, playerId, true, requireWarmup: true)
                    : FailOperation(operation.TournamentId, "AgentNotReady");
            }
            if (operation.Action == "stop")
            {
                if (TournamentId != operation.TournamentId || !OwnsCheckpoint)
                    return FailOperation(operation.TournamentId, "NotOwned");
                return await StopOperationAsync(operation.TournamentId);
            }
            var controls = Controls(detail);
            var allowed = operation.Action switch
            {
                "warmup" or "start" => controls.CanStart && controls.StartAction == operation.Action,
                "pause" => controls.CanPause,
                "resume" => controls.CanResume,
                "join" => controls.CanJoin,
                "recover" => controls.CanRecover,
                "reset" => controls.CanReset,
                "finish" => controls.CanFinish,
                _ => false
            };
            if (!allowed) return FailOperation(operation.TournamentId, Busy ? "AgentBusy" : "AgentNotReady");
            return operation.Action == "join"
                ? await LaunchJoinAsync(detail)
                : await ExecuteAsync(detail, operation.Action, operation.ExpectedVersion);
        }
        catch (Exception error) when (IsOperationalError(error))
        {
            return FailOperation(operation.TournamentId, "Web operation", error);
        }
    }

    public async Task<AgentOperationReceipt> ExecuteAsync(AgentTournamentDetail selected,string action, Guid? expectedVersion = null)
    {
        if (Busy) return FailOperation(selected.Tournament.Id, "AgentBusy");
        Busy=true;Changed?.Invoke();
        var acquired = false;
        try {
            // A status poll can briefly own the same gate while the operator
            // controls are enabled. Wait for synchronization instead of dropping
            // an otherwise valid command at that timing boundary.
            acquired = await _gate.WaitAsync(TimeSpan.FromSeconds(10), _lifetime.Token);
            if(!acquired)throw new TournamentOperationException("Server synchronization is still in progress. Try the operation again.");
            if(_saved==null&&File.Exists(CheckpointPath))await RecoverAsync();
            if(_saved!=null&&!OwnsCheckpoint)throw new TournamentOperationException("Sign in with the active tournament operator account before controlling this server.");
            var detail=selected;
            try { detail=action=="recover" ? await _api.GetTournamentAsync(selected.Tournament.Id,_lifetime.Token)
                    : await _realtime.GetTournamentAsync(selected.Tournament.Id,_lifetime.Token); }
            catch(System.Net.Http.HttpRequestException e) when(action!="recover"&&e.StatusCode==null&&_saved?.Detail.Tournament.Id==selected.Tournament.Id) { detail=_saved.Detail;_log.Warning("Using the authorized active snapshot while backend is unavailable."); }
            catch(OperationCanceledException) when(action!="recover"&&!_lifetime.IsCancellationRequested && _saved?.Detail.Tournament.Id==selected.Tournament.Id) { detail=_saved.Detail;_log.Warning("Backend timed out; using the authorized active snapshot."); }
            if(!detail.Tournament.CanManage)throw new TournamentOperationException("Operator permission is required.");
            if (expectedVersion is { } version && detail.Tournament.Version != version)
                throw new TournamentOperationException("Tournament configuration changed before the operation began.");
            if(_saved==null) {
                if(action is not ("warmup" or "start"))throw new TournamentOperationException("No owned server is running.");
                ValidateInstallation(detail);
                var runId=Guid.NewGuid();
                _saved=new(runId,_user(),_api.Origin,_game(),detail,0);
                Save();
                await StartClaimedServerAsync();
            }
            if(_saved.Detail.Tournament.Id!=selected.Tournament.Id)throw new TournamentOperationException("Another local tournament is active.");
            if (_saved.PendingReset is not null) throw new TournamentOperationException("The current map reset is still being reconciled.");
            if (action == "recover")
            {
                if (!_saved.LaunchAttempted && CanRecoverServer)
                    await StartClaimedServerAsync();
                else
                    await RestartInterruptedServerAsync(detail);
                return CompletedOperation;
            }
            if(_server==null)throw new TournamentOperationException("Owned server is interrupted. Use tray Exit to reconcile and terminate this tournament.");
            var before=await ReadStateAsync();
            if (action == "start") before = await SynchronizeWithdrawalsAsync(detail, before);
            if (action == "reset")
            {
                await ResetMapAsync(before);
                return CompletedOperation;
            }
            if (AgentWarmupFlow.IsStandalone(detail) && action == "start")
            {
                if (before.Phase != "Prepared") throw new TournamentOperationException("The match is not ready to start.");
                _saved = _saved with { RequestedStartMapIndex = before.MapIndex };
                Save();
                await StartStandaloneWhenReadyAsync(before);
                return CompletedOperation;
            }
            if (action == "finish" && detail.Tournament.Kind == "Deathmatch")
            {
                var response = await _server.CommandAsync("cm_finish", _lifetime.Token);
                if (response.Contains("CM_ERROR", StringComparison.Ordinal))
                    throw TournamentOperationException.FromServerReply(response, "The game server could not finish Deathmatch.");
                Evidence = await ReadStateAsync();
                if (Evidence.Phase != "MapComplete")
                    throw new TournamentOperationException("The server has not confirmed the final Deathmatch result.");
                await ReportAsync();
                return CompletedOperation;
            }
            // Official play requires the actual server warmup phase, including delayed bot starts.
            if(action=="start" && before.Phase!="Live" && !AgentWarmupFlow.CanStartOfficial(before.Phase))
                throw new TournamentOperationException("Start warmup before starting the official match.");
            if (action == "start" && before.Phase != "Live" &&
                !ReadyToStart(_livePlayers))
                throw new TournamentOperationException("Every roster player must be connected, on the assigned team and have spawned during this warmup before official start.");
            if (action == "start" && AgentWarmupFlow.NeedsOfficialMap(detail.Maps.OrderBy(m => m.Order).ElementAt(before.MapIndex), before.Map))
            {
                _saved = _saved with { PendingOfficialMapIndex = before.MapIndex, RequestedStartMapIndex = before.MapIndex };
                Save();
                await ReconcileOfficialMapAsync();
                return CompletedOperation;
            }
            if (action == "warmup")
            {
                _saved = _saved with { RequestedStartMapIndex = null };
                Save();
            }
            if (action == "start" && AgentWarmupFlow.CanStartOfficial(before.Phase) &&
                _saved.Detail.Roster.Count > 0 && _saved.Detail.Roster.All(player => player.IsBot))
            {
                _saved = _saved with { RequestedStartMapIndex = before.MapIndex };
                Save();
                await StartRequestedBotsAsync(before);
                return CompletedOperation;
            }
            if(action=="warmup" && !AgentWarmupFlow.IsConfigured(detail))throw new TournamentOperationException(AgentWarmupFlow.ConfigurationError);
            var expected=action switch { "warmup"=>"Warmup","start"=>"Live","pause"=>"Paused","resume"=>"Live",_=>throw new ArgumentException("Unknown operation.") };
            if(before.Phase==expected) { Evidence=before;return CompletedOperation; }
            if (action == "start")
            {
                _saved = _saved with { OfficialStartMapIndex = before.MapIndex };
                Save();
            }
            var reply=await _server.CommandAsync("cm_"+action,_lifetime.Token);
            if(reply.Contains("CM_ERROR",StringComparison.Ordinal))
            {
                if (action == "start")
                {
                    _saved = _saved with { OfficialStartMapIndex = null };
                    Save();
                }
                throw TournamentOperationException.FromServerReply(reply, "The game server rejected the operation.");
            }
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);timeout.CancelAfter(TimeSpan.FromSeconds(15));
            while(true) { var state=await ReadStateAsync();if(state.Phase==expected && (expected!="Paused" || state.Paused) && (expected!="Live" || !state.Paused)) { Evidence=state;break; } await Task.Delay(250,timeout.Token); }
            _log.Success($"Server confirmed {Evidence.Phase}.");
            await ReportAsync();
            return CompletedOperation;
        }
        catch(Exception e) when(IsOperationalError(e)) {
            if(e is HttpRequestException { StatusCode: not null } &&
                _saved is { LaunchAttempted: false } && _server is null) {
                try { var run=await _api.GetRunAsync(_saved.Detail.Tournament.Id,_lifetime.Token);if(run?.Id!=_saved.RunId)Finish(); }
                catch (Exception recoveryError) when (IsOperationalError(recoveryError))
                { _log.Warning("Claim reconciliation pending; retry recovery before starting another operation."); }
            }
            return FailOperation(selected.Tournament.Id, "Tournament operation", e);
        }
        finally { if(acquired)_gate.Release();Busy=false;Changed?.Invoke(); }
    }

    public async Task<AgentOperationReceipt> SetAttendanceAsync(AgentTournamentDetail detail, string playerId, bool absent, bool requireWarmup = false)
    {
        if (!CanChangeAttendance(detail))
            return FailOperation(detail.Tournament.Id, Busy ? "AgentBusy" : "AgentNotReady");
        Busy = true; Changed?.Invoke();
        var acquired = false;
        try
        {
            acquired = await _gate.WaitAsync(TimeSpan.FromSeconds(10), _lifetime.Token);
            if (!acquired) throw new TournamentOperationException("Server synchronization is still in progress.");
            var fresh = await _realtime.GetTournamentAsync(detail.Tournament.Id, _lifetime.Token);
            if (!fresh.Tournament.CanManage || !OwnsCheckpoint || TournamentId != fresh.Tournament.Id ||
                !Regex.IsMatch(playerId, "^[A-Za-z0-9_-]{1,128}$") || !_saved!.Detail.Roster.Any(p => p.UserId == playerId) ||
                (!absent && !fresh.Roster.Any(p => p.UserId == playerId)) ||
                (requireWarmup && (fresh.Tournament.Version != detail.Tournament.Version || fresh.Run?.Phase != "Warmup")))
                throw new TournamentOperationException("Operator permission and a frozen roster identity are required.");
            Evidence = await ReadStateAsync();
            if (_attendance is null || Evidence.Phase is not ("Warmup" or "Live" or "Paused"))
                throw new TournamentOperationException("Attendance changes require warmup or an active map.");
            if (requireWarmup && Evidence.Phase != "Warmup")
                throw new TournamentOperationException("Permanent withdrawal requires actual game server warmup.");
            var reply = await _server!.CommandAsync($"cm_attendance {playerId} {(absent ? 1 : 0)}", _lifetime.Token);
            if (reply.Contains("CM_ERROR", StringComparison.Ordinal) || reply.Contains("Unknown command", StringComparison.OrdinalIgnoreCase))
                throw TournamentOperationException.FromServerReply(reply, "The game server rejected the operation.");
            Evidence = await ReadStateAsync();
            if (_attendance is null || (_attendance.Any(p => p.PlayerId == playerId && p.RequestedAbsent) != absent))
                throw new TournamentOperationException("Server attendance change was not confirmed.");
            Save();
            _log.Info(absent ? "Player marked temporarily absent." : "Player restored to the assigned team.");
            return CompletedOperation;
        }
        catch (Exception error) when (IsOperationalError(error))
        { return FailOperation(detail.Tournament.Id, "Attendance change", error); }
        finally { if (acquired) _gate.Release(); Busy = false; Changed?.Invoke(); }
    }

    private async Task<ServerEvidence> SynchronizeWithdrawalsAsync(AgentTournamentDetail detail, ServerEvidence state)
    {
        if (state.Phase is not ("Warmup" or "Live" or "Paused")) return state;
        var withdrawn = _saved!.Detail.Roster.Where(player => !detail.Roster.Any(current => current.UserId == player.UserId)).ToArray();
        foreach (var player in withdrawn)
        {
            if (_attendance?.Any(a => a.PlayerId == player.UserId && a.RequestedAbsent) == true) continue;
            if (_attendance is null || !Regex.IsMatch(player.UserId, "^[A-Za-z0-9_-]{1,128}$"))
                throw new TournamentOperationException("A withdrawn participant requires confirmed server attendance support.");
            var reply = await _server!.CommandAsync($"cm_attendance {player.UserId} 1", _lifetime.Token);
            if (reply.Contains("CM_ERROR", StringComparison.Ordinal) || reply.Contains("Unknown command", StringComparison.OrdinalIgnoreCase))
                throw TournamentOperationException.FromServerReply(reply, "The game server rejected the operation.");
            state = await ReadStateAsync();
            if (_attendance?.Any(a => a.PlayerId == player.UserId && a.RequestedAbsent &&
                (state.Phase != "Warmup" || a.Absent)) != true)
                throw new TournamentOperationException("Withdrawn participant exclusion was not confirmed.");
        }
        return state;
    }

    /// <summary>Validates server prerequisites.</summary>
    private void ValidateInstallation(AgentTournamentDetail detail, string? installation = null) => _provisioner.ValidateInstallation(detail, installation);
    /// <summary>Installs the plugin for the owned server.</summary>
    private Task InstallPluginAsync() => _provisioner.InstallPluginAsync(_saved!.Installation, _lifetime.Token);
    private async Task ConfigureMapAsync(int index,int sequence,bool report=true)
    {
        await ConfigureDownloadsAsync();
        var key = await TournamentServerProvisioner.WriteMapConfigurationAsync(_saved!, index, sequence, _lifetime.Token);
        if (_saved!.Detail.Tournament.Kind == "Deathmatch")
            await PrepareDeathmatchAsync(_saved.Detail.Maps.Single().Name);
        var reply=await _server!.CommandAsync("cm_load "+key,_lifetime.Token);
        if(reply.Contains("CM_ERROR",StringComparison.Ordinal)||reply.Contains("Unknown command",StringComparison.OrdinalIgnoreCase))throw TournamentOperationException.FromServerReply(reply, "The game server could not load the tournament configuration.");
        var state=await ReadStateAsync();if(state.Phase!="Prepared"||state.MapIndex!=index)throw new TournamentOperationException("Corleon server plugin did not confirm configuration; inspect SourceMod errors.");
        Evidence=state;
        if (report) await ReportAsync();
    }

    private async Task ConfigureDownloadsAsync()
    {
        if (!_downloadChecked)
        {
            try
            {
                var address = IPEndPoint.Parse(AdvertisedEndpoint(1)).Address;
                _downloads = await FastMapDownloads.StartAsync(_saved!.Installation,
                    _saved.Detail.Maps.SelectMany(m => new[] { m.Name, AgentWarmupFlow.PracticeMap(m) }).Distinct(StringComparer.OrdinalIgnoreCase), address, _lifetime.Token);
                _downloadChecked = true;
                if (_downloads is not null) _log.Info("LAN FastDL available for the selected tournament maps.");
            }
            catch (Exception error) when (IsOperationalError(error))
            {
                _log.Warning("FastDL could not start. Players missing a large map may need to download it separately: " + error.Message);
                return;
            }
        }
        if (_downloads is not null)
            await _server!.CommandAsync($"sv_downloadurl \"{_downloads.BaseUrl}\"", _lifetime.Token);
    }

    private async Task StopDownloadsAsync()
    {
        if (_downloads is not null) await _downloads.DisposeAsync();
        _downloads = null;
        _downloadChecked = false;
    }
    private async Task<ServerEvidence> ReadStateAsync()
    {
        var response=await _server!.CommandAsync("cm_status",_lifetime.Token);
        var line=response.Split('\n').SingleOrDefault(l=>l.TrimStart().StartsWith("CM_STATE ",StringComparison.Ordinal));
        if(line==null)throw new TournamentOperationException("Corleon SourceMod plugin is unavailable.");
        var raw=line[(line.IndexOf("CM_STATE ",StringComparison.Ordinal)+9)..].Trim();
        // Plugin prints a compact GUID without hyphens; Guid deserialization accepts this form.
        var state=JsonSerializer.Deserialize<ServerEvidence>(raw,Json) ?? throw new InvalidDataException("Invalid server state.");
        if(state.RunId!=_saved!.RunId)throw new TournamentOperationException("Server run identity differs from local ownership.");
        _livePlayers=LivePlayerSnapshot.Parse(response,state,_saved.Detail.Roster);
        _attendance=LivePlayerSnapshot.ParseAttendance(response,state,_saved.Detail.Roster);
        _linkRequests = response.Split('\n').Select(l => l.TrimStart()).Where(l => l.StartsWith("CM_LINK_REQUEST ", StringComparison.Ordinal))
            .Select(l => JsonSerializer.Deserialize<GameLinkRequest>(l[16..], Json)).OfType<GameLinkRequest>()
            .Where(r => r.Serial > 0 && r.Account != 0).ToArray();
        if (_attendance is not null && state.Phase != "Idle")
        {
            var requested = _attendance.Where(p => p.RequestedAbsent).Select(p => p.PlayerId).Order(StringComparer.Ordinal).ToArray();
            if (!( _saved.AbsentPlayers ?? []).SequenceEqual(requested))
            {
                _saved = _saved with { AbsentPlayers = requested };
                Save();
            }
        }
        _playerSnapshot=state;
        _playersReceivedUtc=DateTime.UtcNow;
        if(state.Phase=="Warmup" && !ObservedWarmupMaps.Contains(state.MapIndex))
            _saved=_saved with { WarmupMaps=ObservedWarmupMaps.Append(state.MapIndex).ToArray() };
        if(state.HalftimeComplete==true && !ObservedHalftimeMaps.Contains(state.MapIndex))
            _saved=_saved with { HalftimeMaps=ObservedHalftimeMaps.Append(state.MapIndex).ToArray() };
        return state;
    }

    private async Task<ServerEvidence> SynchronizeLinkedIdentitiesAsync(AgentTournamentDetail detail, ServerEvidence state)
    {
        if (!CanLinkGameIdentity(state.Phase)) return state;
        var roster = _saved!.Detail.Roster.ToArray();
        var changed = false;
        for (var index = 0; index < roster.Length; index++)
        {
            var old = roster[index];
            if (old.IsBot) continue;
            var fresh = detail.Roster.SingleOrDefault(p => p.UserId == old.UserId);
            if (fresh?.GameId is not { Length: 17 } gameId || gameId == old.GameId ||
                !gameId.All(char.IsAsciiDigit) || !Regex.IsMatch(old.UserId, "^[A-Za-z0-9_-]{1,128}$")) continue;
            var reply = await _server!.CommandAsync($"cm_bind_identity {old.UserId} {gameId}", _lifetime.Token);
            if (!reply.Contains("CM_IDENTITY_BOUND", StringComparison.Ordinal)) throw new TournamentOperationException("Server did not confirm the linked game identity.");
            roster[index] = old with { GameId = gameId };
            _saved = _saved with { Detail = _saved.Detail with { Roster = roster.ToArray() } };
            Save();
            changed = true;
        }
        return changed ? await ReadStateAsync() : state;
    }

    private async Task ProcessGameLinkCodesAsync(ServerEvidence state)
    {
        if (!CanLinkGameIdentity(state.Phase) || _linkRequests.Length == 0) return;
        foreach (var request in _linkRequests.Take(4))
        {
            try
            {
                var gameId = (76561197960265728UL + unchecked((uint)request.Account)).ToString(CultureInfo.InvariantCulture);
                if (request.Proof is not { Length: 64 } proof || !proof.All(char.IsAsciiHexDigit)) continue;
                var result = await _api.RedeemGameLinkCodeAsync(_saved!.RunId, state.MapIndex, gameId, proof, _lifetime.Token);
                await _server!.CommandAsync($"cm_link_result {request.Serial} {request.Account} {proof} {(result?.Linked == true ? 1 : 0)}", _lifetime.Token);
            }
            catch (Exception error) when (IsOperationalError(error))
            {
                _log.Warning("Game linking request could not be checked. It will be retried while admission remains available.");
                break;
            }
        }
    }
    private bool CanLinkGameIdentity(string phase) => phase is "Prepared" or "Warmup" ||
        (_saved is not null && AgentWarmupFlow.IsStandalone(_saved.Detail) && phase is "Restarting" or "Live" or "Paused");
    private async Task StartRequestedBotsAsync(ServerEvidence state)
    {
        var saved = _saved!;
        if (saved.RequestedStartMapIndex != state.MapIndex ||
            !AgentWarmupFlow.CanStartOfficial(state.Phase) || saved.OfficialStartMapIndex == state.MapIndex) return;
        if (!ReadyToStart(_livePlayers)) return;
        if (AgentWarmupFlow.NeedsOfficialMap(saved.Detail.Maps.OrderBy(m => m.Order).ElementAt(state.MapIndex), state.Map))
            throw new TournamentOperationException("Official play cannot start on a warmup-only map.");
        // Persist the explicit request as consumed before sending RCON. Lost acknowledgements must not replay a start.
        _saved = saved with { OfficialStartMapIndex = state.MapIndex, RequestedStartMapIndex = null };
        Save();
        var reply = await _server!.CommandAsync("cm_start", _lifetime.Token);
        if (reply.Contains("CM_ERROR", StringComparison.Ordinal))
        {
            _saved = _saved with { OfficialStartMapIndex = null };
            Save();
            throw TournamentOperationException.FromServerReply(reply, "The game server rejected the operation.");
        }
        _log.Info("Official match start requested by the operator for this map.");
    }
    private static int AvailablePortPair()
    {
        var network=IPGlobalProperties.GetIPGlobalProperties();
        var used=network.GetActiveTcpListeners().Concat(network.GetActiveUdpListeners()).Select(p=>p.Port).ToHashSet();
        for(int port=27015;port<27055;port+=2)if(!used.Contains(port)&&!used.Contains(port+1))return port;
        throw new TournamentOperationException("No free game/SourceTV port pair is available between 27015 and 27054.");
    }
    private static string AdvertisedEndpoint(int port)
    {
        var configured=Environment.GetEnvironmentVariable("CORLEONMATCH_SERVER_ADDRESS");
        if(!string.IsNullOrWhiteSpace(configured)&&IPAddress.TryParse(configured,out var ip)&&!IPAddress.IsLoopback(ip))return new IPEndPoint(ip,port).ToString();
        var address=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).OrderByDescending(n=>n.GetIPProperties().GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork))
            .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address).FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a));
        return new IPEndPoint(address??IPAddress.Loopback,port).ToString();
    }
    /// <summary>Preserves evidence for the current operation and signals uploads only after successful official preservation.</summary>
    private async Task PreserveArtifactsAsync(string outcome)
    {
        if (_saved is null || AgentWarmupFlow.IsStandalone(_saved.Detail)) return;
        await _artifactPreserver.PreserveAsync(_saved, Evidence, outcome,
            () => _server is not null && !_server.HasExited
                ? _server.CommandAsync("cm_roster", _lifetime.Token)
                : Task.FromResult("Unavailable after interruption"),
            _lifetime.Token);
        if (outcome == "MapComplete") DemoPreserved?.Invoke();
    }

    public async Task<string> GetAuthorizedJoinCommandAsync(AgentTournamentDetail detail)
    {
        var fresh=await _realtime.GetTournamentAsync(detail.Tournament.Id,_lifetime.Token);
        var endpoint=AuthorizedJoinEndpoint(fresh);
        return GameClientLauncher.ConnectCommand(endpoint.Address,endpoint.Port);
    }
    private static IPEndPoint AuthorizedJoinEndpoint(AgentTournamentDetail fresh)
    {
        if(!fresh.Tournament.CanJoin || fresh.Run is not { Active: true, Phase: "Prepared" or "Warmup" or "Live" or "Paused" } || string.IsNullOrWhiteSpace(fresh.ServerEndpoint))
            throw new TournamentOperationException("No authorized ready server endpoint is available.");
        return GameClientLauncher.ParseEndpoint(fresh.ServerEndpoint);
    }
    /// <summary>Serializes join requests and translates client launch failures into operation receipts.</summary>
    public async Task<AgentOperationReceipt> LaunchJoinAsync(AgentTournamentDetail detail)
    {
        if (!_joinGate.Wait(0)) return FailOperation(detail.Tournament.Id, "AgentBusy");
        Joining=true;Changed?.Invoke();
        try {
            var fresh=await _realtime.GetTournamentAsync(detail.Tournament.Id,_lifetime.Token);
            var endpoint=AuthorizedJoinEndpoint(fresh);
            var installation=GameInstallation.Normalize(_saved?.Detail.Tournament.Id==detail.Tournament.Id?_saved.Installation:_game())??throw new TournamentOperationException("Invalid game installation.");
            if(!GameInstallation.IsValid(installation))throw new TournamentOperationException("Validate the selected game installation first.");
            await TournamentClientJoin.JoinAsync(installation, endpoint,
                async () => AuthorizedJoinEndpoint(await _realtime.GetTournamentAsync(detail.Tournament.Id, _lifetime.Token)),
                command => { JoinTournamentId = detail.Tournament.Id; JoinCommand = command; },
                _lifetime.Token);
            _log.Info("Connection requested: "+JoinCommand+". Server admission is not yet confirmed; console fallback remains available.");
            Changed?.Invoke();
            return CompletedOperation;
        }catch(Exception e) when(IsOperationalError(e)) { return FailOperation(detail.Tournament.Id, "Launch & Join", e); }
        finally { Joining=false;_joinGate.Release();Changed?.Invoke(); }
    }
    private AgentOperationReceipt FailOperation(Guid? tournamentId, string operation, Exception error)
    {
        var diagnostic = error is TournamentOperationException { InnerException: { } inner }
            ? $"{error.Message} {inner.Message}"
            : error.Message;
        _log.Error($"{operation}: {diagnostic}");
        return error switch
        {
            TournamentOperationException => FailOperation(tournamentId, "AgentOperationFailed", error.Message),
            AgentRealtimeRejection { StatusCode: HttpStatusCode.Conflict,
                ErrorCode: "RosterNotReady" or "AnotherTournamentActive" or "TournamentChanged" } rejection =>
                FailOperation(tournamentId, rejection.ErrorCode),
            HttpRequestException { StatusCode: HttpStatusCode.Conflict, Message:
                "All active participants must be ready and assigned, with players on both teams." } =>
                FailOperation(tournamentId, "RosterNotReady"),
            HttpRequestException { StatusCode: HttpStatusCode.Conflict, Message:
                "Another tournament is active. Complete or explicitly stop its owned server first." } =>
                FailOperation(tournamentId, "AnotherTournamentActive"),
            HttpRequestException { StatusCode: HttpStatusCode.Conflict } =>
                FailOperation(tournamentId, "TournamentChanged"),
            HttpRequestException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden } or UnauthorizedAccessException =>
                FailOperation(tournamentId, "OperationForbidden"),
            HttpRequestException { StatusCode: HttpStatusCode.NotFound } =>
                FailOperation(tournamentId, "TournamentUnavailable"),
            HttpRequestException or SocketException => FailOperation(tournamentId, "OperationConnectionFailed"),
            OperationCanceledException => FailOperation(tournamentId, "OperationUnconfirmed"),
            IOException => FailOperation(tournamentId, "OperationStorageFailed"),
            _ => FailOperation(tournamentId, "AgentOperationFailed")
        };
    }

    private AgentOperationReceipt FailOperation(Guid? tournamentId, string code, string? message = null)
    {
        var receipt = new AgentOperationReceipt(false, code, message);
        if (tournamentId is { } id) OperationFailed?.Invoke(id, receipt);
        return receipt;
    }

    private static bool IsOperationalError(Exception e)=>e is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or System.Net.Http.HttpRequestException or SocketException or OperationCanceledException or JsonException or CryptographicException or System.ComponentModel.Win32Exception;

}
