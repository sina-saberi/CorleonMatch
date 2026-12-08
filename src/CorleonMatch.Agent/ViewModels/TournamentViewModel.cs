using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed record PhasePreview(string Name, string Detail, string Color, string Background);

public sealed class TournamentViewModel : ViewModelBase
{
    private GameIdentity? _gameIdentity;
    public GameIdentity? GameIdentity { get => _gameIdentity; set => SetProperty(ref _gameIdentity, value); }
    private string _status = "No tournament selected";
    private string _map = "Inferno";
    private string _phase = "Ready";
    private string _recording = "Automatic - waiting for official match";
    private string _notice = "Preview only - no server commands are sent.";
    private bool _paused;
    private IReadOnlyList<PhasePreview> _phases = [];
    private int _activePhase = -1;
    private int _visiblePhaseCount = 1;

    // UI-only fixture; the real sequence will come from the tournament configuration.
    private static readonly (string Name, string Map, string State)[] PreviewSequence =
    [
        ("Warmup", "Dust II", "Warmup"),
        ("Dust II", "Dust II", "Running"),
        ("Halftime switch", "Dust II", "Running"),
        ("Warmup", "Inferno", "Warmup"),
        ("Inferno", "Inferno", "Running"),
        ("Halftime switch", "Inferno", "Running"),
        ("Warmup", "Mirage", "Warmup"),
        ("Mirage - Extended Tournament Edition", "Mirage", "Running"),
        ("Match end", "Mirage", "Completed")
    ];

    public TournamentViewModel(Action goBack)
    {
        BackCommand = new RelayCommand(goBack);
        StartWarmupCommand = new RelayCommand(AdvancePreviewPhase);
        StartMatchCommand = new RelayCommand(StartPreviewMatch, () => Phase is "Ready" or "Warmup");
        PauseCommand = new RelayCommand(() => SetPaused(true), () => Phase == "Running" && !_paused);
        ResumeCommand = new RelayCommand(() => SetPaused(false), () => Phase == "Running" && _paused);
        SyncCommand = new RelayCommand(() => Notice = "Preview: synchronization is not connected.", () => Phase == "Sync pending");
    }

    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string Map { get => _map; private set => SetProperty(ref _map, value); }
    public string Phase { get => _phase; private set => SetProperty(ref _phase, value); }
    public string Recording { get => _recording; private set => SetProperty(ref _recording, value); }
    public string Notice { get => _notice; private set => SetProperty(ref _notice, value); }
    public IReadOnlyList<PhasePreview> Phases { get => _phases; private set => SetProperty(ref _phases, value); }
    public IReadOnlyList<string> Alpha { get; } = ["Alpha_jk", "Alpha_m0re", "Alpha_zen", "Alpha_tyx", "Alpha_riv", "Alpha_ghost", "Alpha_ace", "Alpha_viper", "Alpha_neo", "Alpha_echo", "Alpha_raven", "Alpha_frost"];
    public IReadOnlyList<string> Bravo { get; } = ["Bravo_nex", "Bravo_kai", "Bravo_rush", "Bravo_milo", "Bravo_dent", "Bravo_fox", "Bravo_nova", "Bravo_blade", "Bravo_storm", "Bravo_onyx", "Bravo_scout", "Bravo_ash"];

    public RelayCommand BackCommand { get; }
    public RelayCommand StartWarmupCommand { get; }
    public RelayCommand StartMatchCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand SyncCommand { get; }

    public void Load(TournamentPreview selected)
    {
        Status = selected.Name;
        Notice = "Preview only - Start Warmup advances one phase.";
        // Start near the beginning so every preview can demonstrate the moving window.
        SetActivePhase(selected.State switch
        {
            "Warmup" => 0,
            "Running" => 1,
            "Sync pending" => PreviewSequence.Length - 1,
            _ => -1
        });
    }

    public void SetVisiblePhaseCount(int count)
    {
        count = Math.Max(0, count);
        if (_visiblePhaseCount == count) return;
        _visiblePhaseCount = count;
        UpdateVisiblePhases();
    }

    private void AdvancePreviewPhase()
    {
        SetActivePhase(_activePhase >= PreviewSequence.Length - 1 ? 0 : _activePhase + 1);
    }

    private void StartPreviewMatch()
    {
        if (_activePhase < 0) SetActivePhase(1);
        else if (Phase == "Warmup") AdvancePreviewPhase();
    }

    private void SetActivePhase(int index)
    {
        _activePhase = index;
        _paused = false;
        Map = PreviewSequence[Math.Max(0, index)].Map;
        Phase = index < 0 ? "Ready" : PreviewSequence[index].State;
        Recording = Phase switch
        {
            "Running" => "Automatic - recording (sample)",
            "Warmup" => "Automatic - warmup not recorded",
            "Completed" => "Automatic - recording finalized (sample)",
            _ => "Automatic - waiting for official match"
        };
        UpdateVisiblePhases();
        RefreshCommands();
    }

    private void UpdateVisiblePhases()
    {
        var count = Math.Min(_visiblePhaseCount, PreviewSequence.Length);
        // Keep the initial window fixed until the active phase passes its midpoint.
        // Near the end, retain a full window instead of leaving empty rows.
        var midpoint = count / 2;
        var start = Math.Clamp(_activePhase - midpoint, 0, PreviewSequence.Length - count);
        Phases = PreviewSequence.Select((phase, i) => new PhasePreview(phase.Name,
            i < _activePhase ? "Complete" : i == _activePhase ? "In progress" : "Pending",
            i < _activePhase ? "#76E4B3" : i == _activePhase ? "#F58220" : "#A1AAB6",
            i == _activePhase ? "#30271F" : "Transparent"))
            .Skip(start).Take(count).ToArray();

        if (_activePhase == PreviewSequence.Length - 1 && Phases.Count > 0)
        {
            var visible = Phases.ToArray();
            visible[^1] = visible[^1] with { Detail = "Complete", Color = "#76E4B3", Background = "Transparent" };
            Phases = visible;
        }
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        Notice = paused ? "Preview: match paused; recording stays on." : "Preview: match resumed.";
        RefreshCommands();
    }

    private void RefreshCommands()
    {
        StartWarmupCommand.NotifyCanExecuteChanged();
        StartMatchCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
        SyncCommand.NotifyCanExecuteChanged();
    }
}
