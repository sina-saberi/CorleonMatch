using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Domain.Tournaments.Entities;

public sealed class TournamentParticipant
{
    private TournamentParticipant() { }
    internal TournamentParticipant(Guid tournamentId, string userId)
    {
        Id = Guid.NewGuid(); TournamentId = tournamentId; UserId = userId;
        Status = ParticipantStatus.Registered;
    }
    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public string UserId { get; private set; } = null!;
    public ParticipantStatus Status { get; private set; }
    internal void SetStatus(ParticipantStatus status) => Status = status;
}
