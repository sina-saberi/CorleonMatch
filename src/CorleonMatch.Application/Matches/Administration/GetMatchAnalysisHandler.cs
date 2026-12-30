using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.Matches.Administration;

public static class GetMatchAnalysisHandler
{
    public static async Task<AnalysisDetails> Handle(GetMatchAnalysis query, IAuthenticationService authentication,
        IRepository<MapMatch> maps, IRepository<Tournament> tournaments,
        IRepository<MatchAnalysisRevision> revisions, IRepository<MatchPlayer> players,
        IRepository<MatchPlayerResult> results, IRepository<MatchRound> rounds, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        await AnalysisVisibility.RequireVisibleMapAsync(query.MapMatchId, maps, tournaments, token);
        var revision = await revisions.FindAsync([query.RevisionId], token) ?? throw new KeyNotFoundException();
        if (revision.MapMatchId != query.MapMatchId) throw new KeyNotFoundException();
        var roster = await players.ListAsync(x => x.MapMatchId == query.MapMatchId, x => x,
            q => q.OrderBy(x => x.Id), 0, 64, token);
        var stats = await results.ListAsync(x => x.AnalysisRevisionId == query.RevisionId, x => x,
            q => q.OrderBy(x => x.MatchPlayerId), 0, 64, token);
        var roundRows = await rounds.ListAsync(x => x.AnalysisRevisionId == query.RevisionId,
            x => new AnalysisRound(x.Sequence, x.Eligible, x.Winner == null ? null : x.Winner.ToString(),
                x.CounterTerroristTeam == null ? null : x.CounterTerroristTeam.ToString()),
            q => q.OrderBy(x => x.Sequence), 0, 256, token);
        var byPlayer = stats.ToDictionary(x => x.MatchPlayerId);
        return new(new(revision.Id, revision.MapMatchId, revision.Version, revision.Status.ToString(), "Draft", revision.Status == CorleonMatch.Domain.Matches.Enums.AnalysisStatus.Failed ? "AnalysisFailed" : "None",
            revision.ExtractorVersion, revision.PolicyVersion, revision.AttemptCount, revision.CreatedDate, revision.CreatedTime),
            roundRows.Count > 0 && roundRows.All(x => x.Eligible) ? roundRows.Count(x => x.Winner == "Alpha") : null,
            roundRows.Count > 0 && roundRows.All(x => x.Eligible) ? roundRows.Count(x => x.Winner == "Bravo") : null,
            roundRows, roster.Select(p => {
                byPlayer.TryGetValue(p.Id, out var r);
                return new AnalysisPlayer(p.Id, p.DisplayName, p.IsBot, r?.EligibleRounds, r?.Kills, r?.Deaths,
                    r?.Assists, r?.Headshots, r?.EffectiveEnemyDamage, r?.EligibleShots, r?.EnemyHitShots,
                    r?.CoverageJson ?? "{}");
            }).ToArray());
    }
}
