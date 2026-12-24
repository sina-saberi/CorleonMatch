using CorleonMatch.Agent.Commands;
using CorleonMatch.Agent.Diagnostics;
using System.Collections.ObjectModel;

namespace CorleonMatch.Agent.ViewModels;

public sealed class LogsViewModel : ViewModelBase
{
    public LogsViewModel(AgentLog log, Action goBack)
    {
        Entries = log.Entries;
        BackCommand = new RelayCommand(goBack);
        ClearCommand = new RelayCommand(log.Clear);
    }

    public RelayCommand BackCommand { get; }
    public RelayCommand ClearCommand { get; }
    public ReadOnlyObservableCollection<AgentLogEntry> Entries { get; }
}
