using CorleonMatch.Agent.Commands;

namespace CorleonMatch.Agent.ViewModels;

public sealed record PhasePreview(string Name, string Detail, string Color, string Background);

public sealed class TournamentViewModel : ViewModelBase
{
    private string _status = "No tournament selected";
    private string _map = "Inferno";
    private string _phase = "Ready";
    private string _recording = "Automatic - waiting for official match";
    private string _notice = "Preview only - no server commands are sent.";
    private bool _paused;
    private IReadOnlyList<PhasePreview> _phases = [];

    public TournamentViewModel(Action goBack)
    {
        BackCommand = new RelayCommand(goBack);
        StartWarmupCommand = new RelayCommand(() => ChangePhase("Warmup"), () => Phase == "Ready");
        StartMatchCommand = new RelayCommand(() => ChangePhase("Running"), () => Phase is "Ready" or "Warmup");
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
    public IReadOnlyList<string> Alpha { get; } = ["Alpha_jk", "Alpha_m0re", "Alpha_zen", "Alpha_tyx", "Alpha_riv"];
    public IReadOnlyList<string> Bravo { get; } = ["Bravo_nex", "Bravo_kai", "Bravo_rush", "Bravo_milo", "Bravo_dent"];

    public RelayCommand BackCommand { get; }
    public RelayCommand StartWarmupCommand { get; }
    public RelayCommand StartMatchCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResumeCommand { get; }
    public RelayCommand SyncCommand { get; }

    public void Load(TournamentPreview selected)
    {
        Status = selected.Name;
        Map = selected.Name.Contains("Dust") ? "Dust II" : selected.Name.Contains("Mirage") ? "Mirage" : selected.Name.Contains("Inferno") ? "Inferno" : "Dust II";
        Notice = "Preview only - no server commands are sent.";
        ChangePhase(selected.State);
    }

    private void ChangePhase(string phase)
    {
        Phase = phase;
        _paused = false;
        Recording = phase switch
        {
            "Running" => "Automatic - recording (sample)",
            "Warmup" => "Automatic - warmup not recorded",
            "Sync pending" => "Automatic - recording finalized (sample)",
            _ => "Automatic - waiting for official match"
        };
        var active = phase switch { "Warmup" => 0, "Running" => 1, "Sync pending" => 4, _ => -1 };
        string[] names = ["Warmup", "Official match", "Halftime switch", "Match end", "Upload", "Analysis sync"];
        Phases = names.Select((name, i) => new PhasePreview(name,
            i < active ? "Complete" : i == active ? "In progress" : "Pending",
            i < active ? "#76E4B3" : i == active ? "#F58220" : "#A1AAB6",
            i == active ? "#30271F" : "Transparent")).ToArray();
        RefreshCommands();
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
