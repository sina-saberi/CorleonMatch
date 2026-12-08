using CorleonMatch.Agent.Commands;

namespace CorleonMatch.Agent.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private ViewModelBase _currentPage;

    public MainWindowViewModel()
    {
        Login = new LoginViewModel();
        Status = new StatusViewModel();
        Tournament = new TournamentViewModel();
        _currentPage = Login;
        ShowLoginCommand = new RelayCommand(() => CurrentPage = Login);
        ShowStatusCommand = new RelayCommand(() => CurrentPage = Status);
        ShowTournamentCommand = new RelayCommand(() => CurrentPage = Tournament);
    }

    public LoginViewModel Login { get; }
    public StatusViewModel Status { get; }
    public TournamentViewModel Tournament { get; }
    public RelayCommand ShowLoginCommand { get; }
    public RelayCommand ShowStatusCommand { get; }
    public RelayCommand ShowTournamentCommand { get; }
    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }
}
