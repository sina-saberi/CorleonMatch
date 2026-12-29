using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.ValueObjects;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.CasualMatches;

public static class CreateCasualMatchHandler
{
    public static async Task<Guid> Handle(CreateCasualMatchCommand command, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRepository<AuditLog> audit,
        IUnitOfWork work, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!user.HasPermission(Permissions.Tournaments.Create)) throw new UnauthorizedAccessException();
        ArgumentNullException.ThrowIfNull(command.RestrictedWeapons);
        var configuration = command.Kind == SessionKind.Deathmatch
            ? new MatchConfiguration(friendlyFire: command.FriendlyFire)
            : new MatchConfiguration(command.Rounds, command.SwitchAfter, command.RoundTime, command.BuyTime,
                command.FreezeTime, command.BombTime, command.StartMoney, command.FriendlyFire);
        var match = Tournament.CreateCasual(user.Id, command.Name, command.Map, command.Kind,
            command.Description, configuration, command.Capacity, command.RestrictedWeapons, command.DeathmatchMinutes, command.RandomSpawns, command.FreeForAll);
        tournaments.Add(match);
        audit.Add(TournamentAudit.Record(user, match, AuditAction.Created));
        await work.SaveChangesAsync(token);
        return match.Id;
    }
}
