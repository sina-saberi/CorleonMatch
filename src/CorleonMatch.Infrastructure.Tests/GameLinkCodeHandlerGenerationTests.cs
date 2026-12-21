using CorleonMatch.Application;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Infrastructure.Authentication;
using JasperFx.CodeGeneration.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class GameLinkCodeHandlerGenerationTests
{
    [Fact]
    public async Task BothCodeHandlersGenerateWithRealIdentityGraphUnderStrictPolicy()
    {
        using var host = Host.CreateDefaultBuilder().AddApplication().ConfigureServices(services =>
        {
            // Same opaque scoped EF factory and Identity UserManager graph as Web.
            // Anonymous requests must reject before any database connection.
            services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(
                "Host=127.0.0.1;Database=unused;Username=unused"));
            services.AddIdentityCore<ApplicationUser>().AddRoles<ApplicationRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            services.AddScoped<IGameLinkCodeService, GameLinkCodeService>();
            services.AddScoped<IAuthenticationService, AnonymousAuthentication>();
        }).Build();
        Assert.Equal(ServiceLocationPolicy.NotAllowed, host.Services.GetRequiredService<WolverineOptions>().ServiceLocationPolicy);
        await host.StartAsync();
        try
        {
            using var scope = host.Services.CreateScope();
            var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                bus.InvokeAsync<GameLinkCodeReceipt>(new CreateGameLinkCode()));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                bus.InvokeAsync<GameAdmissionResult>(new RedeemGameLinkCode(Guid.NewGuid(), 0, "76561198012345678", new string('0', 64))));
        }
        finally { await host.StopAsync(); }
    }

    public sealed class AnonymousAuthentication : IAuthenticationService
    {
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult<AuthenticatedUser?>(null);
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }
}
