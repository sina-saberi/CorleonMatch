using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace CorleonMatch.Application;

public static class DependencyInjection
{
    public static IHostBuilder AddApplication(this IHostBuilder host) => host.UseWolverine(options =>
    {
        options.Discovery.IncludeAssembly(typeof(DependencyInjection).Assembly);
        // Identity and EF Core use scoped framework factories that cannot be inlined.
        options.CodeGeneration.AlwaysUseServiceLocationFor<IAuthenticationService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.DemoUploads.IDemoStorage>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.DemoUploads.CaptureRegistration>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Operations.MatchRosterSnapshot>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IAgentPlayerNames>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<Tournament>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<TournamentRun>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<Player>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<ConnectedAccount>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IUnitOfWork>();
    });
}
