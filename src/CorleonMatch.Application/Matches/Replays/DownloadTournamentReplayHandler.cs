using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Matches.Replays;

public static class DownloadTournamentReplayHandler
{
    public static async Task<TournamentReplayDownloadResult> Handle(DownloadTournamentReplayQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<MapMatch> maps,
        IRepository<MatchCapture> captures, IRepository<MatchArtifact> artifacts, ITournamentReplayStorage storage,
        CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([query.TournamentId], token) ?? throw new KeyNotFoundException();
        if (tournament.IsArchived || tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (!user.CanViewTournament(tournament.HostUserId)) throw new UnauthorizedAccessException();
        var capture = await captures.FindAsync([query.CaptureId], token) ?? throw new KeyNotFoundException();
        var map = await maps.FindAsync([capture.MapMatchId], token);
        if (map?.TournamentId != tournament.Id) throw new KeyNotFoundException();
        var demo = (await artifacts.ListAsync(x => x.MatchCaptureId == capture.Id && x.Role == MatchArtifactRole.Demo,
            x => x, q => q.OrderBy(x => x.Ordinal), 0, 2, token)).SingleOrDefault() ?? throw new KeyNotFoundException();
        var requested = query.ExpectedSha256 is null || query.ExpectedSha256 == demo.Sha256 ? query.Range : null;
        var range = requested?.Resolve(demo.Bytes);
        if (requested is not null && range is null)
            return new(null, demo.Bytes, demo.Sha256, RangeUnsatisfiable: true);
        return new(await storage.OpenAsync(demo.ObjectKey, token, range), demo.Bytes, demo.Sha256, range);
    }
}
