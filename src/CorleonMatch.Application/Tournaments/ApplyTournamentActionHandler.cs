using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
namespace CorleonMatch.Application.Tournaments;
public static class ApplyTournamentActionHandler
{
    public static async Task<Guid> Handle(ApplyTournamentActionCommand command, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.Roles.Contains(SystemRoles.Administrator)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Version != command.ExpectedVersion) throw new InvalidOperationException("Tournament changed.");
        switch(command.Action)
        {
            case "archive": tournament.Archive(user.Id, true); break;
            case "restore": tournament.Restore(user.Id, true); break;
            case "cancel": tournament.Cancel(user.Id, true); break;
            case "abort": tournament.Abort(user.Id, true); break;
            default: throw new ArgumentException("Unknown tournament action.");
        }
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
