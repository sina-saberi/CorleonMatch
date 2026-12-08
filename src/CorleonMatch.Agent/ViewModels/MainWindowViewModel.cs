using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private ViewModelBase _currentPage;

    public MainWindowViewModel()
    {
        Status = new StatusViewModel();
        Login = new LoginViewModel(_authentication, name =>
        {
            Status.ConnectionStatus = $"Connected as {name}";
            CurrentPage = Status;
        }, () =>
        {
            Status.ConnectionStatus = "Preview mode — not authenticated";
            CurrentPage = Status;
        });
        _currentPage = Login;
    }

    public LoginViewModel Login { get; }
    public StatusViewModel Status { get; }
    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }
    public void Dispose() => _authentication.Dispose();
}
