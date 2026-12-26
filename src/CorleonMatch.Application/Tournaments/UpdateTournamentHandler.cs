using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.ValueObjects;
namespace CorleonMatch.Application.Tournaments;
public static class UpdateTournamentHandler
{
    public static async Task<Guid> Handle(UpdateTournamentCommand request, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([request.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Kind != CorleonMatch.Domain.Tournaments.Enums.SessionKind.Tournament) throw new KeyNotFoundException();
        if (tournament.Version != request.ExpectedVersion) throw new InvalidOperationException("Tournament changed.");
        var before = TournamentAudit.Snapshot(tournament);
        var c = request.Configuration;
        if (await players.CountAsync(p => p.Id == c.HostUserId && !p.IsBot, token) != 1) throw new ArgumentException("Invalid host.");
        var ids = c.Alpha.Concat(c.Bravo).ToArray();
        if (ids.Distinct().Count() != ids.Length || await players.CountAsync(p => ids.Contains(p.Id), token) != ids.Length)
            throw new ArgumentException("Invalid roster.");
        // A configuration or team edit must not erase separately registered players.
        var assigned = tournament.TeamMembers.Select(m => m.ParticipantId).ToHashSet();
        foreach (var participant in tournament.Participants.Where(p => assigned.Contains(p.Id) && !ids.Contains(p.UserId)).ToArray())
            tournament.Withdraw(participant.UserId);
        tournament.Edit(user.Id, true, c.Name, c.Description, c.ScheduledDate, c.ScheduledTime, c.Maps,
            new MatchConfiguration(c.Rounds, c.SwitchAfter, c.RoundTime, c.BuyTime, c.FreezeTime, c.BombTime, c.StartMoney, c.FriendlyFire),
            new WarmupConfiguration(c.WarmupEnabled, c.BeforeEveryMap, c.WarmupFriendlyFire), c.Capacity,
            c.WarmupMaps, c.WarmupWeapons, c.RestrictedWeapons);
        tournament.AssignHost(user.Id, true, c.HostUserId);
        foreach (var id in ids) { tournament.Join(id); tournament.SetReady(id, true); }
        tournament.AssignTeams(user.Id, true, c.Alpha, c.Bravo);
        audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Updated, before));
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
