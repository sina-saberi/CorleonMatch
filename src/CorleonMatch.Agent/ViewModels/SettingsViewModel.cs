using CorleonMatch.Agent.Commands;
using System.IO;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private string _language = AgentLocalization.Instance.Language;
    private string _gamePath = "";
    private bool _validInstallation;
    private bool _requiresInstallation;
    private bool _saveFailed;
    private bool _isSearching;
    private bool _searchFailed;
    private string _storagePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch", "Data");

    public SettingsViewModel(Action goBack)
    {
        BackCommand = new RelayCommand(goBack);
        SaveCommand = new RelayCommand(() =>
        {
            Validate();
            if (!ValidInstallation) return;
            try
            {
                GameInstallation.Save(GamePath);
                SaveFailed = false;
                RequiresInstallation = false;
                goBack();
            }
            catch (IOException) { SaveFailed = true; }
            catch (UnauthorizedAccessException) { SaveFailed = true; }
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
        }
    }
    public string GamePath
    {
        get => _gamePath;
        set { if (SetProperty(ref _gamePath, value)) Validate(); }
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
                try { GameInstallation.Save(path); }
                catch (IOException) { SaveFailed = true; }
                catch (UnauthorizedAccessException) { SaveFailed = true; }
                catch (InvalidOperationException) { }
            }
        }
        catch (IOException) { SearchFailed = true; }
        catch (UnauthorizedAccessException) { SearchFailed = true; }
        catch (System.Security.SecurityException) { SearchFailed = true; }
        finally
        {
            Validate();
            IsSearching = false;
        }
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
