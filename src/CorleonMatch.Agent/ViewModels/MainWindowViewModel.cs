using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly AuthenticationClient _authentication = new();
    private ViewModelBase _currentPage;

    public MainWindowViewModel()
    {
        Login = new LoginViewModel(_authentication, OnSignedIn, ShowPreview);
        Status = new StatusViewModel(OpenTournament, ShowLogin);
        Tournament = new TournamentViewModel(ShowStatus);
        _currentPage = Login;
    }

    public LoginViewModel Login { get; }
    public StatusViewModel Status { get; }
    public TournamentViewModel Tournament { get; }
    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    private void OnSignedIn(string name)
    {
        Status.ConnectionStatus = $"Connected as {name}";
        ShowStatus();
    }

    private void ShowPreview()
    {
        Status.ConnectionStatus = "Preview mode - not authenticated";
        ShowStatus();
    }

    private void ShowStatus() => CurrentPage = Status;
    private void ShowLogin() => CurrentPage = Login;

    private void OpenTournament(TournamentPreview selected)
    {
        Tournament.Status = selected.Name;
        CurrentPage = Tournament;
    }

    public void Dispose() => _authentication.Dispose();
}
