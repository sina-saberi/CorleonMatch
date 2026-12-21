using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Realtime.Contracts.Models;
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
        IRepository<Tournament> tournaments, IRepository<ConnectedAccount> accounts, IRepository<TournamentRun> runs, IAgentPlayerNames playerNames, CancellationToken cancellationToken)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !(user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create) || user.HasPermission(Permissions.Tournaments.ManageOwn) || user.CanManageAllAgentTournaments())) return null;
        var admin = AgentTournamentProjection.CanManageAll(user);
        var canView = user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create);
        var t = (await tournaments.ListAsync(t => t.Id == query.Id &&
            (admin || t.HostUserId == user.Id || (canView && (((t.Status == TournamentStatus.Upcoming || t.Status == TournamentStatus.Ongoing) && !t.IsArchived) ||
             t.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)))),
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
        var myStatus = active.SingleOrDefault(p => p.UserId == user.Id)?.Status.ToString() ?? "NotRegistered";
        var roster = confirmed.Select(p => new AgentRosterMember(p.UserId, p.Team,
            links.SingleOrDefault(a => a.UserId == p.UserId)?.ExternalId,
            names.SingleOrDefault(n => n.UserId == p.UserId)?.DisplayName ?? p.UserId, names.SingleOrDefault(n => n.UserId == p.UserId)?.IsBot ?? false)).ToArray();
        var run=(await runs.ListAsync(r=>r.TournamentId==t.Id,r=>r,q=>q.OrderByDescending(r=>r.ActiveSlot!=null).ThenByDescending(r=>r.UpdatedDate).ThenByDescending(r=>r.UpdatedTime),0,1,cancellationToken)).FirstOrDefault();
        var c = t.Configuration;
        var w = t.Warmup;
        return new(summary, t.Capacity,
            new(c.Rounds, c.SwitchAfter, c.RoundTime, c.BuyTime, c.FreezeTime, c.BombTime, c.StartMoney, c.FriendlyFire, c.RecordSourceTv),
            new(w.Enabled, w.BeforeEveryMap, w.FriendlyFire, w.Mode.ToString(), w.InstantRespawn, w.UnlimitedMoney, w.RandomWeapons),
            t.Maps.OrderBy(m => m.Order).Select(m => new AgentMap(m.Id, m.MapName, m.Order, m.WarmupEnabled, m.WarmupMapName)).ToArray(),
            t.WarmupWeapons, t.RestrictedWeapons, roster, run?.Endpoint, t.Description, t.HostUserId, t.IsArchived, t.Participants.Count(p => p.Status != ParticipantStatus.Withdrawn), t.Participants.Count(p => p.Status == ParticipantStatus.Ready), myStatus, participants, run==null?null:CorleonMatch.Application.Agent.Operations.TournamentRunHandler.State(run));
    }
}
