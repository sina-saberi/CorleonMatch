using CorleonMatch.Application.Matches.Processing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace CorleonMatch.Infrastructure.Telemetry;

// PostgreSQL revisions are the durable queue. This timer only wakes Wolverine.
public sealed class MatchAnalysisDispatcher(IServiceScopeFactory scopes, IMatchExtraction extraction,
    ILogger<MatchAnalysisDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!extraction.Enabled) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IMessageBus>()
                    .InvokeAsync(new DispatchMatchAnalysis(), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                logger.LogWarning("Match analysis dispatch failed: {ErrorType}", error.GetType().Name);
            }
        }
    }
}
