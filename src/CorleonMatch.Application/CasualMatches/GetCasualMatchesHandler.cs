using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.CasualMatches;

public static class GetCasualMatchesHandler
{
    public static async Task<IReadOnlyList<CasualMatchItem>> Handle(GetCasualMatchesQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var all = user.CanViewAllTournaments();
        if (!all && !user.CanViewOwnTournaments()) throw new UnauthorizedAccessException();
        return await tournaments.ListAsync(t => t.Kind != SessionKind.Tournament && !t.IsArchived &&
                (all || t.HostUserId == user.Id ||
                    t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)),
            t => new CasualMatchItem(t.Id, t.Name, t.Kind, t.Maps.Select(m => m.MapName).First(), t.Status.ToString()),
            q => q.OrderByDescending(t => t.Status == TournamentStatus.Ongoing)
                .ThenByDescending(t => t.CreatedDate).ThenByDescending(t => t.CreatedTime).ThenBy(t => t.Id),
            0, 100, token);
    }
}
