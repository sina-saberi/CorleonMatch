using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Handlers;

public static class GetAgentTournamentsHandler
{
    public static async Task<IReadOnlyList<AgentTournamentSummary>?> Handle(GetAgentTournamentsQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, CancellationToken cancellationToken)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !(user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create) || user.HasPermission(Permissions.Tournaments.ManageOwn) || user.CanManageAllAgentTournaments())) return null;
        var admin = AgentTournamentProjection.CanManageAll(user);
        var canView = user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create);
        var items = await tournaments.ListAsync(t => !t.IsArchived &&
            (t.Status == TournamentStatus.Upcoming || t.Status == TournamentStatus.Ongoing) &&
            (admin || t.HostUserId == user.Id || (canView && (t.Status == TournamentStatus.Ongoing || t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)))),
            t => t, q => q.OrderByDescending(t => t.Status == TournamentStatus.Ongoing)
                .ThenBy(t => t.ScheduledDate).ThenBy(t => t.ScheduledTime).ThenBy(t => t.Id), 0, 4, cancellationToken);
        return items.Select(t => AgentTournamentProjection.Summary(t, user)).ToArray();
    }
}
