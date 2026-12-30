using System.Text.Json;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
namespace CorleonMatch.Application.Tournaments;
public static class GetTournamentCatalogHandler
{
    public static async Task<IReadOnlyList<TournamentCatalogItem>> Handle(GetTournamentCatalogQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var canViewAll = user.CanViewAllTournaments();
        if (!canViewAll && !user.CanViewOwnTournaments()) throw new UnauthorizedAccessException();
        var catalog = await tournaments.ListAsync(t => !t.IsArchived && t.Kind == SessionKind.Tournament && (canViewAll || t.HostUserId == user.Id),
            t => new { Item = new TournamentCatalogItem(t.Id, t.Name, t.Status.ToString(), t.IsArchived, t.ScheduledDate, t.ScheduledTime,
                t.Capacity, t.Participants.Count(p => p.Status != ParticipantStatus.Withdrawn), t.Maps.OrderBy(m => m.Order).Select(m => m.MapName).ToArray(),
                0, false, null), t.Configuration.Rounds },
            q => q.OrderByDescending(t => t.CreatedDate).ThenByDescending(t => t.CreatedTime).ThenBy(t => t.Id), 0, 100, token);
        if (catalog.Count == 0) return [];

        var ids = catalog.Select(t => t.Item.Id).ToArray();
        // Select one run per visible tournament in SQL, rather than loading run history or full reports.
        var latestRuns = await runs.ListAsync(r => ids.Contains(r.TournamentId), r => r,
            q => q.Where(r => r.Id == q.Where(candidate => candidate.TournamentId == r.TournamentId)
                .OrderByDescending(candidate => candidate.ActiveSlot != null)
                .ThenByDescending(candidate => candidate.UpdatedDate).ThenByDescending(candidate => candidate.UpdatedTime)
                .ThenByDescending(candidate => candidate.Id).Select(candidate => candidate.Id).First())
                .OrderBy(r => r.TournamentId), 0, ids.Length, token);
        var byTournament = latestRuns.ToDictionary(r => r.TournamentId);
        return catalog.Select(row =>
        {
            if (!byTournament.TryGetValue(row.Item.Id, out var run)) return row.Item;
            StoredMapScore[] scores;
            try { scores = JsonSerializer.Deserialize<StoredMapScore[]>(run.ResultsJson) ?? []; }
            catch (JsonException) { return row.Item; }
            var completed = scores.Where(s => s is not null && s.MapIndex >= 0 && s.MapIndex < row.Item.Maps.Length &&
                s.Alpha >= 0 && s.Bravo >= 0 && (long)s.Alpha + s.Bravo == row.Rounds)
                .GroupBy(s => s.MapIndex).Where(g => g.Count() == 1).Select(g => g.Single()).ToArray();
            string? winner = null;
            if (row.Item.Maps.Length > 0 && completed.Length == row.Item.Maps.Length)
            {
                var alpha = completed.Sum(s => (long)s.Alpha);
                var bravo = completed.Sum(s => (long)s.Bravo);
                winner = alpha == bravo ? "Draw" : alpha > bravo ? "Alpha" : "Bravo";
            }
            return row.Item with { CompletedMatches = completed.Length, MapProgressAvailable = true, Winner = winner };
        }).ToArray();
    }

    private sealed record StoredMapScore(int MapIndex, int Alpha, int Bravo);
}
