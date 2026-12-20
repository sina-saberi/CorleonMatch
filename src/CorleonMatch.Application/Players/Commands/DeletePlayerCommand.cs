using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Players.Commands;

public sealed record DeletePlayerCommand(string Id);

public static class DeletePlayerHandler
{
    public static async Task Handle(DeletePlayerCommand command, IAuthenticationService authentication,
        IPlayerAccountService accounts, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (actor.Id == command.Id || !actor.Roles.Contains(SystemRoles.Administrator)) throw new UnauthorizedAccessException();
        await accounts.DeleteAsync(command.Id, actor, token);
    }
}
