using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.Matches.Administration;

public static class GetMatchAnalysesHandler
{
    public static async Task<IReadOnlyList<AnalysisSummary>> Handle(GetMatchAnalyses query,
        IAuthenticationService authentication, IRepository<MapMatch> maps,
        IRepository<MatchAnalysisRevision> revisions, IRepository<Tournament> tournaments, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        if (query.Skip < 0) throw new ArgumentException("Invalid offset.");
        await AnalysisVisibility.RequireVisibleMapAsync(query.MapMatchId, maps, tournaments, token);
        return await revisions.ListAsync(x => x.MapMatchId == query.MapMatchId,
            x => new AnalysisSummary(x.Id, x.MapMatchId, x.Version, x.Status.ToString(), "Draft", x.Status == CorleonMatch.Domain.Matches.Enums.AnalysisStatus.Failed ? "AnalysisFailed" : "None",
                x.ExtractorVersion, x.PolicyVersion, x.AttemptCount, x.CreatedDate, x.CreatedTime),
            q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenBy(x => x.Id),
            query.Skip, 50, token);
    }
}
