using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class PlayerAccountService(UserManager<ApplicationUser> users, ApplicationDbContext context, RoleManager<ApplicationRole> roles,
    IRepository<Player> players, IRepository<AuditLog> audit) : IPlayerAccountService
{
    public async Task<PlayerAccountDetails?> GetAsync(string id, CancellationToken token)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return null;
        var accounts = await context.ConnectedAccounts.AsNoTracking().Where(a => a.UserId == id).ToListAsync(token);
        return new(user.UserName!, user.Email, (await users.GetRolesAsync(user)).ToArray(), user.IsDisabled,
            accounts.FirstOrDefault(a => a.Provider == ConnectedAccountProvider.LanGame)?.ExternalId,
            accounts.FirstOrDefault(a => a.Provider == ConnectedAccountProvider.Telegram)?.DisplayName);
    }

    public async Task<PlayerPasswordReceipt> CreateAsync(string displayName, string userName, string? email, string role, AuthenticatedUser actor, CancellationToken token)
    {
        Validate(displayName, userName, email, role);
        var password = GeneratePassword();
        var user = new ApplicationUser { DisplayName = displayName.Trim(), UserName = userName.Trim(), Email = Optional(email) };
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        if (!await roles.RoleExistsAsync(role)) throw new ArgumentException("Unknown role.");
        Ensure(await users.CreateAsync(user, password));
        Ensure(await users.AddToRoleAsync(user, role));
        players.Add(Player.Human(user.Id, user.DisplayName));
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Created, AuditResource.Player, user.Id, user.DisplayName,
            safeAfterJson: await AuditSnapshotAsync(user)));
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return new(user.Id, password);
    }

    public async Task UpdateAsync(string id, string displayName, string userName, string? email, string? role, bool? isDisabled, AuthenticatedUser actor, CancellationToken token)
    {
        Validate(displayName, userName, email, role);
        var (player, user) = await FindHumanAsync(id, token);
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        if (role is not null && !await roles.RoleExistsAsync(role)) throw new ArgumentException("Unknown role.");
        var before = await AuditSnapshotAsync(user);
        var now = DateTime.UtcNow;
        player.Rename(displayName);
        user.DisplayName = player.DisplayName;
        var credentialsChanged = user.UserName != userName.Trim() || user.Email != Optional(email);
        if (user.Email != Optional(email)) user.EmailConfirmed = false;
        user.UserName = userName.Trim();
        user.Email = Optional(email);
        if (isDisabled is bool disabled) user.IsDisabled = disabled;
        user.UpdatedDate = DateOnly.FromDateTime(now);
        user.UpdatedTime = TimeOnly.FromDateTime(now);
        Ensure(await users.UpdateAsync(user));
        if (role is not null)
        {
            var oldRoles = await users.GetRolesAsync(user);
            var conflicting = oldRoles.Where(r => r != role).ToArray();
            if (conflicting.Length > 0) Ensure(await users.RemoveFromRolesAsync(user, conflicting));
            if (!oldRoles.Contains(role)) Ensure(await users.AddToRoleAsync(user, role));
        }
        if (credentialsChanged || role is not null || isDisabled is not null) Ensure(await users.UpdateSecurityStampAsync(user));
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Updated, AuditResource.Player, user.Id, user.DisplayName,
            before, await AuditSnapshotAsync(user)));
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    public async Task<PlayerPasswordReceipt> ResetPasswordAsync(string id, AuthenticatedUser actor, CancellationToken token)
    {
        var (_, user) = await FindHumanAsync(id, token);
        var password = GeneratePassword();
        await using var transaction = await context.Database.BeginTransactionAsync(token);
        Ensure(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password));
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Updated, AuditResource.Player, user.Id, user.DisplayName,
            safeAfterJson: JsonSerializer.Serialize(new { PasswordChanged = true })));
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return new(id, password);
    }

    public async Task DeleteAsync(string id, AuthenticatedUser actor, CancellationToken token)
    {
        var (player, user) = await FindHumanAsync(id, token);
        await using var transaction = await context.Database.BeginTransactionAsync(token);
        var before = await AuditSnapshotAsync(user);
        if (await context.Set<TournamentParticipant>().AnyAsync(p => p.UserId == id, token) ||
            await context.Set<Tournament>().AnyAsync(t => t.HostUserId == id, token) ||
            await context.Set<TournamentRun>().AnyAsync(r => r.OwnerUserId == id, token) ||
            await context.Set<MatchPlayer>().AnyAsync(p => p.UserId == id, token))
            throw new InvalidOperationException("Player is referenced by tournament history.");
        players.Remove(player);
        Ensure(await users.DeleteAsync(user));
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Deleted, AuditResource.Player, id, player.DisplayName, before));
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    private async Task<string> AuditSnapshotAsync(ApplicationUser user) => JsonSerializer.Serialize(new
    {
        user.DisplayName, user.IsDisabled, Roles = (await users.GetRolesAsync(user)).Order(StringComparer.Ordinal)
    });

    private async Task<(Player Player, ApplicationUser User)> FindHumanAsync(string id, CancellationToken token)
    {
        var player = await players.FindAsync([id], token) ?? throw new KeyNotFoundException();
        if (player.IsBot) throw new InvalidOperationException("Bots have no account.");
        return (player, await users.FindByIdAsync(id) ?? throw new KeyNotFoundException());
    }

    private static void Validate(string displayName, string userName, string? email, string? role)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 256 || string.IsNullOrWhiteSpace(userName) || userName.Length > 256 ||
            (Optional(email) is { } address && (address.Length > 256 || !new EmailAddressAttribute().IsValid(address))) ||
            (role is not null && (string.IsNullOrWhiteSpace(role) || role.Length > 60)))
            throw new ArgumentException("Invalid account details.");
    }

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string GeneratePassword() => Convert.ToHexString(RandomNumberGenerator.GetBytes(18)) + "a1!";

    private static void Ensure(IdentityResult result)
    {
        if (result.Succeeded) return;
        if (result.Errors.Any(e => e.Code == "ConcurrencyFailure")) throw new InvalidOperationException("Account changed.");
        throw new ArgumentException("Account details were rejected.");
    }
}
