using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Players;

namespace CorleonMatch.Application.Players.Queries;

public sealed record GetPlayerProfileQuery(string Id);

public static class GetPlayerProfileHandler
{
    public static async Task<PlayerProfile> Handle(GetPlayerProfileQuery query, IAuthenticationService authentication,
        IRepository<Player> players, IPlayerAccountService accounts, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var id = query.Id == "me" ? actor.Id : query.Id;
        if (id != actor.Id && !(actor.HasPermission(Permissions.Players.View) || actor.HasPermission(Permissions.Administration.ManageUsers))) throw new UnauthorizedAccessException();
        var player = await players.FindAsync([id], token) ?? throw new KeyNotFoundException();
        var account = !player.IsBot && (id == actor.Id || actor.HasPermission(Permissions.Administration.ManageUsers))
            ? await accounts.GetAsync(id, token) : null;
        return new(player.Id, player.DisplayName, player.IsBot, account,
            player.IsBot ? null : await accounts.GetAvatarUrlAsync(id, token));
    }
}
