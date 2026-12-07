namespace CorleonMatch.Domain.Tournaments.Entities;

public sealed class TournamentTeamMember
{
    private TournamentTeamMember() { }
    internal TournamentTeamMember(Guid tournamentId, Guid teamId, Guid participantId)
    {
        TournamentId = tournamentId; TeamId = teamId; ParticipantId = participantId;
    }
    public Guid TournamentId { get; private set; }
    public Guid ParticipantId { get; private set; }
    public Guid TeamId { get; private set; }
    internal void Assign(Guid teamId) => TeamId = teamId;
}
