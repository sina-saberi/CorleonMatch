using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Application.Settings.Monitoring;
using CorleonMatch.Infrastructure.Monitoring;
using CorleonMatch.Infrastructure.Storage;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Identity.Entities;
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
        services.AddScoped<CorleonMatch.Application.Agent.DemoUploads.CaptureRegistration>();
        services.AddScoped<CorleonMatch.Application.Agent.Operations.MatchRosterSnapshot>();
        services.AddScoped<CorleonMatch.Application.Matches.Results.TournamentStatisticsPublisher>();
        services.AddSingleton<CorleonMatch.Infrastructure.Telemetry.NativeExtractorRunner>();
        services.AddSingleton<CorleonMatch.Application.Matches.Processing.IMatchExtraction, CorleonMatch.Infrastructure.Telemetry.MatchExtraction>();
        services.AddHostedService<CorleonMatch.Infrastructure.Telemetry.MatchAnalysisDispatcher>();
        services.AddSingleton<CorleonMatch.Application.Agent.Releases.IAgentReleaseUploads, CorleonMatch.Infrastructure.Storage.LocalAgentReleaseUploads>();
        services.AddSingleton<CorleonMatch.Application.Agent.Releases.IAgentReleaseStorage, CorleonMatch.Infrastructure.Storage.MinioAgentReleaseStorage>();
        services.AddSingleton<CorleonMatch.Application.Agent.DemoUploads.IDemoStorage, CorleonMatch.Infrastructure.Storage.MinioDemoStorage>();
        services.AddSingleton<CorleonMatch.Application.Matches.Replays.ITournamentReplayStorage, CorleonMatch.Infrastructure.Storage.MinioDemoStorage>();
        services.AddSingleton<LocalReplayAssetStorage>();
        services.AddSingleton<CorleonMatch.Application.Matches.Replays.IReplayAssetStorage>(sp => sp.GetRequiredService<LocalReplayAssetStorage>());
        services.AddSingleton<MonitoringDatabase>();
        services.AddSingleton<MonitoringStorage>();
        services.AddSingleton<IMonitoringStorage>(sp => sp.GetRequiredService<MonitoringStorage>());
        services.AddSingleton<BackupWorker>();
        services.AddSingleton<IBackupOperations>(sp => sp.GetRequiredService<BackupWorker>());
        services.AddHostedService(sp => sp.GetRequiredService<BackupWorker>());
        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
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
        services.AddScoped<CorleonMatch.Application.Agent.Operations.IGameAdmissionService, GameAdmissionService>();
        services.AddScoped<CorleonMatch.Application.Agent.Operations.IGameLinkCodeService, GameLinkCodeService>();
        services.AddScoped<CorleonMatch.Application.Players.Interfaces.IPlayerAccountService, PlayerAccountService>();
        services.AddScoped<CorleonMatch.Application.Players.Interfaces.IPlayerCareerQuery, CorleonMatch.Infrastructure.Players.PlayerCareerQuery>();
        services.AddSingleton<CorleonMatch.Application.Players.Interfaces.IPlayerAvatarStorage, CorleonMatch.Infrastructure.Storage.MinioPlayerAvatarStorage>();
        services.AddScoped<CorleonMatch.Application.Settings.IArchivedSessionIds, CorleonMatch.Infrastructure.Persistence.ArchivedSessionIds>();
        services.AddScoped<CorleonMatch.Application.Settings.IRoleSettingsService, RoleSettingsService>();
        services.AddSingleton<CorleonMatch.Infrastructure.Telegram.ITelegramBotClient, CorleonMatch.Infrastructure.Telegram.TelegramBotClient>();
        services.AddSingleton(sp => new CorleonMatch.Infrastructure.Telegram.TelegramConnection(config,
            sp.GetRequiredService<CorleonMatch.Infrastructure.Telegram.ITelegramBotClient>()));
        services.AddSingleton(new CorleonMatch.Infrastructure.Telegram.TelegramWebsiteLinks(config));
        services.AddScoped<CorleonMatch.Application.Settings.ITelegramSettingsService, CorleonMatch.Infrastructure.Telegram.TelegramSettingsService>();
        services.AddScoped<CorleonMatch.Infrastructure.Telegram.TelegramLinkService>();
        services.AddScoped<CorleonMatch.Application.Settings.ITelegramLinkService>(sp => sp.GetRequiredService<CorleonMatch.Infrastructure.Telegram.TelegramLinkService>());
        services.AddScoped<CorleonMatch.Infrastructure.Telegram.TelegramTournamentPublisher>();
        services.AddScoped<CorleonMatch.Application.Pulse.Models.IPulseQueries, CorleonMatch.Infrastructure.Pulse.PulseQueries>();
        services.AddScoped<CorleonMatch.Infrastructure.Pulse.PulsePublicationService>();
        services.AddScoped<CorleonMatch.Infrastructure.Telegram.TelegramUpdateProcessor>();
        services.AddHostedService<CorleonMatch.Infrastructure.Telegram.TelegramSynchronizationWorker>();
        return services;
    }

    public static async Task InitializeAsync(IServiceProvider provider, IConfiguration config)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureSystemRoleAsync(db, roles, SystemRoles.Administrator, Permissions.All);
        await EnsureSystemRoleAsync(db, roles, SystemRoles.Player, Permissions.PlayerDefaults);

        await SynchronizeHumanPlayersAsync(db);
        var name = config["Administrator:UserName"];
        var password = config["Administrator:Password"];
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(password)) return;
        var user = await users.FindByNameAsync(name);
        if (user is null)
        {
            user = new ApplicationUser { UserName = name, DisplayName = config["Administrator:DisplayName"] ?? name, Email = config["Administrator:Email"] };
            Ensure(await users.CreateAsync(user, password));
        }
        if (!await users.IsInRoleAsync(user, SystemRoles.Administrator))
            Ensure(await users.AddToRoleAsync(user, SystemRoles.Administrator));
        await SynchronizeHumanPlayersAsync(db);
    }

    private static async Task SynchronizeHumanPlayersAsync(ApplicationDbContext db)
    {
        var missing = await db.Users.Where(u => !db.Set<CorleonMatch.Domain.Players.Player>().Any(p => p.Id == u.Id)).ToListAsync();
        db.AddRange(missing.Select(u => CorleonMatch.Domain.Players.Player.Human(u.Id, u.DisplayName == "" ? u.UserName ?? u.Id : u.DisplayName)));
        await db.SaveChangesAsync();
    }

    private static async Task EnsureSystemRoleAsync(ApplicationDbContext db, RoleManager<ApplicationRole> roles,
        string name, IReadOnlyList<string> permissions)
    {
        var role = await roles.FindByNameAsync(name);
        if (role is null)
        {
            role = new ApplicationRole(name) { IsSystem = true };
            Ensure(await roles.CreateAsync(role));
        }
        else if (!role.IsSystem)
        {
            role.IsSystem = true;
            Ensure(await roles.UpdateAsync(role));
        }

        var existing = await db.RolePermissions.Where(x => x.RoleId == role.Id).ToListAsync();
        db.RolePermissions.RemoveRange(existing.Where(x => !permissions.Contains(x.Permission)));
        var assigned = existing.Select(x => x.Permission).ToHashSet(StringComparer.Ordinal);
        db.RolePermissions.AddRange(permissions.Where(x => !assigned.Contains(x)).Select(x => new RolePermission(role.Id, x)));
        await db.SaveChangesAsync();
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
