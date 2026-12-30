using System.Text.Json;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Dashboard;

public sealed record GetDashboard;
public sealed record DashboardSummary(int TotalPlayers, int ActiveTournaments, double? PlayerReadiness,
    DashboardTournament? NextTournament, IReadOnlyList<DashboardMatch> RecentMatches);
public sealed record DashboardTournament(Guid Id, string Name, DateOnly ScheduledDate, TimeOnly ScheduledTime);
public sealed record DashboardMatch(Guid TournamentId, Guid TournamentMapId, string Map, int Alpha, int Bravo, string? PlayerTeam);

public static class GetDashboardHandler
{
    public static async Task<DashboardSummary> Handle(GetDashboard query, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IRepository<MatchPlayer> matchPlayers, IRepository<MapMatch> mapMatches, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var admin = user.HasPermission(Permissions.Tournaments.ManageAll);
        var totalPlayers = user.HasPermission(Permissions.Players.View) ? await players.CountAsync(p => true, token) : 0;
        if (!user.HasPermission(Permissions.Tournaments.View)) return new(totalPlayers, 0, null, null, []);
        var active = await tournaments.CountAsync(t => !t.IsArchived && t.Kind == SessionKind.Tournament && t.Status == TournamentStatus.Ongoing &&
            (admin || t.HostUserId == user.Id || t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)), token);
        var next = (await tournaments.ListAsync(t => t.Kind == SessionKind.Tournament && t.Status == TournamentStatus.Upcoming && !t.IsArchived,
            t => t, q => q.OrderBy(t => t.ScheduledDate).ThenBy(t => t.ScheduledTime), 0, 1, token)).FirstOrDefault();
        var recentTournaments = await tournaments.ListAsync(t => !t.IsArchived && t.Kind == SessionKind.Tournament && (admin || t.HostUserId == user.Id ||
            t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)),
            t => t, q => q.OrderByDescending(t => t.UpdatedDate).ThenByDescending(t => t.UpdatedTime), 0, 100, token);
        var ids = recentTournaments.Select(t => t.Id).ToArray();
        var recentRuns = await runs.ListAsync(r => ids.Contains(r.TournamentId), r => r,
            q => q.OrderByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime), 0, 8, token);
        var capturedMaps = await mapMatches.ListAsync(m => ids.Contains(m.TournamentId), m => m,
            q => q.OrderBy(m => m.Id), 0, 256, token);
        var roster = await matchPlayers.ListAsync(p => ids.Contains(p.TournamentId) && p.UserId == user.Id,
            p => p, q => q.OrderBy(p => p.Id), 0, 256, token);
        var recent = new List<DashboardMatch>();
        var seen = new HashSet<Guid>();
        foreach (var run in recentRuns)
        {
            var tournament = recentTournaments.Single(t => t.Id == run.TournamentId);
            var maps = tournament.Maps.OrderBy(m => m.Order).ToArray();
            StoredScore[] scores;
            try { scores = JsonSerializer.Deserialize<StoredScore[]>(run.ResultsJson) ?? []; }
            catch (JsonException) { continue; }
            foreach (var score in scores.OrderByDescending(s => s.MapIndex))
            {
                if (score.MapIndex < 0 || score.MapIndex >= maps.Length || score.Alpha < 0 || score.Bravo < 0 ||
                    score.Alpha + score.Bravo != tournament.Configuration.Rounds) continue;
                var map = maps[score.MapIndex];
                if (!seen.Add(map.Id)) continue;
                var member = roster.FirstOrDefault(p => p.TournamentId == tournament.Id &&
                    p.MapMatchId == capturedMaps.FirstOrDefault(m => m.TournamentMapId == map.Id)?.Id);
                var team = member is null ? null : tournament.Teams.Single(t => t.Id == member.TournamentTeamId).Side.ToString();
                recent.Add(new(tournament.Id, map.Id, map.MapName, score.Alpha, score.Bravo, team));
                if (recent.Count == 3) break;
            }
            if (recent.Count == 3) break;
        }
        return new(totalPlayers, active,
            next is null ? null : (double)next.Participants.Count(p => p.Status == ParticipantStatus.Ready) / next.Capacity,
            next is null ? null : new(next.Id, next.Name, next.ScheduledDate, next.ScheduledTime), user.HasPermission(Permissions.Reports.View) ? recent : []);
    }

    private sealed record StoredScore(int MapIndex, int Alpha, int Bravo);
}
