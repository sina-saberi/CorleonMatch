using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

public static class ChangeMyParticipationHandler
{
    public static async Task<Guid> Handle(ChangeMyParticipationCommand request, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        return await ApplyAsync(request, user, players, tournaments, audit, unitOfWork, token);
    }

    public static async Task<Guid> ApplyAsync(ChangeMyParticipationCommand request, AuthenticatedUser user,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IUnitOfWork unitOfWork, CancellationToken token)
    {
        if (!user.HasPermission(Permissions.Tournaments.Participate)) throw new UnauthorizedAccessException();
        if (await players.CountAsync(p => p.Id == user.Id && !p.IsBot, token) != 1)
            throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([request.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (tournament.Version != request.ExpectedVersion || tournament.IsArchived || tournament.Status != TournamentStatus.Upcoming)
            throw new InvalidOperationException("Tournament changed or is not editable.");
        var before = TournamentAudit.Snapshot(tournament);
        switch (request.Action)
        {
            case "ready":
                tournament.Join(user.Id);
                tournament.ConfirmParticipation(user.Id);
                break;
            case "notReady":
                tournament.Withdraw(user.Id);
                break;
            default: throw new ArgumentException("Invalid participation action.");
        }
        if (tournament.Version != request.ExpectedVersion) audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Updated, before));
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
