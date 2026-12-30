using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.Matches.Administration;

internal static class AnalysisVisibility
{
    internal static async Task RequireVisibleMapAsync(Guid mapId, IRepository<MapMatch> maps,
        IRepository<Tournament> tournaments, CancellationToken token)
    {
        var map = await maps.FindAsync([mapId], token) ?? throw new KeyNotFoundException();
        if (await tournaments.CountAsync(t => t.Id == map.TournamentId && !t.IsArchived, token) == 0)
            throw new KeyNotFoundException();
    }
}
