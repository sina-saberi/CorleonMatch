using CorleonMatch.Application.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace CorleonMatch.Infrastructure.Authentication;
public sealed class ApplicationUser : IdentityUser { public string DisplayName { get; set; } = ""; }
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, CorleonMatch.Application.Common.Persistence.IUnitOfWork
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    protected ApplicationDbContext(DbContextOptions options) : base(options) { }
}
public sealed class IdentityService(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users, IHttpContextAccessor http) : IAuthenticationService
{
    public async Task<bool> LoginAsync(string userName, string password) => (await signIn.PasswordSignInAsync(userName, password, false, true)).Succeeded;
    public Task LogoutAsync() => signIn.SignOutAsync();
    public async Task<AuthenticatedUser?> CurrentUserAsync()
    {
        if (http.HttpContext?.User is not { } principal) return null;
        var user = await users.GetUserAsync(principal);
        return user is null ? null : new(user.Id, string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName! : user.DisplayName, (await users.GetRolesAsync(user)).ToArray());
    }
}