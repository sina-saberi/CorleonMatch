using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Domain.Tournaments.Entities;

public sealed class TournamentTeam
{
    private TournamentTeam() { }
    internal TournamentTeam(Guid tournamentId, TeamSide side)
    {
        Id = Guid.NewGuid(); TournamentId = tournamentId; Side = side;
    }
    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public TeamSide Side { get; private set; }
}
