using CorleonMatch.Agent.Commands;
using System.IO;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private string _language = AgentLocalization.Instance.Language;
    private string _gamePath = "";
    private string _storagePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch", "Data");

    public SettingsViewModel(Action goBack)
    {
        BackCommand = new RelayCommand(goBack);
        SaveCommand = new RelayCommand(goBack);
    }

    public RelayCommand BackCommand { get; }
    public RelayCommand SaveCommand { get; }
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
    public string GamePath { get => _gamePath; set => SetProperty(ref _gamePath, value); }
    public string StoragePath { get => _storagePath; set => SetProperty(ref _storagePath, value); }
}
