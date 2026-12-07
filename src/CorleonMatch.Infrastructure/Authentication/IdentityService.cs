using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class IdentityService(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users, IHttpContextAccessor http) : IAuthenticationService
{
    public async Task<bool> LoginAsync(string userName, string password)
    {
        var user = await users.FindByNameAsync(userName);
        return user is not null && !user.IsDisabled && (await signIn.PasswordSignInAsync(user, password, false, true)).Succeeded;
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    public async Task<AuthenticatedUser?> CurrentUserAsync()
    {
        if (http.HttpContext?.User is not { } principal) return null;
        var user = await users.GetUserAsync(principal);
        return user is null || user.IsDisabled ? null : new(user.Id, string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName! : user.DisplayName, (await users.GetRolesAsync(user)).ToArray());
    }
}
