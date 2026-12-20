using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Application.Players.Interfaces;
namespace CorleonMatch.Application.Tournaments;
public static class GetPlayerCatalogHandler
{
    public static async Task<IReadOnlyList<PlayerCatalogItem>> Handle(GetPlayerCatalogQuery query,
        IAuthenticationService authentication, IRepository<Player> players, IPlayerAccountService accounts, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !(user.HasPermission(Permissions.Players.View) || user.HasPermission(Permissions.Administration.ManageUsers) || user.HasPermission(Permissions.Tournaments.Create) || user.HasPermission(Permissions.Tournaments.ManageAll))) throw new UnauthorizedAccessException();
        var catalog = await players.ListAsync(p => true, p => new PlayerCatalogItem(p.Id, p.DisplayName, p.IsBot),
            q => q.OrderBy(p => p.DisplayName), 0, 1000, token);
        var avatars = await accounts.GetAvatarUrlsAsync(catalog.Where(p => !p.IsBot).Select(p => p.Id).ToArray(), token);
        return catalog.Select(p => p with { AvatarUrl = avatars.GetValueOrDefault(p.Id) }).ToArray();
    }
}
