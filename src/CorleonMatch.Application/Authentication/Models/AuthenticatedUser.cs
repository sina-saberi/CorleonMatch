using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Authentication.Models;

public sealed record AuthenticatedUser(string Id, string Name, IReadOnlyList<string> Roles)
{
    public bool MustChangePassword { get; init; }
    public IReadOnlyList<string> GrantedPermissions { get; init; } = Roles.Contains(SystemRoles.Administrator)
        ? Permissions.All : Roles.Contains(SystemRoles.Player) ? Permissions.PlayerDefaults : [];

    public bool HasPermission(string permission) => !MustChangePassword &&
        (Roles.Contains(SystemRoles.Administrator) || GrantedPermissions.Contains(permission));

    public bool CanViewAllTournaments() => HasPermission(Permissions.Tournaments.View) || CanManageAllAgentTournaments();

    public bool CanViewOwnTournaments() => HasPermission(Permissions.Tournaments.Create) || HasPermission(Permissions.Tournaments.ManageOwn);

    public bool CanViewTournament(string hostUserId) => CanViewAllTournaments() ||
        (Id == hostUserId && CanViewOwnTournaments());

    public bool CanManageAllAgentTournaments() => HasPermission(Permissions.Tournaments.ManageAll) || HasPermission(Permissions.Administration.ManageAgents);

    public bool CanManageAgentTournament(string hostUserId) => CanManageAllAgentTournaments() ||
        (Id == hostUserId && HasPermission(Permissions.Tournaments.ManageOwn));
}
