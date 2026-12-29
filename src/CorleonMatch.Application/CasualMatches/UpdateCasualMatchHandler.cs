using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.ValueObjects;

namespace CorleonMatch.Application.CasualMatches;

public static class UpdateCasualMatchHandler
{
    public static async Task<Guid> Handle(UpdateCasualMatchCommand command, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRepository<TournamentRun> runs, IRepository<AuditLog> audit,
        IUnitOfWork work, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var match = await tournaments.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        if (match.Kind == SessionKind.Tournament) throw new KeyNotFoundException();
        if (!user.CanManageAgentTournament(match.HostUserId)) throw new UnauthorizedAccessException();
        if (match.Version != command.ExpectedVersion || match.IsArchived || match.Status != TournamentStatus.Upcoming ||
            await runs.CountAsync(r => r.TournamentId == match.Id, token) != 0)
            throw new InvalidOperationException("Match changed or already started.");
        ArgumentNullException.ThrowIfNull(command.RestrictedWeapons);
        var configuration = match.Kind == SessionKind.Deathmatch
            ? new MatchConfiguration(friendlyFire: command.FriendlyFire)
            : new MatchConfiguration(command.Rounds, command.SwitchAfter, command.RoundTime, command.BuyTime,
                command.FreezeTime, command.BombTime, command.StartMoney, command.FriendlyFire);
        var before = TournamentAudit.Snapshot(match);
        match.EditCasual(user.Id, user.CanManageAllAgentTournaments(), command.Name, command.Description,
            command.Map, configuration, command.Capacity, command.RestrictedWeapons, command.DeathmatchMinutes, command.RandomSpawns, command.FreeForAll);
        audit.Add(TournamentAudit.Record(user, match, AuditAction.Updated, before));
        await work.SaveChangesAsync(token);
        return match.Id;
    }
}
