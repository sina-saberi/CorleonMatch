using CorleonMatch.Agent.Commands;
using System.IO;
using CorleonMatch.Agent.Services;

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
    private string _storagePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch", "Data");

    public SettingsViewModel(Action goBack, AgentLog log)
    {
        _log = log;
        BackCommand = new RelayCommand(goBack);
        SaveCommand = new RelayCommand(() =>
        {
            Validate();
            if (!ValidInstallation) return;
            try
            {
                GameInstallation.Save(GamePath);
                _log.Success("Game installation settings saved.");
                RefreshIdentity();
                SaveFailed = false;
                RequiresInstallation = false;
                goBack();
            }
            catch (IOException) { SaveFailed = true; _log.Error("Could not save game installation path."); }
            catch (UnauthorizedAccessException) { SaveFailed = true; _log.Error("Access denied while saving game installation path."); }
            catch (InvalidOperationException) { Validate(); }
        }, () => ValidInstallation && !IsSearching);
        DetectCommand = new RelayCommand(async () => await DetectAsync(), () => !IsSearching);
    }

    public RelayCommand BackCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DetectCommand { get; }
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
        set { if (SetProperty(ref _gamePath, value)) { Validate(); RefreshIdentity(); } }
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
        if (IsSearching) return;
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
            IsSearching = false;
        }
    }

    public void RefreshIdentity()
    {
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
        return !IsSearching && ValidInstallation && !RequiresInstallation;
    }
    public string StoragePath { get => _storagePath; set => SetProperty(ref _storagePath, value); }
}
