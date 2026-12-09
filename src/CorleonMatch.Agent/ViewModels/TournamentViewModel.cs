using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed record PhasePreview(string Name, string Detail, string Color, string Background);

public sealed record RosterPlayerPreview(string DisplayName, bool IsCurrentUser);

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
    private IReadOnlyList<RosterPlayerPreview> _alpha = [], _bravo = [];
    private int _visiblePhaseCount = 1;
    public AgentTournamentDetail? Detail { get; private set; }
    public bool IsStale { get; private set; }
    public bool HasOperatorPermission => Detail?.Tournament.CanManage == true;
    public bool HasAssignedTeam => Detail?.Tournament.AssignedTeam is "Alpha" or "Bravo";
    public bool IsReadOnly => !HasOperatorPermission && !HasAssignedTeam;
    public string AssignedTeam => Detail?.Tournament.AssignedTeam ?? "—";
    public string AccessStatus => IsStale ? "Stale" : IsReadOnly ? "Read only" : "";
    public bool CanOperate => !IsStale && HasOperatorPermission;
    public bool CanJoin => !IsStale && Detail?.Tournament.CanJoin == true &&
        HasAssignedTeam && !string.IsNullOrWhiteSpace(Detail.ServerEndpoint);
    public RelayCommand LaunchJoinCommand { get; }

    public TournamentViewModel(Action goBack, Action toggleServer, Func<bool> canToggleServer, Action launchJoin, Func<bool> canLaunchJoin)
    {
        BackCommand = new RelayCommand(goBack); PrepareServerCommand = new RelayCommand(toggleServer, canToggleServer);
        // No local fake transitions. The operational coordinator will supply these actions.
        StartWarmupCommand = new RelayCommand(() => { }, () => false);
        StartMatchCommand = new RelayCommand(() => { }, () => false);
        PauseCommand = new RelayCommand(() => { }, () => false);
        ResumeCommand = new RelayCommand(() => { }, () => false);
        SyncCommand = new RelayCommand(() => { }, () => false);
        LaunchJoinCommand = new RelayCommand(launchJoin, canLaunchJoin);
    }

    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string Map { get => _map; private set => SetProperty(ref _map, value); }
    public string Phase { get => _phase; private set => SetProperty(ref _phase, value); }
    public string LastSync { get => _lastSync; private set => SetProperty(ref _lastSync, value); }
    public string SyncState { get => _syncState; private set => SetProperty(ref _syncState, value); }
    public string Notice { get => _notice; private set => SetProperty(ref _notice, value); }
    public IReadOnlyList<PhasePreview> Phases { get => _phases; private set => SetProperty(ref _phases, value); }
    public IReadOnlyList<RosterPlayerPreview> Alpha { get => _alpha; private set => SetProperty(ref _alpha, value); }
    public IReadOnlyList<RosterPlayerPreview> Bravo { get => _bravo; private set => SetProperty(ref _bravo, value); }
    public RelayCommand BackCommand { get; }
    public RelayCommand PrepareServerCommand { get; }
    private string _serverState = "Offline";
    private string _serverAction = "Prepare server";
    public string ServerState { get => _serverState; private set => SetProperty(ref _serverState, value); }
    public string ServerAction { get => _serverAction; private set => SetProperty(ref _serverAction, value); }
    private string? _localServerState;
    private bool _localRegistrationFresh;
    public string ServerStateColor => ServerState switch
    {
        "Online" => "#76E4B3",
        "Failed" => "#FF9696",
        _ => "#F7CB70"
    };

    public void UpdateServer(string? localState, bool owned, bool registrationFresh)
    {
        _localServerState = localState;
        _localRegistrationFresh = registrationFresh;
        ServerAction = owned ? "Stop server" : "Prepare server";
        UpdateServerIndicator();
        PrepareServerCommand.NotifyCanExecuteChanged();
        LaunchJoinCommand.NotifyCanExecuteChanged();
    }

    private void UpdateServerIndicator()
    {
        ServerState = Detail is null ? "Offline"
            : _localServerState is "Starting" or "Stopping" ? _localServerState
            : IsStale ? "Unavailable"
            : _localServerState == "Ready" ? (_localRegistrationFresh ? "Online" : "Unavailable")
            : Detail.ServerRegistered ? "Online"
            : _localServerState == "Failed" ? "Failed" : "Offline";
        OnPropertyChanged(nameof(ServerStateColor));
    }
    public RelayCommand StartWarmupCommand { get; }
    public RelayCommand StartMatchCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand SyncCommand { get; }

    public void Load(AgentTournamentDetail detail, DateTimeOffset fetchedAt, bool stale, string currentUserId)
    {
        Detail = detail;
        Status = detail.Tournament.Name;
        // Tournament status is not a live game phase. Do not infer a map or half.
        Map = detail.Tournament.Status == "Upcoming" ? detail.Maps.OrderBy(m => m.Order).FirstOrDefault()?.Name ?? "—" : "—";
        Phase = detail.Tournament.Status;
        Alpha = detail.Roster.Where(p => p.Team == "Alpha").Select(p => new RosterPlayerPreview(p.DisplayName, p.UserId == currentUserId)).ToArray();
        Bravo = detail.Roster.Where(p => p.Team == "Bravo").Select(p => new RosterPlayerPreview(p.DisplayName, p.UserId == currentUserId)).ToArray();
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
    }

    public void SetStale(bool stale)
    {
        IsStale = stale;
        UpdateServerIndicator();
        SyncState = stale ? "Stale" : "In sync";
        Notice = stale ? "Cached tournament configuration" : "";
        NotifyCapabilities();
    }

    public void Clear()
    {
        Detail = null;
        _localServerState = null;
        _localRegistrationFresh = false;
        IsStale = true;
        UpdateServerIndicator();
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

    private void NotifyCapabilities()
    {
        foreach (var property in new[] { nameof(HasOperatorPermission), nameof(HasAssignedTeam), nameof(IsReadOnly),
            nameof(AssignedTeam), nameof(AccessStatus), nameof(CanOperate), nameof(CanJoin) })
            OnPropertyChanged(property);
        PrepareServerCommand.NotifyCanExecuteChanged(); StartWarmupCommand.NotifyCanExecuteChanged();
        StartMatchCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
        LaunchJoinCommand.NotifyCanExecuteChanged();
    }

    public void SetVisiblePhaseCount(int count)
    {
        _visiblePhaseCount = Math.Max(0, count);
        UpdateVisiblePhases();
    }

    private void UpdateVisiblePhases() => Phases = _sequence.Take(_visiblePhaseCount).ToArray();
}
