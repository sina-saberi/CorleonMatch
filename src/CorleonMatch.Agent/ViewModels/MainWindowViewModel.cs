using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private ViewModelBase _currentPage;

    public MainWindowViewModel()
    {
        Login = new LoginViewModel(_authentication, OnSignedIn, ShowPreview);
        Logs = new LogsViewModel(ShowStatus);
        Settings = new SettingsViewModel(ShowStatus);
        Status = new StatusViewModel(OpenTournament, ShowLogin, () => CurrentPage = Logs, () => CurrentPage = Settings);
        Tournament = new TournamentViewModel(ShowStatus);
        _currentPage = Login;
        HomeCommand = new RelayCommand(ShowStatus);
    }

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
        Status.ConnectionStatus = $"Connected as {name}";
        ShowStatus();
    }

    private void ShowPreview()
    {
        Status.ConnectionStatus = "Preview mode - not authenticated";
        ShowStatus();
    }

    private void ShowStatus() => CurrentPage = Status;
    private void ShowLogin() => CurrentPage = Login;

    private void OpenTournament(TournamentPreview selected)
    {
        Tournament.Load(selected);
        CurrentPage = Tournament;
    }

    public void Dispose() => _authentication.Dispose();
}
