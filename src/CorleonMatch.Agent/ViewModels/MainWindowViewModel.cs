using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private ViewModelBase _currentPage;
    private readonly AgentLog _log;
    private AgentUser? _currentUser;
    public AgentUser? CurrentUser { get => _currentUser; private set => SetProperty(ref _currentUser, value); }
    private bool _enteredInterface => CurrentUser is not null;
    private bool _sessionBusy;
    private bool _signingOut;
    private bool _disposed;
    private string? _identityDecision;
    private bool _initialSync;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Threading.DispatcherTimer _sessionTimer = new() { Interval = TimeSpan.FromSeconds(30) };

    public MainWindowViewModel(AgentLog log)
    {
        _log = log;
        _authentication.PersistenceWarning += log.Warning;
        Login = new LoginViewModel(_authentication, OnSignedIn, log);
        Logs = new LogsViewModel(log, ShowStatus);
        Settings = new SettingsViewModel(ShowStatus, log);
        Status = new StatusViewModel(OpenTournament, ShowLogin, ShowLogs, ShowSettings);
        Tournament = new TournamentViewModel(ShowStatus);
        _currentPage = Login;
        HomeCommand = new RelayCommand(ShowStatus, () => !NavigationLocked);
        Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.GameIdentity))
            {
                Status.GameIdentity = Settings.GameIdentity;
                Tournament.GameIdentity = Settings.GameIdentity;
            }
            if (e.PropertyName is nameof(SettingsViewModel.RequiresInstallation) or nameof(SettingsViewModel.StorageReady) or nameof(SettingsViewModel.IsSearching) or nameof(SettingsViewModel.IsSaving))
            {
                UpdateNavigationLock();
            }
        };
        UpdateNavigationLock();
        _sessionTimer.Tick += async (_, _) => await CheckSessionAsync();
        _log.Info("Agent initialized.");
    }

    private void UpdateNavigationLock()
    {
        NavigationLocked = Settings.RequiresInstallation || !Settings.StorageReady || Settings.IsSearching || Settings.IsSaving;
        HomeCommand.NotifyCanExecuteChanged();
    }

    public async Task InitializeAsync()
    {
        Login.SetRestoring(true);
        try
        {
            await Task.WhenAll(Settings.DetectAsync(), RestoreSessionAsync());
        }
        finally { Login.SetRestoring(false); }
        if (_enteredInterface && ReferenceEquals(CurrentPage, Settings) && Settings.CanLeave())
            ShowStatus();
        _initialSync = true;
        await CheckSessionAsync();
    }

    private async Task RestoreSessionAsync()
    {
        try
        {
            var user = await _authentication.RestoreSessionAsync();
            if (_disposed || user is null) return;
            _log.Success("Saved session restored.");
            OnSignedIn(user);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (_disposed) return;
            _log.Warning("Saved session could not be verified with the backend.");
            Login.ShowSessionMessage("Cannot complete sign-in. Check the server connection.");
        }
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

    private void OnSignedIn(AgentUser user)
    {
        if (_disposed) return;
        CurrentUser = user;
        _log.Success("Backend sign-in completed.");
        Status.ConnectionStatus = $"Connected as {user.Name}";
        _sessionTimer.Start();
        ShowStatus();
        if (_initialSync) _ = CheckSessionAsync();
    }

    private async Task CheckSessionAsync()
    {
        if (_disposed || !_enteredInterface || _sessionBusy || _signingOut) return;
        _sessionBusy = true;
        try
        {
            var user = await _authentication.GetCurrentUserAsync();
            if (_disposed || _signingOut) return;
            if (user is null)
            {
                _authentication.ClearSession();
                EndSession("Session expired. Please sign in again.");
                _log.Warning("Backend session expired.");
            }
            else
            {
                CurrentUser = user;
                Status.ConnectionStatus = $"Connected as {user.Name}";
                await SyncGameIdentityAsync();
            }
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (_disposed || _signingOut) return;
            if (Status.ConnectionStatus != "Backend connection unavailable.")
                _log.Warning("Backend session could not be checked; retaining local session.");
            Status.ConnectionStatus = "Backend connection unavailable.";
        }
        finally { _sessionBusy = false; }
    }

    private async Task SyncGameIdentityAsync()
    {
        if (_disposed || _signingOut || CurrentUser is null || Settings.IsSearching || Settings.IsSaving ||
            Settings.GameIdentity is not { } identity) return;
        try
        {
            var linked = await _authentication.GetGameIdentityAsync(_lifetime.Token);
            if (_disposed || _signingOut || Settings.GameIdentity?.SteamId64 != identity.SteamId64) return;
            if (linked.GameId == identity.SteamId64) return;
            var decision = $"{CurrentUser.Id}|{linked.GameId}|{identity.SteamId64}";
            if (_identityDecision == decision) return;
            if (linked.GameId is not null)
            {
                // Never silently replace another installation's association.
                _identityDecision = decision;
                if (!System.Windows.Application.Current.MainWindow.IsVisible) { _identityDecision = null; return; }
                if (System.Windows.MessageBox.Show(System.Windows.Application.Current.MainWindow,
                    $"Your linked LAN game ID is {linked.GameId}. This installation reports {identity.SteamId64}. Replace the linked ID?",
                    "Link game identity", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question,
                    System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
            }
            if (_disposed || _signingOut) return;
            await _authentication.LinkGameIdentityAsync(identity.SteamId64, linked.GameId, _lifetime.Token);
            _identityDecision = decision;
            _log.Success("LAN game identity linked.");
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            _log.Warning("LAN game identity conflict. The association was not changed.");
            _identityDecision = $"{CurrentUser?.Id}|conflict|{identity.SteamId64}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (!_disposed) _log.Warning("LAN game identity synchronization unavailable.");
        }
    }

    private void ShowStatus() { Settings.RefreshIdentity(); Navigate(Status); }
    private void ShowLogs() => Navigate(Logs);
    private void ShowSettings() => CurrentPage = _enteredInterface ? Settings : Login;

    private void Navigate(ViewModelBase page)
    {
        CurrentPage = !_enteredInterface ? Login : Settings.CanLeave() ? page : Settings;
    }
    private async void ShowLogin()
    {
        if (_disposed || !_enteredInterface || _signingOut) return;
        _signingOut = true;
        _sessionTimer.Stop();
        while (_sessionBusy && !_disposed) await Task.Delay(50);
        if (_disposed) return;
        _sessionBusy = true;
        var message = "";
        try
        {
            await _authentication.SignOutAsync();
            _log.Success("Backend sign-out completed.");
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            message = "Signed out locally. Backend sign-out could not be confirmed.";
            _log.Warning(message);
        }
        finally
        {
            if (!_disposed) EndSession(message);
            _sessionBusy = false;
            _signingOut = false;
        }
    }

    private void EndSession(string message)
    {
        _sessionTimer.Stop();
        CurrentUser = null;
        _identityDecision = null;
        Status.ConnectionStatus = "Disconnected";
        Login.ShowSessionMessage(message);
        CurrentPage = Login;
    }

    // Preview state only; real active-match ownership belongs to the future server coordinator.
    public bool HasActiveTournament => _enteredInterface && Tournament.Phase is "Warmup" or "Running";

    public (string Status, bool CanOpenLogs, bool CanOpenSettings) GetTrayState()
    {
        var status = Settings.IsSearching ? "Searching for game"
            : !_enteredInterface ? "Sign-in required"
            : Settings.RequiresInstallation || !Settings.ValidInstallation || !Settings.StorageReady ? "Local setup required"
            : HasActiveTournament ? "Tournament active"
            : "Ready";
        return (status, _enteredInterface && !NavigationLocked && Settings.ValidInstallation, _enteredInterface);
    }

    public void OpenTrayLogs()
    {
        if (GetTrayState().CanOpenLogs) ShowLogs();
    }

    public void OpenTraySettings()
    {
        if (GetTrayState().CanOpenSettings) ShowSettings();
    }

    private void OpenTournament(TournamentPreview selected)
    {
        if (!Settings.CanLeave()) { ShowSettings(); return; }
        Tournament.Load(selected);
        CurrentPage = Tournament;
    }

    public void Dispose() { _disposed = true; _sessionTimer.Stop(); _lifetime.Cancel(); _authentication.Dispose(); _lifetime.Dispose(); }
}
