namespace CorleonMatch.Agent.ViewModels;

public sealed class StatusViewModel : ViewModelBase
{
    private string _connectionStatus = "Disconnected";

    public string ConnectionStatus
    {
        get => _connectionStatus;
        set => SetProperty(ref _connectionStatus, value);
    }
}
