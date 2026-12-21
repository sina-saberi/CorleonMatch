using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Infrastructure.Persistence;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class IdentityService(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users, IHttpContextAccessor http, ApplicationDbContext db) : IAuthenticationService
{
    public async Task<bool> LoginAsync(string userName, string password)
    {
        var user = await users.FindByNameAsync(userName);
        return user is not null && !user.IsDisabled && (await signIn.PasswordSignInAsync(user, password, false, true)).Succeeded;
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword)
    {
        if (http.HttpContext?.User is not { } principal) return false;
        var user = await signIn.ValidateSecurityStampAsync(principal);
        if (user is null || user.IsDisabled || !user.MustChangePassword) return false;

        // Identity persists the password hash, security stamp and this flag in one user update.
        user.MustChangePassword = false;
        var result = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded) return false;
        await signIn.RefreshSignInAsync(user);
        return true;
    }

    public async Task<AuthenticatedUser?> CurrentUserAsync()
    {
        if (http.HttpContext?.User is not { } principal) return null;
        var user = await users.GetUserAsync(principal);
        if (user is null || user.IsDisabled) return null;
        return await DescribeAsync(user, users, db);
    }

    internal static async Task<AuthenticatedUser> DescribeAsync(ApplicationUser user, UserManager<ApplicationUser> users, ApplicationDbContext db)
    {
        var roles = (await users.GetRolesAsync(user)).ToArray();
        var permissions = roles.Contains(SystemRoles.Administrator) ? Permissions.All : await db.RolePermissions
            .Where(p => db.UserRoles.Any(r => r.UserId == user.Id && r.RoleId == p.RoleId))
            .Select(p => p.Permission).Distinct().ToArrayAsync();
        return new(user.Id, string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName! : user.DisplayName, roles)
        {
            MustChangePassword = user.MustChangePassword,
            GrantedPermissions = permissions.ToArray()
        };
    }
}
