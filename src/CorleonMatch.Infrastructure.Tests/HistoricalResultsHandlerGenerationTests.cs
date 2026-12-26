using CorleonMatch.Application;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Persistence;
using JasperFx.CodeGeneration.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class HistoricalResultsHandlerGenerationTests
{
    [Fact]
    public async Task GeneratesHistoricalHandlerWithRealEfRepositoryGraphUnderStrictPolicy()
    {
        var builder = Host.CreateDefaultBuilder().AddApplication();
        builder.ConfigureServices(services =>
        {
            // Construct the same scoped EF factory graph as production. The anonymous
            // request must stop before any query, connection, migration or storage call.
            services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(
                "Host=127.0.0.1;Database=unused;Username=unused"));
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IAuthenticationService, AnonymousAuthentication>();
            services.AddSingleton<IMatchExtraction, DisabledExtraction>();
        });
        using var host = builder.Build();
        Assert.Equal(ServiceLocationPolicy.NotAllowed,
            host.Services.GetRequiredService<WolverineOptions>().ServiceLocationPolicy);
        // Only Wolverine's in-process test runtime starts; no Web server, transport
        // listener, dispatcher or infrastructure service is configured here.
        await host.StartAsync();
        try
        {
            using var scope = host.Services.CreateScope();
            var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                bus.InvokeAsync<HistoricalResultPage>(new GetHistoricalResults()));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                bus.InvokeAsync<OpeningDuelReport>(new GetTournamentOpeningDuels(Guid.NewGuid())));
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

    public sealed class DisabledExtraction : IMatchExtraction
    {
        public bool Enabled => false;
        public Task<ExtractionResult> ExtractAsync(MatchAnalysisRevision revision, MatchArtifact demo,
            MatchArtifact manifest, IReadOnlyList<MatchArtifact> logs, IReadOnlyList<MatchPlayer> players,
            string settingsJson, CancellationToken token) => throw new NotSupportedException();
    }
}
