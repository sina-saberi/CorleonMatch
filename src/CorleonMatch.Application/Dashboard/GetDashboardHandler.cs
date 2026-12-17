using System.Text.Json;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Dashboard;

public sealed record GetDashboard;
public sealed record DashboardSummary(int TotalPlayers, int ActiveTournaments, double? PlayerReadiness,
    DashboardTournament? NextTournament, IReadOnlyList<DashboardMatch> RecentMatches);
public sealed record DashboardTournament(Guid Id, string Name, DateOnly ScheduledDate, TimeOnly ScheduledTime);
public sealed record DashboardMatch(Guid TournamentId, string Map, int Alpha, int Bravo);

public static class GetDashboardHandler
{
    public static async Task<DashboardSummary> Handle(GetDashboard query, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var admin = user.Roles.Contains(SystemRoles.Administrator);
        var active = await tournaments.CountAsync(t => t.Status == TournamentStatus.Ongoing &&
            (admin || t.HostUserId == user.Id || t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)), token);
        var next = (await tournaments.ListAsync(t => t.Status == TournamentStatus.Upcoming && !t.IsArchived,
            t => t, q => q.OrderBy(t => t.ScheduledDate).ThenBy(t => t.ScheduledTime), 0, 1, token)).FirstOrDefault();
        var recentTournaments = await tournaments.ListAsync(t => admin || t.HostUserId == user.Id ||
            t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn),
            t => t, q => q.OrderByDescending(t => t.UpdatedDate).ThenByDescending(t => t.UpdatedTime), 0, 100, token);
        var ids = recentTournaments.Select(t => t.Id).ToArray();
        var recentRuns = await runs.ListAsync(r => ids.Contains(r.TournamentId), r => r,
            q => q.OrderByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime), 0, 8, token);
        var recent = new List<DashboardMatch>();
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
                recent.Add(new(tournament.Id, maps[score.MapIndex].MapName, score.Alpha, score.Bravo));
                if (recent.Count == 3) break;
            }
            if (recent.Count == 3) break;
        }
        return new(await players.CountAsync(p => true, token), active,
            next is null ? null : (double)next.Participants.Count(p => p.Status == ParticipantStatus.Ready) / next.Capacity,
            next is null ? null : new(next.Id, next.Name, next.ScheduledDate, next.ScheduledTime), recent);
    }

    private sealed record StoredScore(int MapIndex, int Alpha, int Bravo);
}
