using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Players.Commands;

public sealed record ResetPlayerPasswordCommand(string Id);

public static class ResetPlayerPasswordHandler
{
    public static async Task<PlayerPasswordReceipt> Handle(ResetPlayerPasswordCommand command, IAuthenticationService authentication,
        IPlayerAccountService accounts, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!actor.HasPermission(Permissions.Administration.ManageUsers)) throw new UnauthorizedAccessException();
        return await accounts.ResetPasswordAsync(command.Id, actor, token);
    }
}
