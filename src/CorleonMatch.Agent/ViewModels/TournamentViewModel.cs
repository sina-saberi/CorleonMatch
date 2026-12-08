namespace CorleonMatch.Agent.ViewModels;

public sealed class TournamentViewModel : ViewModelBase
{
    private string _status = "No tournament selected";

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
