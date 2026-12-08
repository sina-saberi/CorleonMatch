using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private ViewModelBase _currentPage;
    private readonly AgentLog _log;

    public MainWindowViewModel(AgentLog log)
    {
        _log = log;
        Login = new LoginViewModel(_authentication, OnSignedIn, ShowPreview, log);
        Logs = new LogsViewModel(log, ShowStatus);
        Settings = new SettingsViewModel(ShowStatus, log);
        Status = new StatusViewModel(OpenTournament, ShowLogin, ShowLogs, ShowSettings);
        Tournament = new TournamentViewModel(ShowStatus);
        _currentPage = Login;
        HomeCommand = new RelayCommand(ShowStatus, () => !Settings.RequiresInstallation);
        Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.GameIdentity))
            {
                Status.GameIdentity = Settings.GameIdentity;
                Tournament.GameIdentity = Settings.GameIdentity;
            }
            if (e.PropertyName == nameof(SettingsViewModel.RequiresInstallation))
            {
                HomeCommand.NotifyCanExecuteChanged();
                NavigationLocked = Settings.RequiresInstallation;
            }
        };
        NavigationLocked = Settings.RequiresInstallation;
        _log.Info("Agent initialized.");
    }

    public async Task InitializeAsync()
    {
        await Settings.DetectAsync();
        if (Settings.ValidInstallation && !Settings.SaveFailed && ReferenceEquals(CurrentPage, Settings) && !Settings.RequiresInstallation)
            ShowStatus();
    }

    private bool _navigationLocked;
    public bool NavigationLocked { get => _navigationLocked; private set => SetProperty(ref _navigationLocked, value); }
    private bool _showNavigation;
    private bool _isStatusPage;
    private bool _isLogsPage;
    private bool _isSettingsPage;
    public bool ShowNavigation { get => _showNavigation; private set => SetProperty(ref _showNavigation, value); }
    public bool IsStatusPage { get => _isStatusPage; private set => SetProperty(ref _isStatusPage, value); }
    public bool IsLogsPage { get => _isLogsPage; private set => SetProperty(ref _isLogsPage, value); }
    public bool IsSettingsPage { get => _isSettingsPage; private set => SetProperty(ref _isSettingsPage, value); }
    public RelayCommand HomeCommand { get; }
    public LogsViewModel Logs { get; }
    public SettingsViewModel Settings { get; }
    public LoginViewModel Login { get; }
    public StatusViewModel Status { get; }
    public TournamentViewModel Tournament { get; }
    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (!SetProperty(ref _currentPage, value)) return;
            NotifyNavigationChanged();
        }
    }

    private void NotifyNavigationChanged()
    {
        IsStatusPage = ReferenceEquals(CurrentPage, Status);
        IsLogsPage = ReferenceEquals(CurrentPage, Logs);
        IsSettingsPage = ReferenceEquals(CurrentPage, Settings);
        ShowNavigation = IsStatusPage || IsLogsPage || IsSettingsPage;
    }

    private void OnSignedIn(string name)
    {
        _log.Success("Backend sign-in completed.");
        Status.ConnectionStatus = $"Connected as {name}";
        ShowStatus();
    }

    private void ShowPreview()
    {
        _log.Info("Opened local interface; no backend session established.");
        Status.ConnectionStatus = "Preview mode - not authenticated";
        ShowStatus();
    }

    private void ShowStatus() { Settings.RefreshIdentity(); Navigate(Status); }
    private void ShowLogs() => Navigate(Logs);
    private void ShowSettings() => CurrentPage = Settings;

    private void Navigate(ViewModelBase page)
    {
        CurrentPage = Settings.CanLeave() ? page : Settings;
    }
    private void ShowLogin() { _log.Info("Returned to sign-in screen."); CurrentPage = Login; }

    private void OpenTournament(TournamentPreview selected)
    {
        if (!Settings.CanLeave()) { ShowSettings(); return; }
        Tournament.Load(selected);
        CurrentPage = Tournament;
    }

    public void Dispose() => _authentication.Dispose();
}
