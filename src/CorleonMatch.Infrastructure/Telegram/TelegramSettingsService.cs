using System.Globalization;
using System.Text.Json;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Telegram.Entities;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramSettingsService(IRepository<TelegramConfiguration> configurations, IRepository<AuditLog> audit,
    IUnitOfWork work, ITelegramBotClient bot, TelegramConnection connection) : ITelegramSettingsService
{
    public async Task<TelegramSettingsView> GetAsync(CancellationToken token) => View(connection.Resolve(await FindAsync(token) ?? TelegramConfiguration.Create()));

    public async Task<TelegramSettingsView> SaveAsync(TelegramSettingsRequest request, AuthenticatedUser actor, CancellationToken token)
    {
        var existing = await FindAsync(token);
        var config = existing ?? TelegramConfiguration.Create();
        var effective = connection.Resolve(config);
        var before = View(effective);
        config.ConfigureProxy(request.ProxyEnabled, request.ProxyAddress);
        config.ConfigureNotifications(request.Announce, request.Polls, request.Results, request.Highlights);
        config.SetEnabled(request.Enabled, effective.ProtectedBotToken is not null && effective.ChatId.HasValue);
        if (existing is null) configurations.Add(config);
        var after = View(connection.Resolve(config));
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Configured, AuditResource.Telegram, config.Id.ToString(), "Telegram",
            JsonSerializer.Serialize(before), JsonSerializer.Serialize(after)));
        await work.SaveChangesAsync(token);
        return after;
    }

    public async Task<TelegramTestResult> TestAsync(bool sendMessage, CancellationToken token)
    {
        var config = connection.Resolve(await FindAsync(token) ?? TelegramConfiguration.Create());
        if (config.ProtectedBotToken is null || sendMessage && config.ChatId is null) return new(false);
        var result = sendMessage ? await bot.SendAsync(config, TelegramCopy.TestMessage, token)
            : await bot.CallAsync(config, "getMe", new { }, token);
        var name = !sendMessage && result is { ValueKind: JsonValueKind.Object } botUser &&
            botUser.TryGetProperty("username", out var username) ? username.GetString() : null;
        return new(result.HasValue, name);
    }

    private Task<TelegramConfiguration?> FindAsync(CancellationToken token) => configurations.FindAsync([TelegramConfiguration.SingletonId], token);

    private static TelegramSettingsView View(TelegramConfiguration config) => new(config.IsEnabled, config.ProtectedBotToken is not null,
        config.ChatId?.ToString(CultureInfo.InvariantCulture), config.ProxyEnabled, config.ProxyAddress,
        config.AnnounceTournaments, config.NotifyParticipation, config.PublishResults, config.PublishHighlights);
}
