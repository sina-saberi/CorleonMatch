using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.Policies;

namespace CorleonMatch.Application.Agent.Handlers;

internal static class AgentTournamentProjection
{
    public static bool IsAdministrator(AuthenticatedUser user) => user.Roles.Contains(SystemRoles.Administrator);
    public static AgentTournamentSummary Summary(Tournament t, AuthenticatedUser user)
    {
        var participant = t.Participants.SingleOrDefault(p => p.UserId == user.Id && p.Status == ParticipantStatus.Ready);
        var assignment = participant is null ? null : t.TeamMembers.SingleOrDefault(m => m.ParticipantId == participant.Id);
        var team = assignment is null ? null : t.Teams.SingleOrDefault(x => x.Id == assignment.TeamId)?.Side.ToString();
        return new(t.Id, t.Version, t.Name, t.Status.ToString(), t.ScheduledDate, t.ScheduledTime,
            user.HasPermission(Permissions.Tournaments.ManageOwn) && TournamentAccess.CanManage(user.Id, t.HostUserId, IsAdministrator(user)),
            t.Status == TournamentStatus.Ongoing, team);
    }
}
