using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Authentication;

namespace CorleonMatch.Infrastructure.Persistence;

public sealed class ArchivedSessionIds(ApplicationDbContext db) : IArchivedSessionIds
{
    public IQueryable<string> Query => db.Set<Tournament>().Where(t => t.IsArchived).Select(t => t.Id.ToString());
}
