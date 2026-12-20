namespace CorleonMatch.Application.Tournaments;

public interface ITournamentChangeNotification
{
    Task ChangedAsync(Guid tournamentId, bool operational = false, bool catalog = true);
}
