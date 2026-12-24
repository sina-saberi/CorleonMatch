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

/// <summary>Coordinates authorized tournament operations, server lifecycle and recovery.</summary>
public sealed class TournamentOperationalCoordinator : IDisposable
{
    private readonly AuthenticationClient _api;
    private readonly AgentRealtimeConnection _realtime;
    private readonly Func<string> _game, _storage, _user;
    private readonly AgentLog _log;
    private readonly SemaphoreSlim _gate=new(1,1);
    private readonly SemaphoreSlim _joinGate=new(1,1);
    public bool Joining { get; private set; }
    private readonly CancellationTokenSource _lifetime=new();
    private readonly DispatcherTimer _timer=new() { Interval=TimeSpan.FromSeconds(2) };
    private DedicatedServerSession? _server;
    private FastMapDownloads? _downloads;
    private bool _downloadChecked;
    private OperationCheckpoint? _saved;
    private string? _checkpointPath;
    private bool _disposed;
    private bool _recovering;
    private bool _checkBackendState = true;
    private DateTime _nextBackendCheckUtc;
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
        var path=Path.Combine(_storage(),"operations",run.Id.ToString("N")+".ended.dat");
        try
        {
            if(!File.Exists(path)||new FileInfo(path).Length>2*1024*1024)return ([],[]);
            var saved=JsonSerializer.Deserialize<OperationCheckpoint>(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser),Json);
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
        var action = AgentWarmupFlow.NextAction(phase);
        var canJoin = !Joining && ((!stale && detail.Tournament.CanJoin &&
            !string.IsNullOrWhiteSpace(detail.ServerEndpoint) && phase is "Prepared" or "Warmup" or "Live" or "Paused") ||
            (selected && phase is "Prepared" or "Warmup" or "Live" or "Paused"));
        return new(action, canOperate && AgentWarmupFlow.IsConfigured(detail) && action is not null &&
                (action != "start" || (selected && ReadyToStart(LivePlayers))),
            canOperate && phase == "Live", canOperate && phase == "Paused", canJoin,
            canOperate && selected && CanRecoverServer,
            canOperate && selected && phase is "Warmup" or "Live" or "Paused");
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
    private sealed record MapReset(Guid AttemptId, ServerEvidence Initial, [property: System.Text.Json.Serialization.JsonPropertyName("previousServerClosed")] bool PreviousAttemptClosed = false);
    private sealed record OperationCheckpoint(Guid RunId,string Owner,string Origin,string Installation,AgentTournamentDetail Detail,int ReportSequence,bool Stopped=false,string EndPhase="Stopped",ServerEvidence? LastEvidence=null,int? PendingMapIndex=null,bool LaunchAttempted=false,int? OfficialStartMapIndex=null,ServerEvidence? LastServerEvidence=null,ObserveTournamentRunCommand? PendingObservation=null,int? RequestedStartMapIndex=null,int[]? WarmupMaps=null,int[]? HalftimeMaps=null,string[]? AbsentPlayers=null,Guid? LogAttemptId=null,MapReset? PendingReset=null,int? OfficialMapIndex=null,int? PendingOfficialMapIndex=null);

    private string ServerMap(AgentMap map) => _saved?.OfficialMapIndex == map.Order - 1 || _saved?.PendingOfficialMapIndex == map.Order - 1
        ? map.Name : AgentWarmupFlow.PracticeMap(map);
    public TournamentOperationalCoordinator(AuthenticationClient api,AgentRealtimeConnection realtime,Func<string> game,Func<string> storage,Func<string> user,AgentLog log)
    {
        _api=api;_realtime=realtime;_game=game;_storage=storage;_user=user;_log=log;
        _timer.Tick+=async(_,_)=>{ await PollAsync();Changed?.Invoke(); };_timer.Start();
    }

    public Task SynchronizeAsync()
    {
        _checkBackendState = HasActive;
        return PollAsync();
    }
    private string CheckpointPath=>_checkpointPath ??=Path.Combine(_storage(),"operations","current.dat");
    private string EvidencePath(Guid runId) =>
        Path.Combine(Path.GetDirectoryName(CheckpointPath)!, $"{runId:N}{(_saved?.LogAttemptId is Guid attempt ? "_" + attempt.ToString("N") : "")}.evidence.jsonl");
    private void Save()
    {
        if (_saved is not null)
            _saved = _saved with
            {
                LastEvidence = Evidence,
                LastServerEvidence = Evidence is { Phase: not "Interrupted" } ? Evidence : _saved.LastServerEvidence
            };
        Directory.CreateDirectory(Path.GetDirectoryName(CheckpointPath)!);
        var bytes=ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(_saved,Json),null,DataProtectionScope.CurrentUser);
        var temp=CheckpointPath+".tmp";
        using(var file=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) { file.Write(bytes);file.Flush(true); }
        File.Move(temp,CheckpointPath,true);
    }
    public async Task RecoverAsync()
    {
        if(_recovering)return;
        _recovering=true;
        try {

        if(_saved!=null) { if(OwnsCheckpoint && _server==null && !_saved.Stopped) { _server=DedicatedServerSession.Recover(_saved.Installation,_log); if(_server is not null)await ConfigureDownloadsAsync(); }return; }
        if(!File.Exists(CheckpointPath))return;
        if(new FileInfo(CheckpointPath).Length>2*1024*1024)throw new IOException("Operational checkpoint exceeds size limit.");
        _saved=JsonSerializer.Deserialize<OperationCheckpoint>(ProtectedData.Unprotect(await File.ReadAllBytesAsync(CheckpointPath),null,DataProtectionScope.CurrentUser),Json)
            ?? throw new IOException("Invalid operational checkpoint.");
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

    private async Task StartClaimedServerAsync()
    {
        var saved = _saved!;
        ValidateInstallation(saved.Detail, saved.Installation);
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
                // Reload the same map through the current dedicated server. Clients
                // stay connected and the old recording/log attempt has already ended.
                try { await _server.CommandAsync("changelevel " + ServerMap(map), _lifetime.Token); }
                catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
                { _log.Info("Waiting for the reset map reload."); }
                return;
            }
            if (phase == "Idle")
                await ConfigureMapAsync(mapIndex, _saved!.ReportSequence + 1, report: false);
            else
                Evidence = await ReadStateAsync();
        }
        if (Evidence?.Phase == "Prepared")
        {
            await _server.CommandAsync("cm_warmup", _lifetime.Token);
            Evidence = await ReadStateAsync();
        }
        if (Evidence is not { Phase: "Warmup", Alpha: 0, Bravo: 0, Recording: false } || Evidence.MapIndex != mapIndex)
            throw new TournamentOperationException("The reset server has not confirmed fresh warmup.");
        await ReportAsync();
        _saved = _saved! with { PendingReset = null };
        Save();
        _log.Success("Current map reset. Discarded attempt excluded from reporting; fresh warmup confirmed.");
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

    private void ValidateInstallation(AgentTournamentDetail detail, string? installation = null)
    {
        if(!AgentWarmupFlow.IsConfigured(detail))throw new TournamentOperationException(AgentWarmupFlow.ConfigurationError);
        installation ??= _game();
        if(!GameInstallation.IsValid(installation)||!LocalStorage.Check(_storage(),installation).IsValid)throw new TournamentOperationException("Validate installation and storage first.");
        if(!File.Exists(Path.Combine(installation,"cstrike","addons","sourcemod","bin","sourcemod_mm.dll")) && !Directory.Exists(Path.Combine(installation,"cstrike","addons","sourcemod","plugins")))throw new TournamentOperationException("This CS:S installation requires MetaMod and SourceMod with cstrike/sdktools/sdkhooks extensions.");
        foreach (var name in detail.Maps.SelectMany(map => new[] { map.Name, AgentWarmupFlow.PracticeMap(map) }).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Regex.IsMatch(name, "^[A-Za-z0-9_-]{1,128}$")) throw new TournamentOperationException("Invalid tournament map name.");
            var file = Path.Combine(installation, "cstrike", "maps", name + ".bsp");
            if (!File.Exists(file)) throw new TournamentOperationException(
                $"Missing tournament map on the host: {name}. Install it on the host before starting warmup.",
                new FileNotFoundException($"Tournament map file was not found: {file}", file));
        }
    }
    private async Task InstallPluginAsync()
    {
        foreach(var name in new[]{"srcds","srcds_win64"})foreach(var process in Process.GetProcessesByName(name))using(process)if(!process.HasExited)throw new TournamentOperationException("A dedicated server already exists. Reconcile ownership first.");
        if (PortableAgent.IsPortable)
        {
            var pluginTarget = Path.Combine(_saved!.Installation, "cstrike", "addons", "sourcemod", "plugins", "corleon_match.smx");
            var gameDataTarget = Path.Combine(_saved.Installation, "cstrike", "addons", "sourcemod", "gamedata", "corleon_match.games.txt");
            await PortableAgent.CopyResourceAsync("CorleonMatch.Plugin.smx", pluginTarget, _lifetime.Token);
            await PortableAgent.CopyResourceAsync("CorleonMatch.Plugin.games.txt", gameDataTarget, _lifetime.Token);
            return;
        }
        var source=Path.Combine(AppContext.BaseDirectory,"ServerPlugin","corleon_match.smx");
        var script=Path.Combine(AppContext.BaseDirectory,"ServerPlugin","corleon_match.sp");
        var sourceFiles = new[] { script, Path.Combine(AppContext.BaseDirectory,"ServerPlugin","game_link_hash.inc"), Path.Combine(AppContext.BaseDirectory,"ServerPlugin","warmup-spawns.inc"), Path.Combine(AppContext.BaseDirectory,"ServerPlugin","warmup-navigation.inc") };
        if(!File.Exists(source)||sourceFiles.Any(file=>File.GetLastWriteTimeUtc(file)>File.GetLastWriteTimeUtc(source))) {
            var compilerRoot=Path.Combine(_saved!.Installation,"cstrike","addons","sourcemod","scripting");
            var compiler=new[]{"spcomp64.exe","spcomp.exe"}.Select(n=>Path.Combine(compilerRoot,n)).FirstOrDefault(File.Exists) ?? throw new TournamentOperationException("Publish with the compiled Corleon plugin, or provide the SourceMod scripting compiler in the selected installation.");
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach(var file in sourceFiles)hash.AppendData(await File.ReadAllBytesAsync(file,_lifetime.Token));
            var digest=Convert.ToHexString(hash.GetHashAndReset());
            source=Path.Combine(_storage(),"operations","runtime",digest+".smx");Directory.CreateDirectory(Path.GetDirectoryName(source)!);
            if(!File.Exists(source)) {
                var temporary=source+"."+Guid.NewGuid().ToString("N")+".smx";
                var start=new ProcessStartInfo(compiler){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                foreach(var argument in new[]{script,"-i"+Path.Combine(compilerRoot,"include"),"-o"+temporary})start.ArgumentList.Add(argument);
                using var build=Process.Start(start) ?? throw new IOException("Could not start the SourceMod compiler.");
                var output=build.StandardOutput.ReadToEndAsync();var errors=build.StandardError.ReadToEndAsync();
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);timeout.CancelAfter(TimeSpan.FromSeconds(15));
                try { await build.WaitForExitAsync(timeout.Token); }
                catch(OperationCanceledException) { if(!build.HasExited) { build.Kill(true);await build.WaitForExitAsync(CancellationToken.None); }throw; }
                var diagnostics=await output+await errors;
                if(build.ExitCode!=0||!File.Exists(temporary))throw new TournamentOperationException("The Corleon server plugin could not be compiled.", new InvalidOperationException(diagnostics[..Math.Min(diagnostics.Length,1500)]));
                File.Move(temporary,source,true);
                _log.Success("Corleon server plugin compiled from bundled source.");
            }
        }
        var target=Path.Combine(_saved!.Installation,"cstrike","addons","sourcemod","plugins","corleon_match.smx");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(source,target,true);
        File.Copy(Path.Combine(AppContext.BaseDirectory,"ServerPlugin","corleon_match.games.txt"),Path.Combine(_saved.Installation,"cstrike","addons","sourcemod","gamedata","corleon_match.games.txt"),true);
    }
    private async Task ConfigureMapAsync(int index,int sequence,bool report=true)
    {
        var detail=_saved!.Detail;var c=detail.Configuration;var w=detail.Warmup;
        await ConfigureDownloadsAsync();
        static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","").Replace("\n","")+"\"";
        var text=new StringBuilder("\"CorleonMatch\"\n{\n");
        void Field(string key,object value)=>text.AppendLine(Quote(key)+" "+Quote(Convert.ToString(value,CultureInfo.InvariantCulture)!));
        Field("run",_saved.RunId.ToString());Field("mapIndex",index);Field("sequence",sequence);
        Field("rounds",c.Rounds);Field("switchAfter",c.SwitchAfter);Field("roundTime",c.RoundTime);Field("buyTime",c.BuyTime);Field("freezeTime",c.FreezeTime);Field("bombTime",c.BombTime);Field("startMoney",c.StartMoney);
        Field("warmupEnabled",1);
        Field("warmupCombat",detail.Maps.OrderBy(m=>m.Order).ElementAt(index).WarmupEnabled&&_saved.OfficialMapIndex!=index&&_saved.PendingOfficialMapIndex!=index?1:0);
        Field("friendlyFire",c.FriendlyFire?1:0);Field("warmupFriendlyFire",w.FriendlyFire?1:0);
        var weapons=detail.WarmupWeapons.Except(detail.RestrictedWeapons).ToArray();if(w.Enabled&&weapons.Length==0)throw new TournamentOperationException("Warmup has no unrestricted weapons.");
        Field("allowed",string.Join(',',weapons));Field("banned",string.Join(',',detail.RestrictedWeapons));
        text.AppendLine("\"roster\"\n{");
        for(int i=0;i<detail.Roster.Count;i++)
        {
            var p=detail.Roster[i];
            text.AppendLine(Quote(i.ToString(CultureInfo.InvariantCulture))+"\n{");
            Field("id",p.UserId);Field("name",p.DisplayName);Field("gameId",p.GameId??"");
            Field("bot",p.IsBot?1:0);Field("team",p.Team=="Alpha"?3:2);
            Field("absent",_saved.AbsentPlayers?.Contains(p.UserId)==true?1:0);
            if(p.IsBot)Field("difficulty",TournamentBotDifficulty.ForPlayer(p.UserId));
            text.AppendLine("}");
        }
        text.AppendLine("}\n}");
        var key=$"{_saved.RunId:N}_{index}";
        var path=Path.Combine(_saved.Installation,"cstrike","addons","sourcemod","configs","corleon",key+".cfg");Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path,text.ToString(),_lifetime.Token);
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
        if (state.Phase is not ("Prepared" or "Warmup")) return state;
        var roster = _saved!.Detail.Roster.ToArray();
        var changed = false;
        for (var index = 0; index < roster.Length; index++)
        {
            var old = roster[index];
            if (old.IsBot || !string.IsNullOrEmpty(old.GameId)) continue;
            var fresh = detail.Roster.SingleOrDefault(p => p.UserId == old.UserId);
            if (fresh?.GameId is not { Length: 17 } gameId || !gameId.All(char.IsAsciiDigit) || !Regex.IsMatch(old.UserId, "^[A-Za-z0-9_-]{1,128}$")) continue;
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
        if (state.Phase is not ("Prepared" or "Warmup") || _linkRequests.Length == 0) return;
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
                _log.Warning("Game linking request could not be checked. It will be retried while warmup remains active.");
                break;
            }
        }
    }
    private async Task ReportAsync()
    {
        if(_saved==null||Evidence==null)return;
        var endpoint=Evidence.Phase is "Prepared" or "Warmup" or "Live" or "Paused" or "MapComplete" ? AdvertisedEndpoint(_server?.Port??27015) : "";
        if (_saved.PendingObservation is { } pending) await PublishAsync(pending);
        if (PublishedState is { } published && published.Id == _saved.RunId && published.Phase == Evidence.Phase &&
            published.MapIndex == Evidence.MapIndex && published.Alpha == Evidence.Alpha && published.Bravo == Evidence.Bravo &&
            published.Endpoint == endpoint) return;
        var observation = new ObserveTournamentRunCommand(_saved.RunId, Evidence.Phase, Evidence.MapIndex,
            _saved.ReportSequence + 1, Evidence.Alpha, Evidence.Bravo, endpoint);
        _saved = _saved with { ReportSequence = observation.Sequence, PendingObservation = observation };
        Save();
        await PublishAsync(observation);
    }

    private async Task PublishAsync(ObserveTournamentRunCommand observation)
    {
        PublishedState = await _realtime.ObserveAsync(observation, _lifetime.Token);
        if (PublishedState.Id != observation.RunId || PublishedState.Sequence != observation.Sequence)
            throw new TournamentOperationException("The backend acknowledged different tournament evidence.");
        _saved = _saved! with { PendingObservation = null };
        Save();
    }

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
                if(pendingRun?.Id==_saved.RunId&&pendingRun.Active)await ReportAsync();
                Finish();return;
            }
            if (_saved.PendingReset is not null)
            {
                await ReconcileResetAsync();
                return;
            }
            AgentTournamentDetail? fresh = null;
            if (_realtime.CanInvoke && (_checkBackendState || DateTime.UtcNow >= _nextBackendCheckUtc))
            {
                fresh = await _realtime.GetTournamentAsync(_saved.Detail.Tournament.Id, _lifetime.Token);
                _checkBackendState = false;
                _nextBackendCheckUtc = DateTime.UtcNow.AddSeconds(5);
                if (fresh.Tournament.Status == "Aborted") { await StopCoreAsync("Stopped"); return; }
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
            if(Evidence.Phase is "Idle" or "Restarting" or "Finalizing")return;
            await File.AppendAllTextAsync(EvidencePath(_saved.RunId),JsonSerializer.Serialize(Evidence,Json)+"\n",_lifetime.Token);
            if (_saved.RequestedStartMapIndex is not null) await StartRequestedBotsAsync(Evidence);
            if (!_realtime.CanInvoke)
            {
                if (_saved.LastEvidence != Evidence) Save();
                return;
            }
            await ReportAsync();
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

    private async Task PreserveArtifactsAsync(string outcome)
    {
        if(_saved==null)return;
        var folder=Path.Combine(_storage(),"artifacts",_saved.RunId.ToString("N"),"map-"+(Evidence?.MapIndex??0),outcome == "MapComplete" ? "official" : Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        // A committed map snapshot is immutable across checkpoint replay after a crash.
        if (outcome == "MapComplete" && File.Exists(Path.Combine(folder, "manifest.json")))
        {
            DemoPreserved?.Invoke();
            return;
        }
        var sources=new List<string>();var game=Path.Combine(_saved.Installation,"cstrike");
        var demo=Path.Combine(game,$"corleon_{_saved.RunId}_{Evidence?.MapIndex??0}.dem");if(File.Exists(demo))sources.Add(demo);
        var logs=Path.Combine(game,"logs",DedicatedServerSession.LogDirectory(_saved.Detail.Tournament.Id,_saved.LogAttemptId));if(Directory.Exists(logs))sources.AddRange(Directory.GetFiles(logs,"*.log"));
        var artifacts=new List<object>();
        foreach(var source in sources) {
            var destination=Path.Combine(folder,Path.GetFileName(source));
            var before = new FileInfo(source); var sourceBytes = before.Length; var sourceWrite = before.LastWriteTimeUtc;
            await using(var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
            await using(var output=new FileStream(destination + ".partial",FileMode.Create,FileAccess.Write,FileShare.None)) { await input.CopyToAsync(output,_lifetime.Token);await output.FlushAsync(_lifetime.Token);output.Flush(true); }
            var after = new FileInfo(source);
            if(after.Length != sourceBytes || after.LastWriteTimeUtc != sourceWrite) throw new IOException("Capture changed during preservation; retry after finalization.");
            File.Move(destination + ".partial", destination, true);
            await using var verify=File.OpenRead(destination);var hash=Convert.ToHexString(await SHA256.HashDataAsync(verify,_lifetime.Token)).ToLowerInvariant();
            artifacts.Add(new{File=Path.GetFileName(destination),Bytes=verify.Length,Sha256=hash});
        }
        var rosterEvidence=_server!=null&&!_server.HasExited?await _server.CommandAsync("cm_roster",_lifetime.Token):"Unavailable after interruption";
        // Publish the commit marker atomically only after every artifact has been flushed.
        var manifestPath = Path.Combine(folder, "manifest.json");
        var manifestTemp = Path.Combine(folder, "manifest.json.tmp");
        var preservedDemo = Path.Combine(folder, Path.GetFileName(demo));
        var demoComplete = false;
        if(File.Exists(preservedDemo)) { using var framed = File.OpenRead(preservedDemo); demoComplete = CaptureIntegrityValidator.HasCompleteDemoFraming(framed); }
        var rawLines = Directory.EnumerateFiles(folder,"*.log").Where(p=>!Path.GetFileName(p).Equals("console.log",StringComparison.OrdinalIgnoreCase)).SelectMany(File.ReadLines);
        var certification = CaptureIntegrityValidator.Validate(_saved.RunId,Evidence?.MapIndex??0,(Evidence?.Alpha??0)+(Evidence?.Bravo??0),demoComplete,rawLines);
        await File.WriteAllTextAsync(Path.Combine(folder,"capture-validation.json"),JsonSerializer.Serialize(certification,Json),_lifetime.Token);
        _log.Info($"Capture validation: {certification.Status}; {certification.OfficialRounds} official rounds; {certification.Problems.Count} integrity problems. Accuracy: {certification.Capabilities["firearmAccuracy"].Status}.");
        var manifestBytes = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{SchemaVersion=1,_saved.RunId,_saved.Detail,Outcome=outcome,State=Evidence,CaptureIntegrity="Unverified",Certification=certification,RosterEvidence=rosterEvidence,Artifacts=artifacts},Json));
        await using (var marker = new FileStream(manifestTemp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await marker.WriteAsync(manifestBytes, _lifetime.Token);
            await marker.FlushAsync(_lifetime.Token);
            marker.Flush(true);
        }
        File.Move(manifestTemp, manifestPath, true);
        _log.Success("Match evidence preserved locally. Structural demo verification remains pending.");
        if (outcome == "MapComplete") DemoPreserved?.Invoke();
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
        if(_server!=null&&!_server.HasExited) { await _server.CommandAsync("cm_stop",_lifetime.Token);await _server.CommandAsync("tv_stoprecord",_lifetime.Token);await Task.Delay(1500,_lifetime.Token);await PreserveArtifactsAsync(end);await _server.StopAsync(_lifetime.Token); }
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
        try { var run=await _api.GetRunAsync(_saved.Detail.Tournament.Id,_lifetime.Token); if(run?.Id==_saved.RunId)await ReportAsync();Finish(); }
        catch(Exception e) when(e is System.Net.Http.HttpRequestException or OperationCanceledException) { _log.Warning("Server stopped; backend acknowledgement pending. The global tournament lock remains held until synchronization."); }
    }
    private void Finish() { File.Move(CheckpointPath,Path.Combine(Path.GetDirectoryName(CheckpointPath)!,_saved!.RunId.ToString("N")+".ended.dat"),true);_saved=null;_server?.Dispose();_server=null;Changed?.Invoke(); }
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
    public async Task<AgentOperationReceipt> LaunchJoinAsync(AgentTournamentDetail detail)
    {
        if (!_joinGate.Wait(0)) return FailOperation(detail.Tournament.Id, "AgentBusy");
        Joining=true;Changed?.Invoke();
        try {
            var fresh=await _realtime.GetTournamentAsync(detail.Tournament.Id,_lifetime.Token);
            var endpoint=AuthorizedJoinEndpoint(fresh);
            var address=endpoint.Address;
            var installation=GameInstallation.Normalize(_saved?.Detail.Tournament.Id==detail.Tournament.Id?_saved.Installation:_game())??throw new TournamentOperationException("Invalid game installation.");
            if(!GameInstallation.IsValid(installation))throw new TournamentOperationException("Validate the selected game installation first.");
            var clients=0;int? runningClient=null;var launcherRunning=false;
            foreach(var name in new[]{"Counter-Strike_Source","cstrike_win64","cstrike","hl2"})
                foreach(var process in Process.GetProcessesByName(name))using(process)
                {
                    if(process.HasExited)continue;
                    var existing=GameClientLauncher.GetProcessPath(process);
                    if(!string.Equals(Path.GetDirectoryName(existing),Path.TrimEndingDirectorySeparator(installation),StringComparison.OrdinalIgnoreCase))
                        throw new TournamentOperationException("Another game installation is running. Connect from its console or close it first.");
                    if(name!="Counter-Strike_Source" && ++clients>1)
                        throw new TournamentOperationException("Multiple game clients are running; select the desired client manually.");
                    if(name=="Counter-Strike_Source")launcherRunning=true;else runningClient=process.Id;
                }
            JoinTournamentId=detail.Tournament.Id;
            JoinCommand=GameClientLauncher.ConnectCommand(address,endpoint.Port);
            if(!runningClient.HasValue&&!launcherRunning)
            {
                var start=GameClientLauncher.CreateJoin(installation,address,endpoint.Port);
                using var launched=Process.Start(start)??throw new TournamentOperationException("Game launcher did not start.");
            }
            var client=await WaitForRunningClientAsync(installation,_lifetime.Token);
            if(client is null)throw new TournamentOperationException("The game command window was not ready in time. Use the displayed console command.");
            using(client)
            {
                // Initialization can outlive endpoint authorization. Refresh it
                // before sending the command to the now-ready game window.
                fresh=await _realtime.GetTournamentAsync(detail.Tournament.Id,_lifetime.Token);
                endpoint=AuthorizedJoinEndpoint(fresh);
                JoinCommand=GameClientLauncher.ConnectCommand(endpoint.Address,endpoint.Port);
                await GameClientCommand.JoinAsync(client.Id,installation,endpoint.Address,endpoint.Port,_lifetime.Token);
            }
            _log.Info("Connection requested: "+JoinCommand+". Server admission is not yet confirmed; console fallback remains available.");
            Changed?.Invoke();
            return CompletedOperation;
        }catch(Exception e) when(IsOperationalError(e)) { return FailOperation(detail.Tournament.Id, "Launch & Join", e); }
        finally { Joining=false;_joinGate.Release();Changed?.Invoke(); }
    }
    private static async Task<Process?> WaitForRunningClientAsync(string installation,CancellationToken cancellationToken)
    {
        var deadline=DateTime.UtcNow.AddSeconds(45);
        while(DateTime.UtcNow<deadline)
        {
            foreach(var name in new[]{"cstrike_win64","cstrike","hl2"})
                foreach(var process in Process.GetProcessesByName(name))
                {
                    if(process.HasExited) { process.Dispose(); continue; }
                    try
                    {
                        var path=GameClientLauncher.GetProcessPath(process);
                        if(string.Equals(Path.GetDirectoryName(path),Path.TrimEndingDirectorySeparator(installation),StringComparison.OrdinalIgnoreCase)&&GameClientCommand.HasCommandWindow(process))return process;
                    }
                    catch(InvalidOperationException) { }
                    catch(Win32Exception) { }
                    process.Dispose();
                }
            await Task.Delay(250,cancellationToken);
        }
        return null;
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
    public void Dispose() { _disposed=true;_timer.Stop();_lifetime.Cancel();_server?.Dispose();StopDownloadsAsync().GetAwaiter().GetResult();_lifetime.Dispose(); }
}
