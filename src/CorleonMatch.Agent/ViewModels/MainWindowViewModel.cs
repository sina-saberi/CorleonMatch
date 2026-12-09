using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private ViewModelBase _currentPage;
    private readonly AgentLog _log;
    private readonly DedicatedServer _server;
    private readonly System.Windows.Threading.DispatcherTimer _serverTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private CancellationTokenSource? _serverStartup;
    private bool _serverBusy;
    private bool _shuttingDown;
    private string _serverState = "Offline";
    private string? _serverUserId;
    private readonly CorleonMatch.GameServers.Contracts.IGameClient _gameClient = new CorleonMatch.GameServers.CounterStrikeSource.CounterStrikeSourceClient();
    private Guid _serverInstance; private Guid _registeredTournament;
    private Guid _serverVersion;
    private Guid? _serverOperationTournament;
    private long _registrationUntil;
    private string? _serverAddress;
    private bool _registrationBusy;
    private bool _joinBusy;
    private AgentUser? _currentUser;
    public AgentUser? CurrentUser { get => _currentUser; private set => SetProperty(ref _currentUser, value); }
    private bool _enteredInterface => CurrentUser is not null;
    private bool _sessionBusy;
    private bool _signingOut;
    private bool _disposed;
    private string? _identityDecision;
    private bool _initialSync;
    private DateTimeOffset? _lastTournamentSync;
    private bool _detailBusy;
    private int _navigationRevision;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Threading.DispatcherTimer _sessionTimer = new() { Interval = TimeSpan.FromSeconds(30) };

    public MainWindowViewModel(AgentLog log)
    {
        _log = log; _server = new DedicatedServer(log);
        _authentication.PersistenceWarning += log.Warning;
        Login = new LoginViewModel(_authentication, OnSignedIn, log);
        Logs = new LogsViewModel(log, ShowStatus);
        Settings = new SettingsViewModel(ShowStatus, log);
        Status = new StatusViewModel(OpenTournament, ShowLogin, ShowLogs, ShowSettings);
        Tournament = new TournamentViewModel(ShowStatus, ToggleServer, CanToggleServer, LaunchJoin, CanLaunchJoin);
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
        ((System.Collections.Specialized.INotifyCollectionChanged)log.Entries).CollectionChanged += (_, _) =>
        {
            if (_enteredInterface) Status.SetActivities(log.Entries);
        };
        _sessionTimer.Tick += async (_, _) => await CheckSessionAsync();
        _serverTimer.Tick += (_, _) => ObserveServer();
        _serverTimer.Start();
        _log.Info("Agent initialized.");
    }

    private void UpdateNavigationLock()
    {
        NavigationLocked = Settings.RequiresInstallation || !Settings.StorageReady || Settings.IsSearching || Settings.IsSaving;
        HomeCommand.NotifyCanExecuteChanged(); Tournament.PrepareServerCommand.NotifyCanExecuteChanged();
        Tournament.LaunchJoinCommand.NotifyCanExecuteChanged();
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
        Status.SetActivities(_log.Entries);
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
                await RenewServerAsync(); await RefreshTournamentsAsync();
                await SyncGameIdentityAsync();
            }
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (_disposed || _signingOut) return;
            if (Status.ConnectionStatus != "Backend connection unavailable.")
                _log.Warning("Backend session could not be checked; retaining local session.");
            Status.ConnectionStatus = "Backend connection unavailable.";
            MarkTournamentSyncStale();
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

    private void MarkTournamentSyncStale()
    {
        Status.ListStatus = _lastTournamentSync is null ? "Unavailable" : "Stale";
        Status.UpdateMetrics(Settings.StorageReady ? Settings.StoragePath : null, false, _lastTournamentSync);
        if (Tournament.Detail is not null) Tournament.SetStale(true);
    }

    private async Task RefreshTournamentsAsync()
    {
        if (_disposed || _signingOut || CurrentUser is null) return;
        try
        {
            var summaries = await _authentication.GetTournamentsAsync(_lifetime.Token);
            if (_disposed || _signingOut) return;
            var first = _lastTournamentSync is null;
            Status.SetTournaments(summaries);
            _lastTournamentSync = DateTimeOffset.UtcNow;
            Status.ListStatus = summaries.Count == 0 ? "No tournaments" : "";
            Status.UpdateMetrics(Settings.StorageReady ? Settings.StoragePath : null, true, _lastTournamentSync);
            if (first) _log.Success("Tournament list synchronized.");
            if (Tournament.Detail is { } detail && !_detailBusy && ReferenceEquals(CurrentPage, Tournament))
                await RefreshDetailAsync(detail.Tournament.Id, false);
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            Status.SetTournaments([]);
            Tournament.Clear();
            _lastTournamentSync = null;
            MarkTournamentSyncStale();
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (_disposed || _signingOut) return;
            if (Status.ListStatus != "Stale" && Status.ListStatus != "Unavailable") _log.Warning("Tournament synchronization unavailable.");
            MarkTournamentSyncStale();
        }
    }

    private void ShowStatus() { Settings.RefreshIdentity(); Navigate(Status); }
    private void ShowLogs() => Navigate(Logs);
    private void ShowSettings() { _navigationRevision++; CurrentPage = _enteredInterface ? Settings : Login; }

    private void Navigate(ViewModelBase page)
    {
        _navigationRevision++;
        CurrentPage = !_enteredInterface ? Login : Settings.CanLeave() ? page : Settings;
    }
    private async void ShowLogin()
    {
        if (_disposed || !_enteredInterface || _signingOut) return;
        if (HasActiveTournament)
        {
            _log.Warning("Stop the local server before signing out.");
            return;
        }
        _signingOut = true;
        _sessionTimer.Stop();
        while ((_sessionBusy || _detailBusy) && !_disposed) await Task.Delay(50);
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
        _serverStartup?.Cancel(); CurrentUser = null;
        _identityDecision = null;
        _lastTournamentSync = null;
        _navigationRevision++;
        Status.SetTournaments([]);
        Status.SetActivities([]);
        Status.ListStatus = "Not synced";
        Status.UpdateMetrics(null, false, null);
        Tournament.Clear();
        Status.ConnectionStatus = "Disconnected";
        Login.ShowSessionMessage(message);
        CurrentPage = Login;
    }

    // Actual owned-server state will be supplied by the server coordinator.
    public bool HasActiveTournament => _serverBusy || _server.IsOwned;

    private bool CanToggleServer() =>
        !_disposed && !_shuttingDown && !_signingOut && !_serverBusy &&
        CurrentUser is not null && Tournament.Detail is { } detail &&
        (_server.IsOwned
            ? _server.TournamentId == detail.Tournament.Id && _serverUserId == CurrentUser.Id
            : Tournament.CanOperate && !NavigationLocked && !detail.ServerRegistered && detail.Tournament.Status == "Upcoming");

    private async void ToggleServer()
    {
        if (!CanToggleServer() || Tournament.Detail is not { } selected || CurrentUser is not { } user) return;
        _serverBusy = true;
        try
        {
            if (_server.IsOwned)
            {
                if (System.Windows.MessageBox.Show("Stop the local dedicated server?", "Stop server",
                    System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning,
                    System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
                SetServerState("Stopping");
                await _server.StopAsync(); await RemoveRegistrationAsync();
                _serverUserId = null;
                SetServerState("Offline");
                await RefreshDetailAsync(selected.Tournament.Id, false);
                return;
            }

            _serverOperationTournament = selected.Tournament.Id;
            _registrationUntil = 0;
            SetServerState("Starting");
            using var startup = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            _serverStartup = startup;
            var fresh = await _authentication.GetTournamentAsync(selected.Tournament.Id, startup.Token);
            if (_disposed || _signingOut || _shuttingDown || CurrentUser?.Id != user.Id ||
                Tournament.Detail?.Tournament.Id != selected.Tournament.Id ||
                fresh.Tournament.Id != selected.Tournament.Id || !fresh.Tournament.CanManage ||
                fresh.Tournament.Status != "Upcoming" || fresh.ServerRegistered || !Settings.CanLeave())
                throw new InvalidOperationException("Server startup authorization or configuration is no longer valid.");
            Tournament.Load(fresh, DateTimeOffset.UtcNow, false, user.Id);
            _serverAddress = LanAddress.Resolve();
            _registeredTournament = fresh.Tournament.Id; _serverInstance = Guid.NewGuid();
            _serverVersion = fresh.Tournament.Version;
            _serverUserId = user.Id;
            await new GameDependencyInstaller(_authentication, _log).SynchronizeAsync(Settings.GamePath, startup.Token);
            startup.Token.ThrowIfCancellationRequested();
            if (_disposed || _signingOut || _shuttingDown || CurrentUser?.Id != user.Id)
                throw new InvalidOperationException("Server startup authorization changed.");
            await _server.StartAsync(fresh, Settings.GamePath, startup.Token);
            try
            {
                await _authentication.RegisterServerAsync(fresh.Tournament.Id, _serverVersion, _serverInstance,
                    _serverAddress, _server.GetLocalConnection(), startup.Token);
                _registrationUntil = Environment.TickCount64 + 90_000;
            }
            catch
            {
                await _server.StopAsync();
                throw;
            }
            SetServerState("Ready");
            await RefreshDetailAsync(fresh.Tournament.Id, false);
        }
        catch (OperationCanceledException) when (_shuttingDown || _signingOut || _disposed)
        {
            SetServerState(_server.IsOwned ? "Failed" : "Offline");
        }
        catch (Exception ex)
        {
            _log.Error("Server operation failed: " + ex.GetType().Name);
            if (ex is InvalidOperationException or UnauthorizedAccessException or TimeoutException)
                _log.Warning(ex.Message);
            SetServerState("Failed");
        }
        finally
        {
            _serverStartup = null;
            _serverBusy = false;
            ObserveServer();
        }
    }

    private async Task RenewServerAsync()
    {
        if (_serverBusy || _registrationBusy || !_server.IsReady || _serverAddress is null ||
            _serverUserId != CurrentUser?.Id || _shuttingDown) return;
        _registrationBusy = true;
        try
        {
            IReadOnlyList<string> observed = [];
            IReadOnlyDictionary<string, int>? sides = null;
            try
            {
                var roster = await _server.ObserveRosterAsync(_lifetime.Token);
                sides = roster.ToDictionary(p => p.GameId, p => p.Team, StringComparer.Ordinal);
                observed = sides.Keys.ToArray();
            }
            catch (Exception ex) when (ex is System.IO.IOException or System.Net.Sockets.SocketException or OperationCanceledException or InvalidOperationException)
            {
                _lifetime.Token.ThrowIfCancellationRequested();
                try { observed = await _server.ObserveActiveGameIdsAsync(_lifetime.Token); }
                catch (Exception fallback) when (fallback is System.IO.IOException or System.Net.Sockets.SocketException or OperationCanceledException or InvalidOperationException)
                {
                    _log.Warning("Server player observation unavailable; connection confirmation cleared.");
                }
            }
            if (_disposed || _shuttingDown || !_server.IsReady || _serverUserId != CurrentUser?.Id) return;
            await _authentication.RegisterServerAsync(_registeredTournament, _serverVersion, _serverInstance,
                _serverAddress, _server.GetLocalConnection(), _lifetime.Token, observed, sides);
            _registrationUntil = Environment.TickCount64 + 90_000;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or InvalidOperationException)
        {
            _log.Warning("Server registration renewal unavailable. New joins may be unavailable.");
        }
        finally { _registrationBusy = false; }
    }

    private async Task RemoveRegistrationAsync()
    {
        while (_registrationBusy) await Task.Delay(50);
        _registrationUntil = 0;
        if (_registeredTournament == Guid.Empty || _serverInstance == Guid.Empty) return;
        try
        {
            await _authentication.RemoveServerAsync(_registeredTournament, _serverInstance, _lifetime.Token);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or InvalidOperationException)
        {
            _log.Warning("Server registration could not be removed; it will expire automatically.");
        }
        finally { _registeredTournament = Guid.Empty; _serverInstance = Guid.Empty; }
    }

    private bool CanLaunchJoin() => !_disposed && !_signingOut && !_shuttingDown && !_joinBusy &&
        CurrentUser is not null && !NavigationLocked && Tournament.CanJoin;

    private async void LaunchJoin()
    {
        if (!CanLaunchJoin() || Tournament.Detail is not { } selected || CurrentUser is not { } user) return;
        _joinBusy = true;
        Tournament.LaunchJoinCommand.NotifyCanExecuteChanged();
        var revision = _navigationRevision;
        try
        {
            var fresh = await _authentication.GetTournamentAsync(selected.Tournament.Id, _lifetime.Token);
            if (!fresh.Tournament.CanJoin || fresh.Tournament.Id != selected.Tournament.Id ||
                fresh.Tournament.AssignedTeam is not ("Alpha" or "Bravo"))
                throw new UnauthorizedAccessException("Tournament join not authorized.");
            var connection = await _authentication.GetServerConnectionAsync(selected.Tournament.Id, _lifetime.Token);
            if (_disposed || _signingOut || _shuttingDown || CurrentUser?.Id != user.Id ||
                revision != _navigationRevision || Tournament.Detail?.Tournament.Id != selected.Tournament.Id ||
                !Settings.CanLeave()) return;
            if (_server.IsReady && _server.TournamentId == selected.Tournament.Id && _serverUserId == user.Id)
                connection = _server.GetLocalConnection();
            var result = _gameClient.LaunchAndJoin(Settings.GamePath, connection);
            if (result == CorleonMatch.GameServers.Contracts.ClientLaunchResult.AlreadyRunning)
            {
                _log.Warning("Game already running. Close it before Launch & Join.");
                System.Windows.MessageBox.Show("Close the running game and select Launch & Join again.", "Launch & Join");
            }
            else _log.Info("Game launch requested. Awaiting server-side connection confirmation.");
        }
        catch (Exception ex)
        {
            if (!_disposed) _log.Warning("Game join could not be requested: " + ex.GetType().Name);
        }
        finally { _joinBusy = false; Tournament.LaunchJoinCommand.NotifyCanExecuteChanged(); }
    }

    private void SetServerState(string state)
    {
        _serverState = state;
        var detail = _server.IsOwned ? $"Port {_server.Port}" : "Local server";
        var color = state == "Ready" ? "#76E4B3" : state == "Failed" ? "#FF9696" :
            state is "Starting" or "Stopping" ? "#F7CB70" : "#A1AAB6";
        Status.SetServerState(state, detail, color);
        UpdateTournamentServer();
    }

    private void UpdateTournamentServer()
    {
        var selectedId = Tournament.Detail?.Tournament.Id;
        var relevant = selectedId is not null && _serverOperationTournament == selectedId;
        Tournament.UpdateServer(relevant ? _serverState : null,
            _server.IsOwned && _server.TournamentId == selectedId,
            relevant && _server.IsReady && Environment.TickCount64 < _registrationUntil);
    }

    private void ObserveServer()
    {
        if (_disposed) return;
        if (!_serverBusy && _serverState == "Ready" && !_server.IsOwned)
        {
            _log.Warning("Local dedicated server terminated unexpectedly.");
            _serverUserId = null;
            SetServerState("Failed");
        }
        else UpdateTournamentServer();
        Tournament.LaunchJoinCommand.NotifyCanExecuteChanged();
    }

    public async Task<bool> ShutdownServerAsync()
    {
        _shuttingDown = true;
        _serverStartup?.Cancel();
        try
        {
            while (_serverBusy) await Task.Delay(50);
            if (_server.IsOwned)
            {
                SetServerState("Stopping");
                await _server.StopAsync(); await RemoveRegistrationAsync();
            }
            SetServerState("Offline");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error("Server shutdown failed: " + ex.GetType().Name);
            _shuttingDown = false;
            SetServerState("Failed");
            return false;
        }
    }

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

    private async void OpenTournament(TournamentPreview selected)
    {
        if (!Settings.CanLeave()) { ShowSettings(); return; }
        await RefreshDetailAsync(selected.Id, true);
    }

    private async Task RefreshDetailAsync(Guid id, bool open)
    {
        if (_disposed || _signingOut || CurrentUser is not { } user || _detailBusy) return;
        _detailBusy = true;
        var revision = _navigationRevision;
        var root = Settings.StorageReady ? Settings.StoragePath : null;
        Status.IsLoading = open;
        try
        {
            var detail = await _authentication.GetTournamentAsync(id, _lifetime.Token);
            if (_disposed || _signingOut || CurrentUser?.Id != user.Id || revision != _navigationRevision) return;
            if (detail.Tournament.Id != id) throw new InvalidOperationException("Unexpected tournament response.");
            var fetchedAt = DateTimeOffset.UtcNow;
            Tournament.Load(detail, fetchedAt, false, user.Id);
            UpdateTournamentServer();
            if (open) CurrentPage = Tournament;
            if (root is not null)
            {
                try { TournamentSnapshotStore.Save(root, new(user.Id, _authentication.Origin, fetchedAt, detail)); }
                catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException)
                { _log.Warning("Tournament configuration could not be cached."); }
            }
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound)
        {
            if (_disposed || _signingOut || revision != _navigationRevision) return;
            if (root is not null)
            {
                try { TournamentSnapshotStore.Remove(root, user.Id, _authentication.Origin, id); }
                catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException) { _log.Warning("Obsolete snapshot could not be removed."); }
            }
            Tournament.Clear();
            CurrentPage = Status;
            Status.ListStatus = "Unavailable";
            _log.Warning("Tournament is no longer accessible.");
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (_disposed || _signingOut || revision != _navigationRevision) return;
            _log.Warning("Tournament details could not be refreshed.");
            if (Tournament.Detail?.Tournament.Id == id && !open) Tournament.SetStale(true);
            else if (open && root is not null)
            {
                try
                {
                    var cached = TournamentSnapshotStore.Load(root, user.Id, _authentication.Origin, id);
                    if (cached is not null)
                    {
                        Tournament.Load(cached.Detail, cached.FetchedAt, true, user.Id);
                        CurrentPage = Tournament;
                    }
                    else Status.ListStatus = "Unavailable";
                }
                catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException)
                { Status.ListStatus = "Unavailable"; _log.Warning("Saved tournament configuration could not be read."); }
            }
        }
        finally { _detailBusy = false; Status.IsLoading = false; }
    }

    public void Dispose() { _disposed = true; _serverTimer.Stop(); _serverStartup?.Cancel(); _server.Dispose(); _sessionTimer.Stop(); _lifetime.Cancel(); _authentication.Dispose(); _lifetime.Dispose(); }
}
