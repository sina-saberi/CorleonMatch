using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed record TournamentPreview(string Name, string State, string StateColor, string StateBackground);
public sealed record ActivityPreview(string Time, string Icon, string Message);
public sealed record MetricPreview(string Icon, string Title, string Value, string Detail, string Color);

public sealed class StatusViewModel : ViewModelBase
{
    private GameIdentity? _gameIdentity;
    public GameIdentity? GameIdentity { get => _gameIdentity; set => SetProperty(ref _gameIdentity, value); }
    private string _connectionStatus = "Preview mode - not authenticated";
    private TournamentPreview? _selectedTournament;
    private const int TournamentLimit = 4;
    private const int ActivityLimit = 5;
    private IReadOnlyList<TournamentPreview> _tournaments = [];
    private IReadOnlyList<ActivityPreview> _activities = [];

    public StatusViewModel(Action<TournamentPreview> openTournament, Action signOut, Action openLogs, Action openSettings)
    {
        OpenTournamentCommand = new RelayCommand(() =>
        {
            if (SelectedTournament is { } selected) openTournament(selected);
        }, () => SelectedTournament is not null);
        SignOutCommand = new RelayCommand(signOut);
        OpenLogsCommand = new RelayCommand(openLogs);
        OpenSettingsCommand = new RelayCommand(openSettings);
        SetTournaments(PreviewTournaments);
        SelectedTournament = Tournaments.FirstOrDefault(t => t.State == "Running") ?? Tournaments.FirstOrDefault();
        SetActivities(PreviewActivities);
    }

    private static readonly TournamentPreview[] PreviewTournaments =
    [
        new("Wednesday Night #12", "Ready", "#76E4B3", "#173B31"),
        new("Dust II Finals", "Warmup", "#F7CB70", "#49371B"),
        new("Inferno Showmatch", "Running", "#76E4B3", "#173B31"),
        new("Mirage Retry", "Sync pending", "#C2CAD4", "#303844")
    ];

    public IReadOnlyList<MetricPreview> Metrics { get; } =
    [
        new("M 3,3 H 21 V 10 H 3 Z M 3,14 H 21 V 21 H 3 Z M 6,6.5 H 7 M 6,17.5 H 7 M 12,6.5 H 18 M 12,17.5 H 18", "Server", "Online", "35 ms", "#76E4B3"),
        new("M 3,5 H 15 Q 17,5 17,7 V 17 Q 17,19 15,19 H 3 Q 1,19 1,17 V 7 Q 1,5 3,5 Z M 17,9 L 22,6 V 18 L 17,15", "SourceTV", "Recording", "Official map", "#76E4B3"),
        new("M 20,7 A 9,9 0 0 0 4,8 M 20,2 V 7 H 15 M 4,17 A 9,9 0 0 0 20,16 M 4,22 V 17 H 9", "Sync", "In sync", "Up to date", "#76E4B3"),
        new("M 3,5 C 3,1 21,1 21,5 C 21,9 3,9 3,5 Z M 3,5 V 19 C 3,23 21,23 21,19 V 5 M 3,12 C 3,16 21,16 21,12", "Storage", "412 GB free", "72% free", "#F1F3F5")
    ];

    private static readonly ActivityPreview[] PreviewActivities =
    [
        new("20:11:03", "M 16,7 A 4,4 0 1 1 8,7 A 4,4 0 1 1 16,7 M 4,21 V 19 Q 4,13 12,13 Q 20,13 20,19 V 21", "Player Alpha_jk joined the server"),
        new("20:12:10", "M 7,3 L 21,12 L 7,21 Z", "Warmup started (Inferno)"),
        new("20:18:47", "M 7,3 L 21,12 L 7,21 Z", "Official match started"),
        new("20:44:02", "M 3,7 H 21 L 16,2 M 21,17 H 3 L 8,22", "Halftime - side switch"),
        new("20:59:31", "M 12,16 V 3 M 7,8 L 12,3 L 17,8 M 3,15 V 21 H 21 V 15", "Demo upload in progress (68%)")
    ];

    public IReadOnlyList<TournamentPreview> Tournaments => _tournaments;
    public IReadOnlyList<ActivityPreview> Activities => _activities;

    // Input order within each priority group is supplied by the caller.
    // Backend integration will supply upcoming tournaments in schedule order.
    public void SetTournaments(IEnumerable<TournamentPreview> tournaments)
    {
        var visible = tournaments
            .Where(t => t.State is "Running" or "Warmup" or "Paused" or "Ready" or "Upcoming" or "Scheduled")
            .OrderBy(t => t.State is "Running" or "Warmup" or "Paused" ? 0 : 1)
            .Take(TournamentLimit)
            .ToArray();
        SetProperty(ref _tournaments, visible, nameof(Tournaments));
        if (_selectedTournament is null || !visible.Contains(_selectedTournament))
            SelectedTournament = visible.FirstOrDefault();
    }

    // Input is chronological (oldest first); preserve the last five events.
    public void SetActivities(IEnumerable<ActivityPreview> activities) =>
        SetProperty(ref _activities, activities.TakeLast(ActivityLimit).ToArray(), nameof(Activities));

    public RelayCommand OpenTournamentCommand { get; }
    public RelayCommand SignOutCommand { get; }
    public RelayCommand OpenLogsCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }

    public TournamentPreview? SelectedTournament
    {
        get => _selectedTournament;
        set
        {
            if (SetProperty(ref _selectedTournament, value))
                OpenTournamentCommand.NotifyCanExecuteChanged();
        }
    }

    public string ConnectionStatus
    {
        get => _connectionStatus;
        set => SetProperty(ref _connectionStatus, value);
    }
}
