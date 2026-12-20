using System.Data;
using System.Text.Json;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class RoleSettingsService(RoleManager<ApplicationRole> roles, ApplicationDbContext db) : IRoleSettingsService
{
    public async Task<RoleSettingsCatalog> GetAsync(CancellationToken token)
    {
        var items = await roles.Roles.AsNoTracking().OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name).ToListAsync(token);
        var permissions = await db.RolePermissions.AsNoTracking().ToListAsync(token);
        var counts = await db.UserRoles.GroupBy(r => r.RoleId).Select(g => new { RoleId = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.RoleId, x => x.Count, token);
        return new(items.Select(r => Item(r, permissions.Where(p => p.RoleId == r.Id).Select(p => p.Permission), counts.GetValueOrDefault(r.Id))).ToArray(), Permissions.AdministratorOnly);
    }

    public async Task<RoleSettingsItem> SaveAsync(SaveRoleSettings command, AuthenticatedUser actor, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = command.Request;
        var role = command.Id is null ? new ApplicationRole(request.Name.Trim()) : await FindCustomAsync(command.Id);
        var existing = await db.RolePermissions.Where(p => p.RoleId == role.Id).ToListAsync(token);
        var count = await db.UserRoles.CountAsync(r => r.RoleId == role.Id, token);
        var before = command.Id is null ? null : JsonSerializer.Serialize(Item(role, existing.Select(p => p.Permission), count));
        role.Name = request.Name.Trim();
        role.Description = request.Description.Trim();
        Ensure(command.Id is null ? await roles.CreateAsync(role) : await roles.UpdateAsync(role));
        var selected = request.Permissions.Distinct(StringComparer.Ordinal).ToArray();
        db.RolePermissions.RemoveRange(existing.Where(p => !selected.Contains(p.Permission)));
        db.RolePermissions.AddRange(selected.Where(p => !existing.Any(e => e.Permission == p)).Select(p => new RolePermission(role.Id, p)));
        var after = Item(role, selected, count);
        db.Add(AuditLog.Record(actor.Id, actor.Name, command.Id is null ? AuditAction.Created : AuditAction.Updated,
            AuditResource.Role, role.Id, role.Name, before, JsonSerializer.Serialize(after)));
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return after;
    }

    public async Task DeleteAsync(string id, AuthenticatedUser actor, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var role = await FindCustomAsync(id);
        if (await db.UserRoles.AnyAsync(r => r.RoleId == id, token)) throw new InvalidOperationException("Role is assigned to players.");
        var permissions = await db.RolePermissions.Where(p => p.RoleId == id).Select(p => p.Permission).ToArrayAsync(token);
        var before = JsonSerializer.Serialize(Item(role, permissions, 0));
        Ensure(await roles.DeleteAsync(role));
        db.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Deleted, AuditResource.Role, id, role.Name!, before));
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    private async Task<ApplicationRole> FindCustomAsync(string id)
    {
        var role = await roles.FindByIdAsync(id) ?? throw new KeyNotFoundException();
        if (role.IsSystem || role.Name is SystemRoles.Administrator or SystemRoles.Player) throw new InvalidOperationException("System roles are protected.");
        return role;
    }

    private static RoleSettingsItem Item(ApplicationRole role, IEnumerable<string> permissions, int count) =>
        new(role.Id, role.Name!, role.Description ?? "", role.IsSystem, permissions.Order(StringComparer.Ordinal).ToArray(), count);

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException("Role details were rejected.");
    }
}
