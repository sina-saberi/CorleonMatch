using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Handlers;

public static class GetAgentTournamentHandler
{
    public static async Task<AgentTournamentDetail?> Handle(GetAgentTournamentQuery query, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRepository<ConnectedAccount> accounts, IAgentPlayerNames playerNames, IAgentServerRegistry registry, CancellationToken cancellationToken)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return null;
        var admin = AgentTournamentProjection.IsAdministrator(user);
        var t = (await tournaments.ListAsync(t => t.Id == query.Id && !t.IsArchived &&
            (t.Status == TournamentStatus.Upcoming || t.Status == TournamentStatus.Ongoing) &&
            (admin || t.HostUserId == user.Id || t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)),
            t => t, q => q.OrderBy(t => t.Id), 0, 1, cancellationToken)).SingleOrDefault();
        if (t is null) return null;
        var summary = AgentTournamentProjection.Summary(t, user);
        var confirmed = (from p in t.Participants
                         where p.Status == ParticipantStatus.Ready
                         join m in t.TeamMembers on p.Id equals m.ParticipantId
                         join team in t.Teams on m.TeamId equals team.Id
                         select new { p.UserId, Team = team.Side.ToString() }).ToArray();
        var ids = confirmed.Select(p => p.UserId).ToArray();
        var live = registry.Get(t.Id, t.Version);
        var links = (summary.CanManage || live is not null) && ids.Length > 0
            ? await accounts.ListAsync(a => a.Provider == ConnectedAccountProvider.LanGame && ids.Contains(a.UserId),
                a => new { a.UserId, a.ExternalId }, q => q.OrderBy(a => a.Id), 0, ids.Length, cancellationToken)
            : [];
        var names = await playerNames.GetAsync(ids, cancellationToken);
        var roster = confirmed.Select(p =>
        {
            var gameId = links.SingleOrDefault(a => a.UserId == p.UserId)?.ExternalId;
            var observed = gameId is not null && links.Count(a => a.ExternalId == gameId) == 1 &&
                live?.ObservedGameIds.Contains(gameId, StringComparer.Ordinal) == true;
            int? actual = observed && gameId is not null && live?.ObservedSides is { } sides &&
                sides.TryGetValue(gameId, out var side) ? side : null;
            // Initial side convention only; ongoing matches require a verified half from A11.
            int? expected = t.Status == TournamentStatus.Upcoming
                ? p.Team switch { "Alpha" => 3, "Bravo" => 2, _ => (int?)null } : null;
            return new AgentRosterMember(p.UserId, p.Team, summary.CanManage ? gameId : null,
                names.SingleOrDefault(n => n.UserId == p.UserId)?.DisplayName ?? p.UserId, observed, actual, expected);
        }).ToArray();
        var connection = summary.AssignedTeam is "Alpha" or "Bravo" ? live?.Connection : null;
        summary = summary with { CanJoin = connection is not null };
        var c = t.Configuration;
        var w = t.Warmup;
        return new(summary, t.Capacity,
            new(c.Rounds, c.SwitchAfter, c.RoundTime, c.BuyTime, c.FreezeTime, c.BombTime, c.StartMoney, c.FriendlyFire, c.RecordSourceTv),
            new(w.Enabled, w.BeforeEveryMap, w.FriendlyFire, w.Mode.ToString(), w.InstantRespawn, w.UnlimitedMoney, w.RandomWeapons),
            t.Maps.OrderBy(m => m.Order).Select(m => new AgentMap(m.Id, m.MapName, m.Order, m.WarmupEnabled)).ToArray(),
            t.WarmupWeapons, t.RestrictedWeapons, roster, connection is null ? null : $"{connection.Address}:{connection.Port}", live is not null);
    }
}
