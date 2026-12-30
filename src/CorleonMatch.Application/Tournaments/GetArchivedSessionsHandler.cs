using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

public sealed record GetArchivedSessions(int Skip = 0);
public sealed record ArchivedSession(Guid Id, Guid Version, string Name, SessionKind Kind, string[] Maps);
public sealed record ArchivedSessionPage(IReadOnlyList<ArchivedSession> Items, int? NextSkip);

public static class GetArchivedSessionsHandler
{
    public static async Task<ArchivedSessionPage> Handle(GetArchivedSessions query, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || user.MustChangePassword || !user.Roles.Contains(SystemRoles.Administrator))
            throw new UnauthorizedAccessException();
        if (query.Skip < 0 || query.Skip > int.MaxValue - 25) throw new ArgumentOutOfRangeException(nameof(query.Skip));

        const int pageSize = 25;
        var rows = await tournaments.ListAsync(t => t.IsArchived,
            t => new ArchivedSession(t.Id, t.Version, t.Name, t.Kind, t.Maps.OrderBy(m => m.Order).Select(m => m.MapName).ToArray()),
            q => q.OrderByDescending(t => t.UpdatedDate).ThenByDescending(t => t.UpdatedTime).ThenBy(t => t.Id),
            query.Skip, pageSize + 1, token);
        return new(rows.Take(pageSize).ToArray(), rows.Count > pageSize ? query.Skip + pageSize : null);
    }
}
