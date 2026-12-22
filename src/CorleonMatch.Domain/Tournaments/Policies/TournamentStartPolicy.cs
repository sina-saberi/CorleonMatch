using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Domain.Tournaments.Policies;

public sealed class TournamentRosterNotReadyException() :
    InvalidOperationException("All active participants must be ready and assigned, with players on both teams.");

public static class TournamentStartPolicy
{
    public static void DemandReady(Tournament tournament)
    {
        var ready = tournament.Participants.Where(p => p.Status == ParticipantStatus.Ready).Select(p => p.Id).ToHashSet();
        var active = tournament.Participants.Count(p => p.Status != ParticipantStatus.Withdrawn);
        if (ready.Count != active || ready.Count < 2 ||
            !ready.SetEquals(tournament.TeamMembers.Select(m => m.ParticipantId)) ||
            tournament.Teams.Any(t => !tournament.TeamMembers.Any(m => m.TeamId == t.Id)))
            throw new TournamentRosterNotReadyException();
    }
}
