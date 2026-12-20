using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Settings;

public sealed record RoleSettingsItem(string Id, string Name, string Description, bool System, IReadOnlyList<string> Permissions, int MemberCount);
public sealed record RoleSettingsCatalog(IReadOnlyList<RoleSettingsItem> Roles, IReadOnlyList<string> AdministratorOnlyPermissions);
public sealed record RoleSettingsRequest(string Name, string Description, IReadOnlyList<string> Permissions);
public sealed record GetRoleSettings;
public sealed record SaveRoleSettings(string? Id, RoleSettingsRequest Request);
public sealed record DeleteRoleSettings(string Id);

public interface IRoleSettingsService
{
    Task<RoleSettingsCatalog> GetAsync(CancellationToken token);
    Task<RoleSettingsItem> SaveAsync(SaveRoleSettings command, AuthenticatedUser actor, CancellationToken token);
    Task DeleteAsync(string id, AuthenticatedUser actor, CancellationToken token);
}

public static class RoleSettingsHandler
{
    public static async Task<RoleSettingsCatalog> Handle(GetRoleSettings query, IAuthenticationService authentication,
        IRoleSettingsService roles, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!actor.HasPermission(Permissions.Administration.ManageRoles) && !actor.HasPermission(Permissions.Administration.ManageUsers)) throw new UnauthorizedAccessException();
        return await roles.GetAsync(token);
    }

    public static async Task<RoleSettingsItem> Handle(SaveRoleSettings command, IAuthenticationService authentication,
        IRoleSettingsService roles, CancellationToken token)
    {
        var actor = await RequireRoleManagerAsync(authentication);
        var request = command.Request;
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 60 || request.Description is null ||
            request.Description.Length > 200 || request.Permissions is null || request.Permissions.Any(p => !Permissions.IsDefined(p)))
            throw new ArgumentException("Invalid role or permission.");
        return await roles.SaveAsync(command, actor, token);
    }

    public static async Task Handle(DeleteRoleSettings command, IAuthenticationService authentication,
        IRoleSettingsService roles, CancellationToken token) => await roles.DeleteAsync(command.Id, await RequireRoleManagerAsync(authentication), token);

    private static async Task<AuthenticatedUser> RequireRoleManagerAsync(IAuthenticationService authentication)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!actor.HasPermission(Permissions.Administration.ManageRoles)) throw new UnauthorizedAccessException();
        return actor;
    }
}
