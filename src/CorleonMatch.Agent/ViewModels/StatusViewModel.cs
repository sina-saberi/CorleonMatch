using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.Localization;
using CorleonMatch.Agent.Tournaments;
using System.IO;

namespace CorleonMatch.Agent.ViewModels;

public sealed record TournamentPreview(Guid Id, Guid Version, string Name, string State, string StateColor, string StateBackground);
public sealed record ActivityPreview(string Time, string Icon, string Message);
public sealed record MetricPreview(string Icon, string Title, string Value, string Detail, string Color);

public sealed class StatusViewModel : ViewModelBase
{
    private GameIdentity? _gameIdentity;
    public GameIdentity? GameIdentity { get => _gameIdentity; set => SetProperty(ref _gameIdentity, value); }
    private string _connectionStatus = "Disconnected";
    private string _listStatus = "Not synced";
    private bool _loading;
    private TournamentPreview? _selectedTournament;
    private IReadOnlyList<TournamentPreview> _tournaments = [];
    private IReadOnlyList<ActivityPreview> _activities = [];
    private IReadOnlyList<MetricPreview> _metrics = [];

    public StatusViewModel(Action<TournamentPreview> openTournament, Action signOut, Action openLogs, Action openSettings)
    {
        OpenTournamentCommand = new RelayCommand(() =>
        {
            if (SelectedTournament is { } selected) openTournament(selected);
        }, () => SelectedTournament is not null && !IsLoading);
        SignOutCommand = new RelayCommand(signOut);
        OpenLogsCommand = new RelayCommand(openLogs);
        OpenSettingsCommand = new RelayCommand(openSettings);
        UpdateMetrics(null, false, null);
    }

    public IReadOnlyList<TournamentPreview> Tournaments => _tournaments;
    public IReadOnlyList<ActivityPreview> Activities => _activities;
    public IReadOnlyList<MetricPreview> Metrics => _metrics;
    public string ListStatus { get => _listStatus; set { if(SetProperty(ref _listStatus, value)) OnPropertyChanged(nameof(EmptyListMessage)); } }
    public string EmptyListMessage => string.IsNullOrEmpty(ListStatus) ? "No tournaments" : ListStatus;
    public bool IsLoading
    {
        get => _loading;
        set { if (SetProperty(ref _loading, value)) OpenTournamentCommand.NotifyCanExecuteChanged(); }
    }

    public void SetTournaments(IEnumerable<AgentTournamentSummary> tournaments, Guid? ownedTournamentId = null)
    {
        var selectedId = SelectedTournament?.Id;
        var visible = AgentTournamentPresentation.VisibleTournaments(tournaments, ownedTournamentId).Select(t => new TournamentPreview(t.Id, t.Version, t.Name, t.Status,
                t.Status == "Ongoing" ? "#76E4B3" : "#F7CB70",
                t.Status == "Ongoing" ? "#173B31" : "#49371B")).ToArray();
        SetProperty(ref _tournaments, visible, nameof(Tournaments));
        SelectedTournament = visible.FirstOrDefault(t => t.Id == selectedId) ?? visible.FirstOrDefault();
    }

    public void SetActivities(IEnumerable<AgentLogEntry> entries) =>
        SetProperty(ref _activities, entries.TakeLast(5).Select(e =>
            new ActivityPreview(e.Time, "M 3,12 H 7 L 10,5 L 14,19 L 17,12 H 21", e.Message)).ToArray(), nameof(Activities));

    private ServerEvidence? _operationEvidence;
    private bool _operationActive;
    public void UpdateOperational(ServerEvidence? evidence,bool active)
    {
        _operationEvidence=evidence;_operationActive=active;
        if(_metrics.Count<2)return;
        var metrics=_metrics.ToArray();
        var recording = active && evidence?.Recording == true;
        metrics[0]=metrics[0] with{Value=active ? evidence?.Phase ?? "Starting" : "Stopped",Detail=active ? evidence?.Map ?? "Waiting for server" : "No active server",Color=evidence?.Phase=="Interrupted"?"#FF9696":active?"#76E4B3":"#A1AAB6"};
        metrics[1]=metrics[1] with{Value=recording?"Recording":"Off",Detail=recording?"Official map capture":"No active recording",Color=recording?"#76E4B3":"#A1AAB6"};
        SetProperty(ref _metrics,metrics,nameof(Metrics));
    }

    public void UpdateMetrics(string? storagePath, bool synchronized, DateTimeOffset? lastSync)
    {
        string free = "Storage unavailable", percent = "Check storage settings";
        if (storagePath is not null)
        {
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(storagePath)!);
                free = AgentLocalization.Instance.FormatBytes(drive.AvailableFreeSpace);
                if (drive.TotalSize > 0) percent = AgentLocalization.Instance.FormatPercent((double)drive.AvailableFreeSpace / drive.TotalSize) + " " + AgentLocalization.Instance.Translate("free");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        }
        SetProperty(ref _metrics, new MetricPreview[]
        {
            new("M 3,3 H 21 V 10 H 3 Z M 3,14 H 21 V 21 H 3 Z M 6,6.5 H 7 M 6,17.5 H 7 M 12,6.5 H 18 M 12,17.5 H 18", "Server", "Stopped", "No active server", "#A1AAB6"),
            new("M 3,5 H 15 Q 17,5 17,7 V 17 Q 17,19 15,19 H 3 Q 1,19 1,17 V 7 Q 1,5 3,5 Z M 17,9 L 22,6 V 18 L 17,15", "SourceTV", "Off", "No active recording", "#A1AAB6"),
            new("M 20,7 A 9,9 0 0 0 4,8 M 20,2 V 7 H 15 M 4,17 A 9,9 0 0 0 20,16 M 4,22 V 17 H 9", "Sync", synchronized ? "In sync" : lastSync is null ? "Not synced" : "Stale", lastSync is {} syncedAt ? AgentLocalization.Instance.FormatTime(syncedAt) : "Waiting for first sync", synchronized ? "#76E4B3" : "#F7CB70"),
            new("M 3,5 C 3,1 21,1 21,5 C 21,9 3,9 3,5 Z M 3,5 V 19 C 3,23 21,23 21,19 V 5 M 3,12 C 3,16 21,16 21,12", "Storage", free, percent, "#F1F3F5")
        }, nameof(Metrics));
        UpdateOperational(_operationEvidence,_operationActive);
    }

    public RelayCommand OpenTournamentCommand { get; }
    public RelayCommand SignOutCommand { get; }
    public RelayCommand OpenLogsCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public TournamentPreview? SelectedTournament
    {
        get => _selectedTournament;
        set { if (SetProperty(ref _selectedTournament, value)) OpenTournamentCommand.NotifyCanExecuteChanged(); }
    }
    public string ConnectionStatus { get => _connectionStatus; set => SetProperty(ref _connectionStatus, value); }
}
