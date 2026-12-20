using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Authentication.Models;

public sealed record AuthenticatedUser(string Id, string Name, IReadOnlyList<string> Roles)
{
    public IReadOnlyList<string> GrantedPermissions { get; init; } = Roles.Contains(SystemRoles.Administrator)
        ? Permissions.All : Roles.Contains(SystemRoles.Player) ? Permissions.PlayerDefaults : [];

    public bool HasPermission(string permission) => Roles.Contains(SystemRoles.Administrator) ||
        (!Permissions.IsAdministratorOnly(permission) && GrantedPermissions.Contains(permission));
}
