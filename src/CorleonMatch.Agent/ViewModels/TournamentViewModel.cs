using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed record PhasePreview(string Name, string Detail, string Color, string Background);

public sealed class TournamentViewModel : ViewModelBase
{
    private GameIdentity? _gameIdentity;
    public GameIdentity? GameIdentity { get => _gameIdentity; set => SetProperty(ref _gameIdentity, value); }
    private string _status = "No tournament selected";
    private string _map = "—";
    private string _phase = "—";
    private string _lastSync = "Not synced";
    private string _syncState = "—";
    private string _notice = "";
    private IReadOnlyList<PhasePreview> _phases = [];
    private IReadOnlyList<PhasePreview> _sequence = [];
    private IReadOnlyList<string> _alpha = [], _bravo = [];
    private int _visiblePhaseCount = 1;
    public AgentTournamentDetail? Detail { get; private set; }
    public bool IsStale { get; private set; }
    public bool ShowOperatorControls => Detail?.Tournament.CanManage == true;
    public bool ShowJoinControls => Detail?.Tournament.AssignedTeam is "Alpha" or "Bravo";
    public bool ShowReadOnly => !ShowOperatorControls && !ShowJoinControls;
    public bool ShowRecoverServer => ShowOperatorControls && _operations.TournamentId == Detail?.Tournament.Id &&
        _operations.CanRecoverServer;
    public string AssignedTeam => Detail?.Tournament.AssignedTeam ?? "—";
    public string AccessStatus => IsStale ? "Stale" : ShowReadOnly ? "Read only" : "";
    private string LivePhase=>_operations.TournamentId==Detail?.Tournament.Id ? _operations.Evidence?.Phase ?? "Starting" : Detail?.Run?.Phase ?? Detail?.Tournament.Status ?? "";
    private bool WarmupAllowed { get { if(Detail==null||!Detail.Warmup.Enabled)return false;var index=_operations.TournamentId==Detail.Tournament.Id?_operations.Evidence?.MapIndex??0:Detail.Run?.MapIndex??0;return(index==0||Detail.Warmup.BeforeEveryMap)&&Detail.Maps.OrderBy(m=>m.Order).ElementAtOrDefault(index)?.WarmupEnabled==true; } }
    public bool CanOperate => ShowOperatorControls && !_operations.Busy && (!IsStale || _operations.TournamentId==Detail?.Tournament.Id) && (!_operations.HasActive || (_operations.OwnsCheckpoint && _operations.TournamentId==Detail?.Tournament.Id)) && (Detail?.Run?.Active!=true || (_operations.OwnsCheckpoint && _operations.TournamentId==Detail?.Tournament.Id));
    public bool CanJoin => ShowJoinControls && ((!IsStale && Detail?.Tournament.CanJoin==true && !string.IsNullOrWhiteSpace(Detail.ServerEndpoint)) || (_operations.TournamentId==Detail?.Tournament.Id && LivePhase is "Prepared" or "Warmup" or "Live" or "Paused"));
    public RelayCommand LaunchJoinCommand { get; }

    private readonly TournamentOperationalCoordinator _operations;
    public TournamentViewModel(Action goBack,TournamentOperationalCoordinator operations)
    {
        _operations=operations;
        operations.Changed+=NotifyOperationalState;
        AgentLocalization.Instance.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(AgentLocalization.Language)) UpdateRoster();NotifyOperationalState(); };
        BackCommand = new RelayCommand(goBack);
        StartWarmupCommand = new RelayCommand(async()=>await operations.ExecuteAsync(Detail!,"warmup"),()=>CanOperate && WarmupAllowed && LivePhase is "Upcoming" or "Prepared");
        StartMatchCommand = new RelayCommand(async()=>await operations.ExecuteAsync(Detail!,"start"),()=>CanOperate && LivePhase is "Upcoming" or "Prepared" or "Warmup");
        PauseCommand = new RelayCommand(async()=>await operations.ExecuteAsync(Detail!,"pause"),()=>CanOperate && LivePhase=="Live");
        ResumeCommand = new RelayCommand(async()=>await operations.ExecuteAsync(Detail!,"resume"),()=>CanOperate && LivePhase=="Paused");
        RecoverServerCommand = new RelayCommand(async () => await operations.ExecuteAsync(Detail!, "recover"),
            () => ShowRecoverServer && CanOperate);
        LaunchJoinCommand = new RelayCommand(async()=>await operations.LaunchJoinAsync(Detail!),()=>CanJoin);
    }

    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string Map { get => _map; private set => SetProperty(ref _map, value); }
    public string Phase { get => _phase; private set => SetProperty(ref _phase, value); }
    public string LastSync { get => _lastSync; private set => SetProperty(ref _lastSync, value); }
    public string SyncState { get => _syncState; private set => SetProperty(ref _syncState, value); }
    public string Notice { get => _notice; private set => SetProperty(ref _notice, value); }
    public IReadOnlyList<PhasePreview> Phases { get => _phases; private set => SetProperty(ref _phases, value); }
    public IReadOnlyList<string> Alpha { get => _alpha; private set => SetProperty(ref _alpha, value); }
    public IReadOnlyList<string> Bravo { get => _bravo; private set => SetProperty(ref _bravo, value); }
    public RelayCommand BackCommand { get; }
    public RelayCommand StartWarmupCommand { get; }
    public RelayCommand StartMatchCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand RecoverServerCommand { get; }

    public void Load(AgentTournamentDetail detail, DateTimeOffset fetchedAt, bool stale)
    {
        Detail = detail;
        Status = detail.Tournament.Name;
        // Tournament status is not a live game phase. Do not infer a map or half.
        Map = detail.Tournament.Status == "Upcoming" ? detail.Maps.OrderBy(m => m.Order).FirstOrDefault()?.Name ?? "—" : "—";
        Phase = detail.Tournament.Status;
        UpdateRoster();
        var sequence = new List<PhasePreview>();
        foreach (var map in detail.Maps.OrderBy(m => m.Order))
        {
            if (detail.Warmup.Enabled && map.WarmupEnabled && (detail.Warmup.BeforeEveryMap || map.Order == detail.Maps.Min(m => m.Order)))
                sequence.Add(new("Warmup", "Pending", "#A1AAB6", "Transparent"));
            sequence.Add(new(map.Name, "Pending", "#A1AAB6", "Transparent"));
            sequence.Add(new("Halftime switch", "Pending", "#A1AAB6", "Transparent"));
        }
        sequence.Add(new("Match end", "Pending", "#A1AAB6", "Transparent"));
        _sequence = sequence;
        UpdateVisiblePhases();
        LastSync = fetchedAt.ToLocalTime().ToString("HH:mm:ss");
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
        Detail = null;
        IsStale = true;
        Status = "No tournament selected";
        Map = Phase = "—";
        LastSync = "Not synced";
        SyncState = "—";
        Notice = "";
        Alpha = Bravo = [];
        _sequence = [];
        UpdateVisiblePhases();
        NotifyCapabilities();
    }

    private static string Score(int alpha,int bravo) { var l=AgentLocalization.Instance;return $"{l.Translate("Alpha")} {l.FormatCount(alpha)} : {l.FormatCount(bravo)} {l.Translate("Bravo")}"; }
    private void NotifyOperationalState()
    {
        var state=_operations.TournamentId==Detail?.Tournament.Id?_operations.Evidence:null;
        if(state!=null) { Phase=AgentLocalization.Instance.Translate(state.Phase);Map=state.Map;Notice=Score(state.Alpha,state.Bravo); }
        else if(Detail?.Run is {} run) { Phase=AgentLocalization.Instance.Translate(run.Phase);Map=Detail.Maps.OrderBy(m=>m.Order).ElementAtOrDefault(run.MapIndex)?.Name ?? "—";Notice=Score(run.Alpha,run.Bravo); }
        RefreshOperationalSequence(state);
        NotifyCapabilities();
    }

    private void RefreshOperationalSequence(ServerEvidence? state)
    {
        if(Detail==null)return;
        var index=state?.MapIndex??Detail.Run?.MapIndex;
        var phase=state?.Phase??Detail.Run?.Phase;
        var alpha=state?.Alpha??Detail.Run?.Alpha??0;var bravo=state?.Bravo??Detail.Run?.Bravo??0;
        var resultsJson=_operations.PublishedState?.TournamentId==Detail.Tournament.Id?_operations.PublishedState.ResultsJson:Detail.Run?.ResultsJson;
        ArchivedMapScore[] scores=[];
        if(resultsJson!=null) { try { scores=System.Text.Json.JsonSerializer.Deserialize<ArchivedMapScore[]>(resultsJson)??[]; } catch(System.Text.Json.JsonException) { } }
        var list=new List<PhasePreview>();
        var maps=Detail.Maps.OrderBy(m=>m.Order).ToArray();
        for(int i=0;i<maps.Length;i++) {
            var archived=scores.FirstOrDefault(s=>s.MapIndex==i && s.Alpha>=0 && s.Bravo>=0);
            if(Detail.Warmup.Enabled&&maps[i].WarmupEnabled&&(i==0||Detail.Warmup.BeforeEveryMap))list.Add(new("Warmup",i==index&&phase=="Warmup"?AgentLocalization.Instance.Translate("Warmup"):"—","#A1AAB6","Transparent"));
            list.Add(new(maps[i].Name,i==index&&phase is "Live" or "Paused" or "MapComplete" or "Completed"?Score(alpha,bravo):archived!=null?Score(archived.Alpha,archived.Bravo):"Pending","#A1AAB6","Transparent"));
            list.Add(new("Halftime switch","—","#A1AAB6","Transparent"));
        }
        list.Add(new("Match end",phase=="Completed"?AgentLocalization.Instance.Translate("Completed"):"Pending","#A1AAB6","Transparent"));
        _sequence=list;UpdateVisiblePhases();
    }

    private sealed record ArchivedMapScore(int MapIndex,int Alpha,int Bravo);
    private void UpdateRoster()
    {
        string Label(AgentRosterMember player) => player.DisplayName + (player.IsBot ? $" [{AgentLocalization.Instance.Translate("BOT")}]" : "");
        Alpha = Detail?.Roster.Where(p => p.Team == "Alpha").Select(Label).ToArray() ?? [];
        Bravo = Detail?.Roster.Where(p => p.Team == "Bravo").Select(Label).ToArray() ?? [];
    }

    private void NotifyCapabilities()
    {
        foreach (var property in new[] { nameof(ShowOperatorControls), nameof(ShowJoinControls), nameof(ShowReadOnly),
            nameof(AssignedTeam), nameof(AccessStatus), nameof(CanOperate), nameof(CanJoin), nameof(ShowRecoverServer) })
            OnPropertyChanged(property);
        StartWarmupCommand.NotifyCanExecuteChanged();
        StartMatchCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
        RecoverServerCommand.NotifyCanExecuteChanged();
        LaunchJoinCommand.NotifyCanExecuteChanged();
    }

    public void SetVisiblePhaseCount(int count)
    {
        _visiblePhaseCount = Math.Max(0, count);
        UpdateVisiblePhases();
    }

    private void UpdateVisiblePhases() => Phases = _sequence.Take(_visiblePhaseCount).ToArray();
}
