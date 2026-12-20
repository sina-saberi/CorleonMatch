using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Application.Players.Models;

namespace CorleonMatch.Application.Players.Commands;

public sealed record UpdatePlayerCommand(string Id, string DisplayName, string UserName, string? Email, string? Role, bool? IsDisabled, byte[]? Avatar = null);

public static class UpdatePlayerHandler
{
    public static async Task Handle(UpdatePlayerCommand command, IAuthenticationService authentication,
        IPlayerAccountService accounts, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var administrator = actor.HasPermission(Permissions.Administration.ManageUsers);
        if (command.Id != actor.Id && !administrator) throw new UnauthorizedAccessException();
        if (command.Id == actor.Id && (command.Role is not null || command.IsDisabled is not null)) throw new UnauthorizedAccessException();
        if (!administrator)
        {
            var account = await accounts.GetAsync(command.Id, token) ?? throw new KeyNotFoundException();
            if (command.UserName != account.UserName) throw new UnauthorizedAccessException();
        }
        var avatar = command.Avatar is null ? null : PlayerAvatarImage.Parse(command.Avatar);
        await accounts.UpdateAsync(command.Id, command.DisplayName, command.UserName, command.Email, command.Role, command.IsDisabled, actor, token, avatar);
    }
}
