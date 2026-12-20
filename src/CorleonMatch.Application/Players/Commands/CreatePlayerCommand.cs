using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Players.Commands;

public sealed record CreatePlayerCommand(string DisplayName, string UserName, string? Email, string Role);

public static class CreatePlayerHandler
{
    public static async Task<PlayerPasswordReceipt> Handle(CreatePlayerCommand command, IAuthenticationService authentication,
        IPlayerAccountService accounts, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!actor.HasPermission(Permissions.Administration.ManageUsers)) throw new UnauthorizedAccessException();
        return await accounts.CreateAsync(command.DisplayName, command.UserName, command.Email, command.Role, actor, token);
    }
}
