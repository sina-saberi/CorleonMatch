using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

public static class ChangeMyParticipationHandler
{
    public static async Task<Guid> Handle(ChangeMyParticipationCommand request, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (await players.CountAsync(p => p.Id == user.Id && !p.IsBot, token) != 1)
            throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([request.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Version != request.ExpectedVersion || tournament.IsArchived || tournament.Status != TournamentStatus.Upcoming)
            throw new InvalidOperationException("Tournament changed or is not editable.");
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
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
