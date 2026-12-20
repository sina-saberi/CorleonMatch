using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Players.Queries;

public sealed record GetPlayerAvatarQuery(string Id, string? Version);

public static class GetPlayerAvatarHandler
{
    public static async Task<PlayerAvatarImage> Handle(GetPlayerAvatarQuery query, IAuthenticationService authentication,
        IPlayerAccountService accounts, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var id = query.Id == "me" ? actor.Id : query.Id;
        if (id != actor.Id && !actor.HasPermission(Permissions.Players.View) &&
            !actor.HasPermission(Permissions.Administration.ManageUsers)) throw new UnauthorizedAccessException();
        return await accounts.GetAvatarAsync(id, query.Version, token) ?? throw new KeyNotFoundException();
    }
}
