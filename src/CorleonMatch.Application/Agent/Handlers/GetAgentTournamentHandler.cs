using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Operations;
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
        IRepository<Tournament> tournaments, IRepository<ConnectedAccount> accounts, IRepository<TournamentRun> runs, IAgentPlayerNames playerNames, CancellationToken cancellationToken)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return null;
        var canViewAll = user.CanViewAllTournaments();
        if (!canViewAll && !user.CanViewOwnTournaments()) return null;
        var t = (await tournaments.ListAsync(t => t.Id == query.Id && !t.IsArchived && (canViewAll || t.HostUserId == user.Id),
            t => t, q => q.OrderBy(t => t.Id), 0, 1, cancellationToken)).SingleOrDefault();
        if (t is null) return null;
        var summary = AgentTournamentProjection.Summary(t, user);
        var confirmed = (from p in t.Participants
                         where p.Status == ParticipantStatus.Ready
                         join m in t.TeamMembers on p.Id equals m.ParticipantId
                         join team in t.Teams on m.TeamId equals team.Id
                         select new { p.UserId, Team = team.Side.ToString() }).ToArray();
        var ids = confirmed.Select(p => p.UserId).ToArray();
        var links = summary.CanManage && ids.Length > 0
            ? await accounts.ListAsync(a => a.Provider == ConnectedAccountProvider.LanGame && ids.Contains(a.UserId),
                a => new { a.UserId, a.ExternalId }, q => q.OrderBy(a => a.Id), 0, ids.Length, cancellationToken)
            : [];
        var active = t.Participants.Where(p => p.Status != ParticipantStatus.Withdrawn).ToArray();
        var names = await playerNames.GetAsync(active.Select(p => p.UserId).ToArray(), cancellationToken);
        var participants = active.Select(p =>
        {
            var name = names.SingleOrDefault(n => n.UserId == p.UserId);
            return new TournamentParticipantView(p.UserId, name?.DisplayName ?? p.UserId, name?.IsBot ?? false, p.Status.ToString());
        }).ToArray();
        var myParticipation = active.SingleOrDefault(p => p.UserId == user.Id);
        var myStatus = myParticipation?.Status.ToString() ?? "NotRegistered";
        var roster = confirmed.Select(p =>
        {
            var name = names.SingleOrDefault(n => n.UserId == p.UserId);
            var isBot = name?.IsBot ?? false;
            var rosterName = query.UseGameNames && summary.CanManage && !isBot
                ? name?.UserName ?? ""
                : name?.DisplayName ?? p.UserId;
            return new AgentRosterMember(p.UserId, p.Team,
                links.SingleOrDefault(a => a.UserId == p.UserId)?.ExternalId, rosterName, isBot);
        }).ToArray();
        var run=(await runs.ListAsync(r=>r.TournamentId==t.Id,r=>r,q=>q.OrderByDescending(r=>r.ActiveSlot!=null).ThenByDescending(r=>r.UpdatedDate).ThenByDescending(r=>r.UpdatedTime),0,1,cancellationToken)).FirstOrDefault();
        var canSeeEndpoint = summary.CanManage || myParticipation is not null;
        var runState = run is null ? null : TournamentRunHandler.State(run);
        if (runState is not null && !canSeeEndpoint) runState = runState with { Endpoint = "" };
        var c = t.Configuration;
        var w = t.Warmup;
        var upcomingDeathmatch = t.Kind == SessionKind.Deathmatch && t.Status == TournamentStatus.Upcoming;
        // Project the current warmup policy even for tournaments stored with a separate map sequence.
        return new(summary, t.Capacity,
            new(c.Rounds, c.SwitchAfter, c.RoundTime, c.BuyTime, c.FreezeTime, c.BombTime, c.StartMoney, c.FriendlyFire, c.RecordSourceTv,
                t.DeathmatchMinutes, upcomingDeathmatch || t.RandomSpawns, upcomingDeathmatch || t.FreeForAll),
            new(w.Enabled, w.Enabled, w.Enabled, w.Mode.ToString(), w.InstantRespawn, w.UnlimitedMoney, w.RandomWeapons),
            t.Maps.OrderBy(m => m.Order).Select(m => new AgentMap(m.Id, m.MapName, m.Order, w.Enabled)).ToArray(),
            t.WarmupWeapons, t.RestrictedWeapons, roster, canSeeEndpoint ? run?.Endpoint : null, t.Description, t.HostUserId, t.IsArchived, active.Length, t.Participants.Count(p => p.Status == ParticipantStatus.Ready), myStatus, participants, runState);
    }
}
