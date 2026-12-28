using CorleonMatch.Agent.Commands;
using System.IO;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.GameServer;
using CorleonMatch.Agent.Localization;
using CorleonMatch.Agent.Persistence;

namespace CorleonMatch.Agent.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly AgentLog _log;
    private string? _lastIdentityObservation;
    private string _language = AgentLocalization.Instance.Language;
    private string _gamePath = "";
    private bool _validInstallation;
    private bool _requiresInstallation;
    private bool _saveFailed;
    private bool _isSearching;
    private bool _searchFailed;
    private GameIdentity? _gameIdentity;
    public GameIdentity? GameIdentity { get => _gameIdentity; private set => SetProperty(ref _gameIdentity, value); }
    private string _storagePath = LocalStorage.DefaultPath;
    private string _storageError = "";
    private bool _storageReady;
    private bool _isSaving;
    private bool _storageChecked;
    private string? _checkedStoragePath;
    private string? _checkedGamePath;
    public string StorageError { get => _storageError; private set => SetProperty(ref _storageError, value); }
    public bool StorageReady { get => _storageReady; private set => SetProperty(ref _storageReady, value); }
    public bool IsSaving { get => _isSaving; private set { if (SetProperty(ref _isSaving, value)) { SaveCommand.NotifyCanExecuteChanged(); DetectCommand.NotifyCanExecuteChanged(); } } }

    public SettingsViewModel(Action goBack, AgentLog log)
    {
        _log = log;
        goBackAfterSave = goBack;
        BackCommand = new RelayCommand(goBack);
        SaveCommand = new RelayCommand(async () => await SaveAsync(), () => ValidInstallation && !IsSearching && !IsSaving && LocalStorage.Normalize(StoragePath) is not null);
        DetectCommand = new RelayCommand(async () => await DetectAsync(), () => !IsSearching && !IsSaving);
        try { _storagePath = LocalStorage.Load(); }
        catch (IOException) { _log.Warning("Saved data folder could not be read; using the default."); }
        catch (UnauthorizedAccessException) { _log.Warning("Saved data folder could not be read; using the default."); }
        _log.Info("Local configuration loaded.");
    }

    public RelayCommand BackCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DetectCommand { get; }
    public event Action? Saved;
    public IReadOnlyList<string> Languages { get; } = ["English", "Persian"];
    public string Language
    {
        get => _language;
        set
        {
            if (value is not ("English" or "Persian") || !SetProperty(ref _language, value)) return;
            AgentLocalization.Instance.Apply(value);
            _log.Info($"Interface language changed to {value}.");
        }
    }
    public string GamePath
    {
        get => _gamePath;
        set { if (SetProperty(ref _gamePath, value)) { Validate(); RefreshIdentity(); InvalidateStorageIfChanged(); } }
    }

    public bool ValidInstallation { get => _validInstallation; private set => SetProperty(ref _validInstallation, value); }
    public bool RequiresInstallation { get => _requiresInstallation; private set => SetProperty(ref _requiresInstallation, value); }
    public bool SaveFailed { get => _saveFailed; private set => SetProperty(ref _saveFailed, value); }

    public bool IsSearching
    {
        get => _isSearching;
        private set
        {
            if (!SetProperty(ref _isSearching, value)) return;
            DetectCommand.NotifyCanExecuteChanged();
            SaveCommand.NotifyCanExecuteChanged();
        }
    }
    public bool SearchFailed { get => _searchFailed; private set => SetProperty(ref _searchFailed, value); }

    public async Task DetectAsync()
    {
        if (IsSearching || IsSaving) return;
        IsSearching = true;
        _log.Info("Searching for Counter-Strike: Source installation.");
        SearchFailed = false;
        SaveFailed = false;
        try
        {
            // Allow at least one visible rotation, even when the saved path resolves instantly.
            var discovery = Task.Run(GameInstallation.Discover);
            await Task.WhenAll(discovery, Task.Delay(1000));
            var path = await discovery;
            if (path is not null)
            {
                GamePath = path;
                _log.Success($"Game installation found: {path}");
                try { GameInstallation.Save(path); _log.Success("Game installation path saved."); }
                catch (IOException) { SaveFailed = true; _log.Error("Could not save detected installation path."); }
                catch (UnauthorizedAccessException) { SaveFailed = true; _log.Error("Access denied while saving game installation path."); }
                catch (InvalidOperationException) { }
            }
            else _log.Warning("No valid game installation found; manual setup may be required.");
        }
        catch (IOException) { SearchFailed = true; _log.Warning("Installation search could not complete due to a file access error."); }
        catch (UnauthorizedAccessException) { SearchFailed = true; _log.Warning("Installation search encountered an access restriction."); }
        catch (System.Security.SecurityException) { SearchFailed = true; _log.Warning("Installation search encountered a security restriction."); }
        finally
        {
            Validate();
            RefreshIdentity();
            if (!_storageChecked || !StorageMatchesCheck()) await CheckStorageAsync();
            await ProvisionDependenciesAsync();
            IsSearching = false;
        }
    }

    public void RefreshIdentity()
    {
        if (ValidInstallation && GameIdentityReader.HasLocalDedicatedServer()) return;
        GameIdentity = ValidInstallation ? GameIdentityReader.Read(GamePath) : null;
        if (!ValidInstallation)
        {
            _lastIdentityObservation = null;
            return;
        }
        var observation = $"{GameInstallation.Normalize(GamePath)}|{GameIdentity?.SteamId64 ?? "missing"}";
        if (string.Equals(_lastIdentityObservation, observation, StringComparison.OrdinalIgnoreCase)) return;
        _lastIdentityObservation = observation;
        if (GameIdentity is { } identity)
            _log.Success($"Game identity detected: {identity.SteamId64} (local client log).");
        else
            _log.Warning("Game identity unavailable in local client logs. Continuing without it.");
    }

    public void Validate()
    {
        ValidInstallation = GameInstallation.IsValid(GamePath);
        if (!ValidInstallation) RequiresInstallation = true;
        SaveCommand.NotifyCanExecuteChanged();
    }

    public bool CanLeave()
    {
        Validate();
        return !IsSearching && !IsSaving && ValidInstallation && !RequiresInstallation && StorageReady && StorageMatchesCheck();
    }
    public string StoragePath
    {
        get => _storagePath;
        set
        {
            if (!SetProperty(ref _storagePath, value)) return;
            InvalidateStorageIfChanged();
            SaveCommand.NotifyCanExecuteChanged();
        }
    }

    private bool StorageMatchesCheck() =>
        string.Equals(_checkedStoragePath, LocalStorage.Normalize(StoragePath), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(_checkedGamePath, GameInstallation.Normalize(GamePath), StringComparison.OrdinalIgnoreCase);

    private void InvalidateStorageIfChanged()
    {
        if (StorageMatchesCheck()) return;
        StorageReady = false;
        StorageError = "";
    }

    private async Task<StorageCheck> CheckStorageAsync()
    {
        var path = StoragePath;
        var game = GamePath;
        var result = await Task.Run(() => LocalStorage.Check(path, game));
        _storageChecked = true;
        _checkedStoragePath = LocalStorage.Normalize(path);
        _checkedGamePath = GameInstallation.Normalize(game);
        StorageReady = result.IsValid && StorageMatchesCheck();
        StorageError = result.Error ?? "";
        if (result.IsValid)
        {
            _log.Success($"Local data folder verified: {result.Path}");
            if (result.AvailableBytes is { } bytes)
                _log.Info($"Available data storage: {bytes / 1073741824d:F1} GiB.");
            else _log.Warning("Available disk space could not be determined.");
        }
        else _log.Warning(result.Error ?? "Local data folder unavailable.");
        return result;
    }

    public Func<bool>? OperationalLock { get; set; }
    private async Task ProvisionDependenciesAsync()
    {
        if (!ValidInstallation || !StorageReady || OperationalLock?.Invoke() == true) return;
        try { await ServerDependencyBundle.EnsureAsync(GamePath, StoragePath, _log.Info, CancellationToken.None); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Initialization must still permit recovery of an existing server.
            // Startup enforces provisioning again before installing the match plugin.
            _log.Warning("Server dependencies will be retried before the next server startup: " + error.Message);
        }
    }
    private async Task SaveAsync()
    {
        if(OperationalLock?.Invoke()==true) { _log.Warning("Stop the active tournament before changing installation or storage settings.");return; }
        if (IsSaving || IsSearching) return;
        Validate();
        if (!ValidInstallation) return;
        IsSaving = true;
        SaveFailed = false;
        var saved = false;
        try
        {
            var storage = await CheckStorageAsync();
            if (!storage.IsValid || !StorageReady) return;
            await ServerDependencyBundle.EnsureAsync(GamePath, StoragePath, _log.Info, CancellationToken.None);
            GameInstallation.Save(GamePath);
            LocalStorage.Save(storage.Path!);
            _log.Success("Game and local data folder settings saved.");
            RefreshIdentity();
            RequiresInstallation = false;
            saved = true;
        }
        catch (IOException error) { SaveFailed = true; _log.Error("Could not save settings or provision server dependencies: " + error.Message); }
        catch (UnauthorizedAccessException error) { SaveFailed = true; _log.Error("Access denied while saving settings or provisioning server dependencies: " + error.Message); }
        catch (InvalidOperationException error) { SaveFailed = true; _log.Error("Configuration save blocked: " + error.Message); Validate(); }
        finally { IsSaving = false; }
        if (saved)
        {
            Saved?.Invoke();
            goBackAfterSave();
        }
    }

    private readonly Action goBackAfterSave;
}
