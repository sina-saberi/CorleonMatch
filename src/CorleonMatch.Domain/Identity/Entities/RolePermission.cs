using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Domain.Identity.Entities;

public sealed class RolePermission
{
    private RolePermission() { }

    public RolePermission(string roleId, string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleId);
        if (!Permissions.IsDefined(permission))
            throw new ArgumentException("Unknown permission.", nameof(permission));

        RoleId = roleId;
        Permission = permission;
    }

    public string RoleId { get; private set; } = null!;
    public string Permission { get; private set; } = null!;
}
