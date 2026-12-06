using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace CorleonMatch.Infrastructure.Authentication;
public static class IdentitySetup
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddPersistence(config);
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 6;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
        services.AddHttpContextAccessor();
        services.AddScoped<IAuthenticationService, IdentityService>();
        return services;
    }
    public static async Task InitializeAsync(IServiceProvider provider, IConfiguration config)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if (!await roles.RoleExistsAsync("Administrator")) Ensure(await roles.CreateAsync(new IdentityRole("Administrator")));
        var name = config["Administrator:UserName"];
        var password = config["Administrator:Password"];
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(password)) return;
        var user = await users.FindByNameAsync(name);
        if (user is null) { user = new ApplicationUser { UserName = name, DisplayName = config["Administrator:DisplayName"] ?? name, Email = config["Administrator:Email"] }; Ensure(await users.CreateAsync(user, password)); }
        if (!await users.IsInRoleAsync(user, "Administrator")) Ensure(await users.AddToRoleAsync(user, "Administrator"));
    }
    private static void Ensure(IdentityResult result) { if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description))); }
}