using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Matches.Replays;

public static class GetTournamentReplaysHandler
{
    public static async Task<TournamentReplayCatalog> Handle(GetTournamentReplaysQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<MapMatch> maps,
        IRepository<MatchCapture> captures, IRepository<MatchArtifact> artifacts, IRepository<MatchPlayer> players,
        CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([query.TournamentId], token) ?? throw new KeyNotFoundException();
        if (tournament.IsArchived || tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (!user.CanViewTournament(tournament.HostUserId)) throw new UnauthorizedAccessException();
        var mapRows = await maps.ListAsync(x => x.TournamentId == tournament.Id, x => x,
            q => q.OrderBy(x => x.Id), 0, 256, token);
        var mapIds = mapRows.Select(x => x.Id).ToArray();
        var captureRows = await captures.ListAsync(x => mapIds.Contains(x.MapMatchId), x => x,
            q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenByDescending(x => x.Id), 0, 256, token);
        var captureIds = captureRows.Select(x => x.Id).ToArray();
        var demos = await artifacts.ListAsync(x => captureIds.Contains(x.MatchCaptureId) && x.Role == MatchArtifactRole.Demo,
            x => x, q => q.OrderBy(x => x.Id), 0, 256, token);
        var frozenPlayers = await players.ListAsync(x => x.TournamentId == tournament.Id, x => x,
            q => q.OrderBy(x => x.Id), 0, 16384, token);
        var teams = tournament.Teams.ToDictionary(x => x.Id, x => x.Side.ToString());
        var roster = frozenPlayers.Select(x => new ReplayRosterPlayer(mapRows.Single(map => map.Id == x.MapMatchId).TournamentMapId,
            x.UserId, x.DisplayName, x.SteamId64, x.IsBot,
            teams.GetValueOrDefault(x.TournamentTeamId, "Unknown"))).Distinct().ToArray();
        var replays = captureRows.SelectMany(capture => demos.Where(demo => demo.MatchCaptureId == capture.Id).Select(demo =>
        {
            var map = mapRows.Single(x => x.Id == capture.MapMatchId);
            var configuredMap = tournament.Maps.Single(x => x.Id == map.TournamentMapId);
            return new TournamentReplay(capture.Id, map.TournamentMapId, map.MapName, configuredMap.Order - 1,
                demo.Bytes, demo.Sha256, capture.CreatedDate, capture.CreatedTime);
        })).ToArray();
        return new(tournament.Id, tournament.Name, replays, roster);
    }
}
