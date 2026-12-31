using System.Text.Json;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramSynchronizationWorker(IServiceScopeFactory scopes, ITelegramBotClient bot,
    ILogger<TelegramSynchronizationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await SynchronizeAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                // Do not log request URLs, Telegram payloads, private messages or linking codes.
                logger.LogWarning("Telegram synchronization failed ({ErrorType}); it will retry.", error.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task SynchronizeAsync(CancellationToken token)
    {
        TelegramConfiguration? config;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pulse = scope.ServiceProvider.GetRequiredService<CorleonMatch.Infrastructure.Pulse.PulsePublicationService>();
            await pulse.AdvanceAsync(token);
            var stored = await db.Set<TelegramConfiguration>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == TelegramConfiguration.SingletonId, token);
            config = scope.ServiceProvider.GetRequiredService<TelegramConnection>().Resolve(stored ?? TelegramConfiguration.Create());
            if (config?.IsEnabled != true || config.ProtectedBotToken is null) return;
            try { await scope.ServiceProvider.GetRequiredService<TelegramTournamentPublisher>().PublishAsync(config, token); }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                logger.LogWarning("Telegram tournament publishing failed ({ErrorType}); it will retry.", error.GetType().Name);
            }
            await pulse.DispatchAsync(config, token);
        }
        var updates = await bot.CallAsync(config, "getUpdates", new
        {
            offset = config.NextUpdateId,
            timeout = 15,
            limit = 50,
            allowed_updates = new[] { "message", "callback_query" }
        }, token);
        if (updates is not { ValueKind: JsonValueKind.Array } array) return;
        foreach (var update in array.EnumerateArray())
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(config, update, token);
        }
    }
}
