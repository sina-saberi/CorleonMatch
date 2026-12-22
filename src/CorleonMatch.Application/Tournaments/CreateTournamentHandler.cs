using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.ValueObjects;
namespace CorleonMatch.Application.Tournaments;
public static class CreateTournamentHandler
{
    public static async Task<Guid> Handle(CreateTournamentCommand command, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.Create)) throw new UnauthorizedAccessException();
        if (await players.CountAsync(p => p.Id == command.HostUserId && !p.IsBot, token) != 1)
            throw new ArgumentException("Host must be a human account.");
        var tournament = Tournament.Create(command.HostUserId, command.Name, command.Description,
            command.ScheduledDate, command.ScheduledTime, command.Maps,
            new MatchConfiguration(command.Rounds, command.SwitchAfter, command.RoundTime, command.BuyTime,
                command.FreezeTime, command.BombTime, command.StartMoney, command.FriendlyFire),
            new WarmupConfiguration(command.WarmupEnabled, command.BeforeEveryMap, command.WarmupFriendlyFire),
            command.Capacity, command.WarmupMaps, command.WarmupWeapons, command.RestrictedWeapons);
        tournaments.Add(tournament);
        audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Created));
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
