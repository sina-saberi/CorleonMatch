using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
namespace CorleonMatch.Application.Tournaments;
public static class GetTournamentCatalogHandler
{
    public static async Task<IReadOnlyList<TournamentCatalogItem>> Handle(GetTournamentCatalogQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!(user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create) || user.HasPermission(Permissions.Tournaments.ManageOwn) || user.CanManageAllAgentTournaments())) throw new UnauthorizedAccessException();
        var admin = user.CanManageAllAgentTournaments();
        var canView = user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create);
        return await tournaments.ListAsync(t => admin || t.HostUserId == user.Id || (canView && ((t.Status == TournamentStatus.Upcoming && !t.IsArchived) || t.Participants.Any(p => p.UserId == user.Id))),
            t => new TournamentCatalogItem(t.Id, t.Name, t.Status.ToString(), t.IsArchived, t.ScheduledDate, t.ScheduledTime,
                t.Capacity, t.Participants.Count(p => p.Status != ParticipantStatus.Withdrawn), t.Maps.OrderBy(m => m.Order).Select(m => m.MapName).ToArray()),
            q => q.OrderByDescending(t => t.CreatedDate).ThenByDescending(t => t.CreatedTime).ThenBy(t => t.Id), 0, 100, token);
    }
}
