namespace CorleonMatch.Agent.ViewModels;

public sealed class LoginViewModel : ViewModelBase
{
    private string _serverEndpoint = "";
    private string _userName = "";

    public string ServerEndpoint
    {
        get => _serverEndpoint;
        set => SetProperty(ref _serverEndpoint, value);
    }

    public string UserName
    {
        get => _userName;
        set => SetProperty(ref _userName, value);
    }
}
