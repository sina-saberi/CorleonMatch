using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.Localization;
using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Realtime.Contracts.Commands;
using System.Windows.Threading;

namespace CorleonMatch.Agent.ViewModels;

public sealed record PhasePreview(string Name, string Detail, string Color, string Background, bool IsCompleted=false, bool IsCurrent=false);
public sealed record PlayerPreview(string Name, bool? Alive, bool IsAbsent = false)
{
    public bool IsDead => Alive == false;
    public string LifeState => IsAbsent ? "Temporarily absent" : Alive is true ? "Alive" : Alive is false ? "Dead" : "Unavailable";
}
public sealed record AttendancePreview(string Name, string Team, string State, string Action, RelayCommand Toggle);

public sealed class TournamentViewModel : ViewModelBase
{
    private GameIdentity? _gameIdentity;
    public GameIdentity? GameIdentity { get => _gameIdentity; set => SetProperty(ref _gameIdentity, value); }
    private string _status = "No tournament selected";
    private string _map = "No map selected";
    private string _phase = "No tournament selected";
    private string _lastSync = "Not synced";
    private string _syncState = "Not synced";
    private string _notice = "";
    private IReadOnlyList<PhasePreview> _phases = [];
    private IReadOnlyList<PhasePreview> _sequence = [];
    private IReadOnlyList<PlayerPreview> _alpha = [], _bravo = [];
    private IReadOnlyList<AttendancePreview> _attendanceRows = [];
    private bool _attendanceOpen;
    private int _visiblePhaseCount = 1;
    private string _operationError = "";
    private readonly DispatcherTimer _operationErrorTimer = new() { Interval = TimeSpan.FromSeconds(12) };
    public string OperationError { get => _operationError; private set => SetProperty(ref _operationError, value); }
    public RelayCommand DismissOperationErrorCommand { get; }
    public AgentTournamentDetail? Detail { get; private set; }
    public bool IsStale { get; private set; }
    public bool ShowOperatorControls => Detail?.Tournament.CanManage == true;
    public bool ShowJoinControls => Detail is not null;
    public bool ShowReadOnly => !ShowOperatorControls && !ShowJoinControls;
    public bool ShowRecoverServer => ShowOperatorControls && _operations.TournamentId == Detail?.Tournament.Id &&
        _operations.CanRecoverServer;
    public bool CanManageAttendance => _operations.CanChangeAttendance(Detail);
    public bool AttendanceOpen { get => _attendanceOpen; set => SetProperty(ref _attendanceOpen, value); }
    public IReadOnlyList<AttendancePreview> AttendanceRows { get => _attendanceRows; private set => SetProperty(ref _attendanceRows, value); }
    public RelayCommand ManageAttendanceCommand { get; }
    public bool ShowJoinInstruction => JoinReady && !string.IsNullOrEmpty(JoinInstruction);
    public string JoinInstruction
    {
        get
        {
            if(Detail is null||IsStale||!Detail.Tournament.CanJoin)return "";
            try
            {
                var endpoint=GameClientLauncher.ParseEndpoint(Detail.ServerEndpoint??"");
                return GameClientLauncher.ConnectCommand(endpoint.Address,endpoint.Port);
            }
            catch(InvalidOperationException) { return ""; }
        }
    }
    private string _copyFeedback="";
    public string CopyFeedback { get=>_copyFeedback; private set=>SetProperty(ref _copyFeedback,value); }
    public RelayCommand CopyJoinCommand { get; }
    public string AssignedTeam => Detail?.Tournament.AssignedTeam ?? "Unassigned";
    public string AccessStatus => IsStale ? "Stale" : ShowReadOnly ? "Read only" : "";
    private string LivePhase=>_operations.TournamentId==Detail?.Tournament.Id ? _operations.Evidence?.Phase ?? "Starting" : Detail?.Run?.Phase ?? Detail?.Tournament.Status ?? "";
    public string StartActionLabel => Controls.StartAction == "start" ? "Start Match" : "Start Warmup";
    public bool ShowWarmupConfigurationWarning => ShowOperatorControls && Detail is not null && !AgentWarmupFlow.IsStandalone(Detail) && !AgentWarmupFlow.IsConfigured(Detail);

    public bool CanOperate => ShowOperatorControls && !_operations.Busy && (!IsStale || _operations.TournamentId==Detail?.Tournament.Id) && (!_operations.HasActive || (_operations.OwnsCheckpoint && _operations.TournamentId==Detail?.Tournament.Id)) && (Detail?.Run?.Active!=true || (_operations.OwnsCheckpoint && _operations.TournamentId==Detail?.Tournament.Id));
    private CorleonMatch.Realtime.Contracts.Commands.AgentOperationControls Controls => _operations.Controls(Detail, IsStale);
    public bool ShowDeathmatchFinish => Detail?.Tournament.Kind == "Deathmatch" && ShowOperatorControls;
    public bool ShowTournamentReset => ShowOperatorControls;
    public bool CanJoin => Controls.CanJoin;
    private bool JoinReady => Detail is not null && ((!IsStale && Detail.Tournament.CanJoin && !string.IsNullOrWhiteSpace(Detail.ServerEndpoint) && LivePhase is "Prepared" or "Warmup" or "Live" or "Paused") || (_operations.TournamentId==Detail.Tournament.Id && LivePhase is "Prepared" or "Warmup" or "Live" or "Paused"));
    public RelayCommand LaunchJoinCommand { get; }

    private readonly TournamentOperationalCoordinator _operations;
    public TransferStatusViewModel Transfers { get; }
    public TournamentViewModel(Action goBack,TournamentOperationalCoordinator operations, DemoUploadQueue uploads, Func<string?> storage)
    {
        _operations=operations;
        Transfers = new(uploads, storage);
        operations.Changed+=NotifyOperationalState;
        operations.OperationFailed += ShowOperationFailure;
        _operationErrorTimer.Tick += (_, _) => DismissOperationError();
        DismissOperationErrorCommand = new RelayCommand(DismissOperationError);
        AgentLocalization.Instance.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(AgentLocalization.Language)) UpdateRoster();NotifyOperationalState(); };
        BackCommand = new RelayCommand(goBack);
        ManageAttendanceCommand = new RelayCommand(() => AttendanceOpen = !AttendanceOpen, () => CanManageAttendance);
        CopyJoinCommand = new RelayCommand(async()=>
        {
            var detail = Detail!;
            try
            {
                var command=await operations.GetAuthorizedJoinCommandAsync(detail);
                if(Detail?.Tournament.Id!=detail.Tournament.Id)return;
                System.Windows.Clipboard.SetText(command);
                CopyFeedback="Copied";
            }
            catch(Exception error) when(error is InvalidOperationException or System.IO.IOException or System.Net.Http.HttpRequestException or OperationCanceledException or System.Runtime.InteropServices.ExternalException)
            {
                ShowOperationFailure(detail.Tournament.Id, new(false, "AgentOperationFailed", "Copy failed; refresh and try again"));
                return;
            }
            await Task.Delay(2500);
            CopyFeedback="";
        },()=>ShowJoinInstruction);
        StartActionCommand = new RelayCommand(async()=>
        {
            if(Controls.StartAction is {} action)await operations.ExecuteAsync(Detail!,action);
        },()=>Controls.CanStart);
        PauseCommand = new RelayCommand(async()=>await operations.ExecuteAsync(Detail!,"pause"),()=>Controls.CanPause);
        ResumeCommand = new RelayCommand(async()=>await operations.ExecuteAsync(Detail!,"resume"),()=>Controls.CanResume);
        FinishDeathmatchCommand = new RelayCommand(async () => await operations.ExecuteAsync(Detail!, "finish"), () => Controls.CanFinish);
        ResetMapCommand = new RelayCommand(async () =>
        {
            var localization = AgentLocalization.Instance;
            var confirmation = Detail is not null && AgentWarmupFlow.IsStandalone(Detail)
                ? "Discard this match attempt and restart the map?"
                : "Discard this map attempt and return to warmup?";
            if (System.Windows.MessageBox.Show(localization.Translate(confirmation),
                localization.Translate("Reset map"), System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) ==
                System.Windows.MessageBoxResult.Yes)
                await operations.ExecuteAsync(Detail!, "reset");
        }, () => Controls.CanReset);
        RecoverServerCommand = new RelayCommand(async () => await operations.ExecuteAsync(Detail!, "recover"),
            () => Controls.CanRecover);
        LaunchJoinCommand = new RelayCommand(async()=>await operations.LaunchJoinAsync(Detail!),()=>CanJoin);
    }

    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string Map { get => _map; private set => SetProperty(ref _map, value); }
    public string Phase { get => _phase; private set => SetProperty(ref _phase, value); }
    public string LastSync { get => _lastSync; private set => SetProperty(ref _lastSync, value); }
    public string SyncState { get => _syncState; private set => SetProperty(ref _syncState, value); }
    public string Notice { get => _notice; private set => SetProperty(ref _notice, value); }
    public IReadOnlyList<PhasePreview> Phases { get => _phases; private set => SetProperty(ref _phases, value); }
    public IReadOnlyList<PlayerPreview> Alpha { get => _alpha; private set => SetProperty(ref _alpha, value); }
    public IReadOnlyList<PlayerPreview> Bravo { get => _bravo; private set => SetProperty(ref _bravo, value); }
    public RelayCommand BackCommand { get; }
    public RelayCommand StartActionCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand FinishDeathmatchCommand { get; }
    public RelayCommand ResetMapCommand { get; }
    public RelayCommand RecoverServerCommand { get; }

    private void ShowOperationFailure(Guid tournamentId, AgentOperationReceipt failure)
    {
        if (Detail?.Tournament.Id != tournamentId) return;
        var message = failure.Message ?? (failure.Code switch
        {
            "AgentBusy" => "The Agent is busy. Wait until the current operation finishes.",
            "AgentNotReady" => "This operation is unavailable in the Agent's current state.",
            "TournamentChanged" => "The tournament changed. Refresh before operating.",
            "NotOwned" => "This Agent does not own the current run.",
            "AnotherTournamentActive" => "Another tournament is active. Complete or stop it first.",
            "RosterNotReady" => "Assign a ready player to each team. All active participants must be ready and assigned.",
            "OperationForbidden" => "You do not have permission to run this operation.",
            "TournamentUnavailable" => "This tournament or its run is unavailable.",
            "OperationConnectionFailed" => "The operation could not reach the server. Check the connection.",
            "OperationUnconfirmed" => "The operation was not confirmed. Check the run before trying again.",
            "OperationStorageFailed" => "The Agent could not read or write a required file. Check host storage.",
            _ => "The Agent could not complete the operation."
        });
        _operationErrorTimer.Stop();
        OperationError = AgentLocalization.Instance.Translate(message);
        _operationErrorTimer.Start();
    }

    private void DismissOperationError()
    {
        _operationErrorTimer.Stop();
        OperationError = "";
    }

    public void Load(AgentTournamentDetail detail, DateTimeOffset fetchedAt, bool stale)
    {
        if (Detail?.Tournament.Id != detail.Tournament.Id) DismissOperationError();
        Detail = detail;
        Status = detail.Tournament.Name;
        // Tournament status is not a live game phase. Do not infer a map or half.
        Map = detail.Tournament.Status == "Upcoming" ? detail.Maps.OrderBy(m => m.Order).FirstOrDefault()?.Name ?? "No map selected" : "No map selected";
        Phase = detail.Tournament.Status;
        UpdateRoster();
        LastSync = AgentLocalization.Instance.FormatTime(fetchedAt);
        SetStale(stale);
        NotifyOperationalState();
    }

    public void SetStale(bool stale)
    {
        IsStale = stale;
        SyncState = stale ? "Stale" : "In sync";
        Notice = stale ? "Cached tournament configuration" : "";
        NotifyCapabilities();
    }

    public void Clear()
    {
        DismissOperationError();
        Detail = null;
        IsStale = true;
        Status = "No tournament selected";
        Map = "No map selected";
        Phase = "No tournament selected";
        LastSync = "Not synced";
        SyncState = "Not synced";
        Notice = "";
        Alpha = Bravo = [];
        AttendanceRows = [];
        AttendanceOpen = false;
        _ = RefreshTransfersAsync();
        _sequence = [];
        UpdateVisiblePhases();
        NotifyCapabilities();
    }

    private static string Score(int alpha,int bravo) { var l=AgentLocalization.Instance;return $"{l.Translate("Alpha")} {l.FormatCount(alpha)} : {l.FormatCount(bravo)} {l.Translate("Bravo")}"; }
    private void NotifyOperationalState()
    {
        _ = RefreshTransfersAsync();
        var state=_operations.TournamentId==Detail?.Tournament.Id?_operations.Evidence:null;
        if(state!=null) { Phase=AgentLocalization.Instance.Translate(state.Phase);Map=state.Map;Notice=Score(state.Alpha,state.Bravo); }
        else if(Detail?.Run is {} run) { Phase=AgentLocalization.Instance.Translate(run.Phase);Map=Detail.Maps.OrderBy(m=>m.Order).ElementAtOrDefault(run.MapIndex)?.Name ?? "No map selected";Notice=Score(run.Alpha,run.Bravo); }
        UpdateRoster();
        RefreshOperationalSequence(state);
        NotifyCapabilities();
    }

    public Task RefreshTransfersAsync() => Transfers.RefreshAsync(
        Detail is null ? null : _operations.TournamentId == Detail.Tournament.Id ? _operations.RunId : Detail.Run?.Id);

    private void RefreshOperationalSequence(ServerEvidence? state)
    {
        if(Detail==null)return;
        var owned = _operations.TournamentId == Detail.Tournament.Id;
        var runId=owned?_operations.RunId:Detail.Run?.Id;
        var resultsJson=_operations.PublishedState is {} published && published.TournamentId==Detail.Tournament.Id && published.Id==runId
            ? published.ResultsJson : Detail.Run?.Id==runId ? Detail.Run?.ResultsJson : null;
        var history=owned?(_operations.ObservedWarmupMaps,_operations.ObservedHalftimeMaps):_operations.ReadCompletedPhaseProgress(Detail);
        _sequence=AgentTournamentPresentation.Phases(Detail,state,resultsJson,history.Item1,history.Item2).Select(p =>
        {
            var completed=p.State==AgentPhaseState.Completed;
            var current=p.State==AgentPhaseState.Current;
            var detail=p.Score is {} score?Score(score.Alpha,score.Bravo):p.State switch
            {
                AgentPhaseState.Completed=>"Completed",AgentPhaseState.Current=>"Pending",
                AgentPhaseState.Unknown=>"Not recorded",_=>""
            };
            return new PhasePreview(p.Name,detail,completed?"#76E4B3":current?"#F58220":"#A1AAB6",
                current?"#30271F":"Transparent",completed,current);
        }).ToArray();
        UpdateVisiblePhases();
    }

    private void UpdateRoster()
    {
        var live=_operations.TournamentId==Detail?.Tournament.Id?_operations.LivePlayers:[];
        var attendance = _operations.TournamentId == Detail?.Tournament.Id ? _operations.Attendance : [];
        PlayerPreview Preview(AgentRosterMember player) => new(player.DisplayName +
            (player.IsBot?$" [{AgentLocalization.Instance.Translate("BOT")}]":""),live.FirstOrDefault(p=>p.PlayerId==player.UserId)?.Alive,
            attendance.Any(a => a.PlayerId == player.UserId && a.Absent));
        Alpha = Detail?.Roster.Where(p => p.Team == "Alpha").Select(Preview).ToArray() ?? [];
        Bravo = Detail?.Roster.Where(p => p.Team == "Bravo").Select(Preview).ToArray() ?? [];
        var selected = Detail;
        AttendanceRows = selected?.Roster.Select(player =>
        {
            var absence = attendance.SingleOrDefault(a => a.PlayerId == player.UserId);
            var requested = absence?.RequestedAbsent == true;
            var effective = absence?.Absent == true;
            var state = requested != effective ? "Next round" : effective ? "Temporarily absent" :
                live.Any(p => p.PlayerId == player.UserId) ? "Playing" : "Unavailable";
            return new AttendancePreview(Preview(player).Name, player.Team, state,
                requested ? "Restore player" : "Mark absent", new RelayCommand(
                    async () => await _operations.SetAttendanceAsync(selected, player.UserId, !requested), () => CanManageAttendance));
        }).ToArray() ?? [];
    }

    private void NotifyCapabilities()
    {
        foreach (var property in new[] { nameof(ShowOperatorControls), nameof(ShowJoinControls), nameof(ShowReadOnly),
            nameof(AssignedTeam), nameof(AccessStatus), nameof(StartActionLabel), nameof(ShowWarmupConfigurationWarning), nameof(ShowJoinInstruction), nameof(JoinInstruction), nameof(CanOperate), nameof(CanJoin), nameof(ShowRecoverServer), nameof(CanManageAttendance), nameof(ShowDeathmatchFinish), nameof(ShowTournamentReset) })
            OnPropertyChanged(property);
        StartActionCommand.NotifyCanExecuteChanged();
        ManageAttendanceCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
        FinishDeathmatchCommand.NotifyCanExecuteChanged();
        ResetMapCommand.NotifyCanExecuteChanged();
        RecoverServerCommand.NotifyCanExecuteChanged();
        LaunchJoinCommand.NotifyCanExecuteChanged();
        CopyJoinCommand.NotifyCanExecuteChanged();
    }

    public void SetVisiblePhaseCount(int count)
    {
        _visiblePhaseCount = Math.Max(0, count);
        UpdateVisiblePhases();
    }

    private void UpdateVisiblePhases()
    {
        var current=_sequence.ToList().FindIndex(p=>p.IsCurrent);
        if(current<0)current=_sequence.ToList().FindLastIndex(p=>p.IsCompleted);
        Phases=AgentTournamentPresentation.PhaseWindow(_sequence,_visiblePhaseCount,current);
    }
}
