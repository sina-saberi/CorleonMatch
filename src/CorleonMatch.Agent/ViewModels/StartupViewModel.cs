using CorleonMatch.Agent.Commands;

namespace CorleonMatch.Agent.ViewModels;

public sealed class StartupViewModel : ViewModelBase
{
    private bool _isFailed;
    public StartupViewModel(Func<Task> retry)
    {
        RetryCommand = new RelayCommand(async () => await retry(), () => IsFailed);
    }

    public RelayCommand RetryCommand { get; }
    public bool IsFailed
    {
        get => _isFailed;
        set
        {
            if (SetProperty(ref _isFailed, value)) RetryCommand.NotifyCanExecuteChanged();
        }
    }
}
