using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Matches.Results;

public sealed record GetHistoricalResults(int Skip = 0);
public sealed record HistoricalResultPage(IReadOnlyList<HistoricalMapResult> Matches, int? NextSkip);
public sealed record HistoricalMapResult(Guid TournamentId, string TournamentName,
    DateOnly? EvidenceReceivedDate, TimeOnly? EvidenceReceivedTime, TournamentMapResult Result,
    bool TournamentCompleted, string? TournamentWinner);

public static class GetHistoricalResultsHandler
{
    public static async Task<HistoricalResultPage> Handle(GetHistoricalResults query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IRepository<MapMatch> matches, IRepository<MatchAnalysisRevision> revisions, IRepository<MatchPlayer> players,
        IRepository<MatchPlayerResult> results, IRepository<MatchRound> rounds, IRepository<MatchCapture> captures,
        IMatchExtraction extraction, CancellationToken token)
    {
        if (query.Skip < 0) throw new ArgumentOutOfRangeException(nameof(query.Skip));
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!user.HasPermission(Permissions.Reports.View)) throw new UnauthorizedAccessException();
        var canViewAll = user.CanViewAllTournaments();
        if (!canViewAll && !user.CanViewOwnTournaments()) throw new UnauthorizedAccessException();
        const int pageSize = 20;
        var page = await tournaments.ListAsync(t => t.Kind == SessionKind.Tournament && (canViewAll || t.HostUserId == user.Id),
            t => new { t.Id, t.Name, t.Status }, q => q.OrderBy(t => t.Id), query.Skip, pageSize + 1, token);
        var output = new List<HistoricalMapResult>();
        foreach (var tournament in page.Take(pageSize))
        {
            // Share visibility, roster, score and revision semantics with tournament reports.
            // A pending/failed reprocess cannot erase the last successful draft revision.
            var report = await GetTournamentResultsHandler.Handle(new(tournament.Id, Historical: true), authentication,
                tournaments, runs, matches, revisions, players, results, rounds, extraction, token);
            var completed = tournament.Status == TournamentStatus.Completed && report.Maps.Count > 0 &&
                report.Maps.All(m => m.Completed && m.AlphaScore != null && m.BravoScore != null);
            string? winner = null;
            if (completed)
            {
                var alphaWins = report.Maps.Count(m => m.AlphaScore > m.BravoScore);
                var bravoWins = report.Maps.Count(m => m.BravoScore > m.AlphaScore);
                winner = alphaWins == bravoWins ? "Draw" : alphaWins > bravoWins ? "Alpha" : "Bravo";
            }
            foreach (var map in report.Maps.Where(m => m.Completed && m.MapMatchId != null))
            {
                var capture = (await captures.ListAsync(c => c.MapMatchId == map.MapMatchId, c => c,
                    q => q.OrderBy(c => c.CreatedDate).ThenBy(c => c.CreatedTime).ThenBy(c => c.Id), 0, 1, token)).FirstOrDefault();
                output.Add(new(tournament.Id, tournament.Name, capture?.CreatedDate, capture?.CreatedTime, map, completed, winner));
            }
        }
        return new(output, page.Count > pageSize ? checked(query.Skip + pageSize) : null);
    }
}
