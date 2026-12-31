using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Audit.Entities;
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
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Matches.Replays.IReplayAssetStorage>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Settings.Monitoring.IMonitoringStorage>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Settings.Monitoring.IBackupOperations>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Operations.IGameAdmissionService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Operations.IGameLinkCodeService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Settings.IArchivedSessionIds>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Settings.IRoleSettingsService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Settings.ITelegramSettingsService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Settings.ITelegramLinkService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Players.Interfaces.IPlayerAccountService>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Players.Interfaces.IPlayerCareerQuery>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Operations.IRemoteAgentOperations>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Releases.IAgentReleaseUploads>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Releases.IAgentReleaseStorage>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.DemoUploads.IDemoStorage>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.DemoUploads.CaptureRegistration>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Agent.Operations.MatchRosterSnapshot>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IAgentPlayerNames>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<Tournament>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<TournamentRun>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<Player>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<ConnectedAccount>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<AuditLog>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Pulse.Entities.PulsePost>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Pulse.Entities.PulseUserState>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Pulse.Entities.PulseVote>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Pulse.Entities.PulseDelivery>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Pulse.Models.IPulseQueries>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MatchAnalysisRevision>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MatchArtifact>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MatchCapture>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MatchPlayer>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MapMatch>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MatchRound>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.MatchPlayerResult>>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Matches.Processing.IMatchExtraction>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IUnitOfWork>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<CorleonMatch.Application.Matches.Results.TournamentStatisticsPublisher>();
        options.CodeGeneration.AlwaysUseServiceLocationFor<IRepository<CorleonMatch.Domain.Matches.Entities.TournamentStatisticsSnapshot>>();
    });
}
