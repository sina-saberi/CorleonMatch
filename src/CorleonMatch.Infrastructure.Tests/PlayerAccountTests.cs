using CorleonMatch.Application;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Players.Commands;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Application.Players.Queries;
using CorleonMatch.Application.Settings;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class PlayerAccountTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task ProfileAndAccountOperationsUseStoredIdentitiesAndEnforcePermissions()
    {
        var administrator = new AuthenticatedUser("test-administrator", "Administrator", [SystemRoles.Administrator]);
        var authentication = new TestAuthentication { Actor = administrator };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = fixture.ConnectionString
        }).Build();
        using var host = Host.CreateDefaultBuilder().AddApplication().ConfigureServices(services =>
        {
            services.AddInfrastructure(configuration);
            services.AddSingleton<IAuthenticationService>(authentication);
        }).Build();
        await IdentitySetup.InitializeAsync(host.Services, configuration);
        await host.StartAsync();
        try
        {
            async Task<T> Read<T>(object command)
            {
                using var scope = host.Services.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync<T>(command);
            }
            async Task Send(object command)
            {
                using var scope = host.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(command);
            }
            var userName = $"profile-test-{Guid.NewGuid():N}";
            var created = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Initial player", userName, null, SystemRoles.Player));
            var bot = await Read<PlayerProfile>(new GetPlayerProfileQuery("corleon-bot-01"));
            Assert.True(bot.IsBot);
            Assert.Null(bot.Account);
            Assert.Equal(userName, (await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).Account!.UserName);

            authentication.Actor = new("other-player", "Other", [SystemRoles.Player]);
            Assert.Null((await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).Account);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<PlayerPasswordReceipt>(new ResetPlayerPasswordCommand(created.Id)));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new DeletePlayerCommand(created.Id)));

            authentication.Actor = new(created.Id, "Initial player", [SystemRoles.Player]);
            Assert.Equal(created.Id, (await Read<PlayerProfile>(new GetPlayerProfileQuery("me"))).Id);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new UpdatePlayerCommand(created.Id, "Escalation", userName, null, SystemRoles.Administrator, null)));
            await Send(new UpdatePlayerCommand(created.Id, "Renamed player", userName, "test@example.invalid", null, null));
            Assert.Equal("Renamed player", (await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).DisplayName);

            authentication.Actor = administrator;
            var reset = await Read<PlayerPasswordReceipt>(new ResetPlayerPasswordCommand(created.Id));
            using (var scope = host.Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var account = (await users.FindByIdAsync(created.Id))!;
                Assert.True(await users.CheckPasswordAsync(account, reset.Password));
                Assert.False(await users.CheckPasswordAsync(account, created.Password));
            }
            await Send(new UpdatePlayerCommand(created.Id, "Renamed player", userName, "test@example.invalid", SystemRoles.Administrator, true));
            var updated = (await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).Account!;
            Assert.True(updated.IsDisabled);
            Assert.Contains(SystemRoles.Administrator, updated.Roles);
            authentication.Actor = new(created.Id, "Renamed player", [SystemRoles.Administrator]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new DeletePlayerCommand(created.Id)));
            authentication.Actor = administrator;
            await Send(new DeletePlayerCommand(created.Id));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id)));
            var log = await Read<AuditLogPage>(new GetAuditLogsQuery(PageSize: 5, Search: "Renamed player", Action: "deleted", Resource: "player"));
            Assert.NotEmpty(log.Items);
            Assert.All(log.Items, entry =>
            {
                Assert.Equal("deleted", entry.Action);
                Assert.DoesNotContain(created.Password, entry.Before ?? "");
                Assert.DoesNotContain(reset.Password, entry.Before ?? "");
            });
            authentication.Actor = new("other-player", "Other", [SystemRoles.Player]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<AuditLogPage>(new GetAuditLogsQuery()));
            authentication.Actor = administrator;

            var roleCatalog = await Read<RoleSettingsCatalog>(new GetRoleSettings());
            var playerRole = roleCatalog.Roles.Single(r => r.Name == SystemRoles.Player);
            await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new DeleteRoleSettings(playerRole.Id)));
            var customName = $"Test-{Guid.NewGuid():N}";
            await Assert.ThrowsAsync<ArgumentException>(() => Read<RoleSettingsItem>(new SaveRoleSettings(null,
                new(customName, "", [Permissions.Administration.ManageUsers]))));
            var custom = await Read<RoleSettingsItem>(new SaveRoleSettings(null, new(customName, "Test", [Permissions.Tournaments.View])));
            var customUser = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Custom player", userName + "-custom", null, customName));
            Assert.Equal(1, (await Read<RoleSettingsCatalog>(new GetRoleSettings())).Roles.Single(r => r.Id == custom.Id).MemberCount);
            await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new DeleteRoleSettings(custom.Id)));
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var users = services.GetRequiredService<UserManager<ApplicationUser>>();
                var account = (await users.FindByIdAsync(customUser.Id))!;
                var claims = await services.GetRequiredService<SignInManager<ApplicationUser>>().CreateUserPrincipalAsync(account);
                var http = services.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
                http.HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { User = claims };
                try
                {
                    var identity = ActivatorUtilities.CreateInstance<IdentityService>(services);
                    authentication.Actor = await identity.CurrentUserAsync();
                    Assert.NotNull(authentication.Actor);
                    Assert.True(authentication.Actor!.HasPermission(Permissions.Tournaments.View));
                    Assert.False(authentication.Actor.HasPermission(Permissions.Players.View));
                    await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<RoleSettingsCatalog>(new GetRoleSettings()));
                    await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<IReadOnlyList<PlayerCatalogItem>>(new GetPlayerCatalogQuery()));
                }
                finally { http.HttpContext = null; }
            }
            authentication.Actor = administrator;
            await Send(new UpdatePlayerCommand(customUser.Id, "Custom player", userName + "-custom", null, SystemRoles.Player, null));
            var changedRole = await Read<RoleSettingsItem>(new SaveRoleSettings(custom.Id, new(customName, "Updated", [Permissions.Reports.View])));
            Assert.Equal(new[] { Permissions.Reports.View }, changedRole.Permissions);
            await Send(new DeleteRoleSettings(custom.Id));
            await Send(new DeletePlayerCommand(customUser.Id));
            Assert.NotEmpty((await Read<AuditLogPage>(new GetAuditLogsQuery(Search: customName, Resource: "role"))).Items);

            const string fakeBotToken = "12345:offline_test_token_1234567890";
            var telegram = await Read<TelegramSettingsView>(new SaveTelegramSettings(new(false, fakeBotToken, false, "-100123456", "12", false, null, true, true, true, false)));
            Assert.True(telegram.TokenConfigured);
            Assert.False(telegram.Highlights);
            Assert.Equal("-100123456", telegram.ChatId);
            using (var scope = host.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var persisted = await context.Set<TelegramConfiguration>().FindAsync(TelegramConfiguration.SingletonId);
                Assert.NotNull(persisted?.ProtectedBotToken);
                Assert.DoesNotContain(fakeBotToken, persisted!.ProtectedBotToken!);
            }
            var telegramAudit = await Read<AuditLogPage>(new GetAuditLogsQuery(Resource: "telegram"));
            Assert.NotEmpty(telegramAudit.Items);
            Assert.All(telegramAudit.Items, entry => Assert.DoesNotContain(fakeBotToken, (entry.Before ?? "") + (entry.After ?? "")));
            authentication.Actor = new("other-player", "Other", [SystemRoles.Player]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<TelegramSettingsView>(new GetTelegramSettings()));
            authentication.Actor = administrator;
            telegram = await Read<TelegramSettingsView>(new SaveTelegramSettings(new(false, null, true, null, null, false, null, true, true, true, true)));
            Assert.False(telegram.TokenConfigured);
            Assert.False((await Read<TelegramTestResult>(new TestTelegramSettings(false))).Success);

            var referenced = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Host player", userName + "-host", null, SystemRoles.Player));
            using (var scope = host.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                context.Add(Tournament.Create(referenced.Id, "Profile history", "Test", DateOnly.FromDateTime(DateTime.UtcNow), new TimeOnly(12, 0), ["de_dust2"]));
                await context.SaveChangesAsync();
            }
            await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new DeletePlayerCommand(referenced.Id)));
            Assert.Equal(referenced.Id, (await Read<PlayerProfile>(new GetPlayerProfileQuery(referenced.Id))).Id);
        }
        finally { await host.StopAsync(); }
    }

    private sealed class TestAuthentication : IAuthenticationService
    {
        public AuthenticatedUser? Actor { get; set; }
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult(Actor);
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
    }
}
