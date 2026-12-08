using CorleonMatch.Agent.Commands;

namespace CorleonMatch.Agent.ViewModels;

public sealed class TournamentViewModel(Action goBack) : ViewModelBase
{
    private string _status = "No tournament selected";
    public RelayCommand BackCommand { get; } = new(goBack);

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
