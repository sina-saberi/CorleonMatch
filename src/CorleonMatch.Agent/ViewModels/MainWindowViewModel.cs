using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Realtime.Connections;
using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Agent.Updates;
using CorleonMatch.Realtime.Contracts.Commands;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private readonly AgentRealtimeConnection _realtime;
    private readonly DemoUploadQueue _uploads;
    private ViewModelBase _currentPage;
    private readonly AgentLog _log;
    private AgentUser? _currentUser;
    public AgentUser? CurrentUser { get => _currentUser; private set => SetProperty(ref _currentUser, value); }
    private bool _enteredInterface => CurrentUser is not null;
    private bool _sessionBusy;
    private bool _signingOut;
    private bool _disposed;
    private bool _updating;
    private string? _identityDecision;
    private bool _identitySyncBusy;
    private DateTimeOffset? _lastTournamentSync;
    private bool _detailBusy;
    private int _navigationRevision;
    private readonly CancellationTokenSource _lifetime = new();
    private bool _refreshPending;
    private bool _refreshing;
    private readonly System.Windows.Threading.DispatcherTimer _telemetryTimer;

    public MainWindowViewModel(AgentLog log)
    {
        _log = log;
        _realtime = new(_authentication, System.Windows.Threading.Dispatcher.CurrentDispatcher);
        _realtime.SynchronizeAsync = SynchronizeSessionAsync;
        _realtime.StateChanged += OnConnectionStateChanged;
        _authentication.PersistenceWarning += log.Warning;
        Login = new LoginViewModel(_authentication, OnSignedIn, log);
        Logs = new LogsViewModel(log, ShowStatus);
        Settings = new SettingsViewModel(ShowStatus, log);
        Status = new StatusViewModel(OpenTournament, ShowLogin, ShowLogs, ShowSettings);
        Operations = new TournamentOperationalCoordinator(_authentication,_realtime,()=>Settings.GamePath,()=>Settings.StoragePath,()=>CurrentUser?.Id ?? "",log);
        _realtime.ExecuteOperationAsync = operation =>
            _updating || _signingOut || CurrentUser is null || !Settings.ValidInstallation || !Settings.StorageReady
                ? Task.FromResult(new AgentOperationReceipt(false, "AgentNotReady"))
                : Operations.ExecuteRemoteAsync(operation);
        _realtime.ReadOperationControlsAsync = id =>
            _signingOut || CurrentUser is null || !Settings.ValidInstallation || !Settings.StorageReady
                ? Task.FromResult(new AgentOperationControls(null, false, false, false, false, false))
                : Operations.ReadRemoteControlsAsync(id);
        _realtime.CatalogChanged += () => _ = RefreshFromNotificationAsync();
        _realtime.TournamentChanged += change =>
        {
            if (!change.Operational || change.TournamentId != Operations.TournamentId)
                _ = RefreshFromNotificationAsync();
        };
        _realtime.IdentityChanged += () => _ = SyncGameIdentityAsync();
        Settings.Saved += () => _ = SyncGameIdentityAsync(allowReplacement: true);
        _uploads = new(_authentication, () => Settings.StoragePath, () => _signingOut ? "" : CurrentUser?.Id ?? "", log);
        _realtime.SessionHeartbeat += Settings.RefreshIdentity;
        _realtime.SessionHeartbeat += () => _ = _uploads.DrainAsync(_lifetime.Token);
        Operations.DemoPreserved += () => _ = _uploads.DrainAsync(_lifetime.Token);
        Tournament = new TournamentViewModel(ShowStatus,Operations, _uploads, () => Settings.StorageReady ? Settings.StoragePath : null);
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        _uploads.Changed += () =>
        {
            if (_disposed || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished) return;
            dispatcher.BeginInvoke(() =>
            {
                if (!_disposed && !_signingOut && CurrentUser is not null) Tournament.Transfers.RefreshUploads();
            });
        };
        _telemetryTimer = new(TimeSpan.FromSeconds(5), System.Windows.Threading.DispatcherPriority.Background,
            (_, _) => RefreshTelemetry(), dispatcher);
        Settings.OperationalLock=()=>Operations.HasActive;
        Operations.Changed+=()=>Status.UpdateOperational(Operations.Evidence,Operations.HasActive);
        Startup = new StartupViewModel(RestoreSessionAsync);
        _currentPage = Startup;
        HomeCommand = new RelayCommand(ShowStatus, () => !NavigationLocked);
        Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.GameIdentity))
            {
                Status.GameIdentity = Settings.GameIdentity;
                Tournament.GameIdentity = Settings.GameIdentity;
                if (_realtime.CanInvoke) _ = SyncGameIdentityAsync();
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
        _log.Info("Agent initialized.");
    }

    private void UpdateNavigationLock()
    {
        NavigationLocked = Settings.RequiresInstallation || !Settings.StorageReady || Settings.IsSearching || Settings.IsSaving;
        HomeCommand.NotifyCanExecuteChanged();
    }

    private void RefreshTelemetry()
    {
        if (_disposed || !_enteredInterface || _signingOut) return;
        Status.UpdateMetrics(Settings.StorageReady ? Settings.StoragePath : null,
            _realtime.CanInvoke && Status.ListStatus is not ("Stale" or "Unavailable" or "Not synced"), _lastTournamentSync);
        _ = Tournament.RefreshTransfersAsync();
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(Settings.DetectAsync(), RestoreSessionAsync());
        if (_enteredInterface && ReferenceEquals(CurrentPage, Settings) && Settings.CanLeave())
            ShowStatus();
        if(CurrentUser!=null && Settings.StorageReady) { try { await Operations.RecoverAsync(); } catch(Exception e) when(e is System.IO.IOException or InvalidOperationException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException) { _log.Error("Operational recovery requires attention: "+e.Message); } }
        if (_enteredInterface) _realtime.Start();
    }

    private async Task RestoreSessionAsync()
    {
        if (_disposed || _sessionBusy) return;
        _sessionBusy = true;
        Startup.IsFailed = false;
        try
        {
            var user = await _authentication.RestoreSessionAsync(_lifetime.Token);
            if (_disposed) return;
            if (user is null) { CurrentPage = Login; return; }
            _log.Success("Saved session restored.");
            OnSignedIn(user);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or System.IO.IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or System.Net.CookieException or ArgumentException)
        {
            if (_disposed) return;
            _log.Warning("Saved session could not be verified; retaining local session.");
            Startup.IsFailed = true;
        }
        finally { _sessionBusy = false; }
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
    public StartupViewModel Startup { get; }
    public StatusViewModel Status { get; }
    public TournamentOperationalCoordinator Operations { get; }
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

    private async void OnSignedIn(AgentUser user)
    {
        if (_disposed) return;
        CurrentUser = user;
        _uploads.ResetStatus();
        Status.SetActivities(_log.Entries);
        _log.Success("Backend sign-in completed.");
        _realtime.Start();
        ShowStatus();
        if(Settings.StorageReady) { try { await Operations.RecoverAsync(); } catch(Exception e) when(e is System.IO.IOException or InvalidOperationException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException) { _log.Error("Operational recovery requires attention: "+e.Message); } }
    }

    private void OnConnectionStateChanged(AgentConnectionState state)
    {
        if (_disposed || !_enteredInterface || _signingOut) return;
        Status.ConnectionStatus = state == AgentConnectionState.Connected ? $"Connected as {CurrentUser!.Name}" : state.ToString();
        if (state is AgentConnectionState.Offline or AgentConnectionState.Reconnecting) MarkTournamentSyncStale();
    }

    private async Task<bool> SynchronizeSessionAsync()
    {
        if (_disposed || !_enteredInterface || _signingOut) return false;
        var user = await _authentication.GetCurrentUserAsync(_lifetime.Token);
        if (_disposed || _signingOut) return false;
        if (user is null || user.Id != CurrentUser?.Id)
        {
            _authentication.ClearSession();
            EndSession("Session expired. Please sign in again.");
            return false;
        }
        CurrentUser = user;
        if (!_realtime.CanInvoke) return true;
        if (!await RefreshTournamentsAsync(snapshot: true))
            throw new System.Net.Http.HttpRequestException("The tournament snapshot could not be synchronized.");
        await SyncGameIdentityAsync();
        await Operations.SynchronizeAsync();
        _ = _uploads.DrainAsync(_lifetime.Token);
        return true;
    }

    private async Task RefreshFromNotificationAsync()
    {
        _refreshPending = true;
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            while (_refreshPending && _realtime.CanInvoke && !_disposed && !_signingOut)
            {
                _refreshPending = false;
                await RefreshTournamentsAsync();
                await Operations.SynchronizeAsync();
            }
        }
        finally { _refreshing = false; }
    }

    private async Task SyncGameIdentityAsync(bool allowReplacement = false)
    {
        if (_disposed || _signingOut || _identitySyncBusy || CurrentUser is not { } user || Settings.IsSearching || Settings.IsSaving ||
            Settings.GameIdentity is not { } identity || Operations.HasActive || GameIdentityReader.HasLocalDedicatedServer()) return;
        _identitySyncBusy = true;
        try
        {
            var linked = await _realtime.GetIdentityAsync(_lifetime.Token);
            if (_disposed || _signingOut || CurrentUser?.Id != user.Id || Operations.HasActive || GameIdentityReader.HasLocalDedicatedServer() ||
                Settings.GameIdentity?.SteamId64 != identity.SteamId64) return;
            if (linked.GameId == identity.SteamId64) return;
            // Background observations never propose replacing an established link.
            // A shared log is not evidence that the operator changed accounts.
            if (linked.GameId is not null && !allowReplacement) return;
            var decision = $"{user.Id}|{linked.GameId}|{identity.SteamId64}";
            if (!allowReplacement && _identityDecision == decision) return;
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
            if (_disposed || _signingOut || CurrentUser?.Id != user.Id || Operations.HasActive || GameIdentityReader.HasLocalDedicatedServer() ||
                Settings.GameIdentity?.SteamId64 != identity.SteamId64) return;
            _identityDecision = decision;
            await _realtime.LinkIdentityAsync(new LinkGameIdentityCommand(identity.SteamId64, linked.GameId), _lifetime.Token);
            _log.Success("LAN game identity linked.");
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            _log.Warning(ex.Message);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (!_disposed) _log.Warning("LAN game identity synchronization unavailable.");
        }
        finally { _identitySyncBusy = false; }
    }

    private void MarkTournamentSyncStale()
    {
        Status.ListStatus = _lastTournamentSync is null ? "Unavailable" : "Stale";
        Status.UpdateMetrics(Settings.StorageReady ? Settings.StoragePath : null, false, _lastTournamentSync);
        if (Tournament.Detail is not null) Tournament.SetStale(true);
    }

    private async Task<bool> RefreshTournamentsAsync(bool snapshot = false)
    {
        if (_disposed || _signingOut || CurrentUser is null) return false;
        try
        {
            var summaries = snapshot ? await _authentication.GetTournamentsAsync(_lifetime.Token)
                : await _realtime.GetTournamentsAsync(_lifetime.Token);
            if (_disposed || _signingOut) return false;
            var first = _lastTournamentSync is null;
            Status.SetTournaments(summaries,Operations.TournamentId);
            _lastTournamentSync = DateTimeOffset.UtcNow;
            Status.ListStatus = summaries.Count == 0 ? "No tournaments" : "";
            Status.UpdateMetrics(Settings.StorageReady ? Settings.StoragePath : null, true, _lastTournamentSync);
            if (first) _log.Success("Tournament list synchronized.");
            if (Tournament.Detail is { } detail && !_detailBusy && ReferenceEquals(CurrentPage, Tournament))
                await RefreshDetailAsync(detail.Tournament.Id, false, snapshot);
            return true;
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            Status.SetTournaments([]);
            Tournament.Clear();
            _lastTournamentSync = null;
            MarkTournamentSyncStale();
            return false;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (_disposed || _signingOut) return false;
            if (Status.ListStatus != "Stale" && Status.ListStatus != "Unavailable") _log.Warning("Tournament synchronization unavailable.");
            MarkTournamentSyncStale();
            return false;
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
        if(Operations.HasActive&&Operations.OwnsCheckpoint) { _log.Warning("Stop the active tournament through tray Exit before signing out.");return; }
        _signingOut = true;
        await _realtime.StopAsync();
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
        _realtime.Stop();
        CurrentUser = null;
        _uploads.ResetStatus();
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
    public bool HasActiveTournament => Operations.HasActive;

    internal bool CanUpdate => !_disposed && !_updating && !_signingOut && !_sessionBusy && CurrentUser is not null &&
        !Operations.HasActive && !Operations.Busy;

    internal Task<CorleonMatch.Realtime.Contracts.Models.AgentRelease?> GetLatestReleaseAsync(CancellationToken token) =>
        _authentication.GetLatestReleaseAsync(token);

    internal Task<string> StageReleaseAsync(CorleonMatch.Realtime.Contracts.Models.AgentRelease release, CancellationToken token) =>
        PortableAgentUpdater.StageAsync(_authentication, release, token);

    internal bool TryBeginUpdate()
    {
        if (!CanUpdate) return false;
        _updating = true;
        return true;
    }

    internal void CancelUpdate() => _updating = false;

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

    private async Task RefreshDetailAsync(Guid id, bool open, bool snapshot = false)
    {
        if (_disposed || _signingOut || CurrentUser is not { } user || _detailBusy) return;
        _detailBusy = true;
        var revision = _navigationRevision;
        var root = Settings.StorageReady ? Settings.StoragePath : null;
        Status.IsLoading = open;
        try
        {
            if (open && _realtime.CanInvoke) await _realtime.SubscribeAsync(id, _lifetime.Token);
            var detail = open || snapshot ? await _authentication.GetTournamentAsync(id, _lifetime.Token)
                : await _realtime.GetTournamentAsync(id, _lifetime.Token);
            if (_disposed || _signingOut || CurrentUser?.Id != user.Id || revision != _navigationRevision) return;
            if (detail.Tournament.Id != id) throw new InvalidOperationException("Unexpected tournament response.");
            var fetchedAt = DateTimeOffset.UtcNow;
            Tournament.Load(detail, fetchedAt, false);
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
                        Tournament.Load(cached.Detail, cached.FetchedAt, true);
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

    public void Dispose() { _disposed = true; _telemetryTimer.Stop(); _realtime.Stop(); _lifetime.Cancel(); Operations.Dispose(); _authentication.Dispose(); _lifetime.Dispose(); }
}
