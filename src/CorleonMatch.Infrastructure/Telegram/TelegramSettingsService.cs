using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Telegram.Entities;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramSettingsService(IRepository<TelegramConfiguration> configurations, IRepository<AuditLog> audit,
    IUnitOfWork work, ITelegramBotClient bot) : ITelegramSettingsService
{
    public async Task<TelegramSettingsView> GetAsync(CancellationToken token) => View(await FindAsync(token) ?? TelegramConfiguration.Create());

    public async Task<TelegramSettingsView> SaveAsync(TelegramSettingsRequest request, AuthenticatedUser actor, CancellationToken token)
    {
        var existing = await FindAsync(token);
        var config = existing ?? TelegramConfiguration.Create();
        var before = View(config);
        var chat = ParseLong(request.ChatId);
        var topic = ParseLong(request.TopicId);
        if (topic is < 1 or > int.MaxValue || request.ClearToken && !string.IsNullOrWhiteSpace(request.BotToken))
            throw new ArgumentException("Invalid Telegram settings.");
        var newToken = request.BotToken?.Trim();
        if (!string.IsNullOrEmpty(newToken) && (newToken.Length > 150 || !Regex.IsMatch(newToken, @"\A[0-9]{1,20}:[A-Za-z0-9_-]{20,128}\z")))
            throw new ArgumentException("Invalid bot token format.");
        config.SetEnabled(false);
        config.ConfigureDestination(chat, (int?)topic);
        config.ConfigureProxy(request.ProxyEnabled, request.ProxyAddress);
        if (request.ClearToken) config.ClearBotToken();
        else if (!string.IsNullOrEmpty(newToken)) config.SetProtectedBotToken(bot.ProtectToken(newToken), newToken.Split(':', 2)[0]);
        config.ConfigureNotifications(request.Announce, request.Polls, request.Results, request.Highlights);
        config.SetEnabled(request.Enabled);
        if (existing is null) configurations.Add(config);
        else configurations.Update(config);
        var after = View(config);
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Configured, AuditResource.Telegram, config.Id.ToString(), "Telegram",
            JsonSerializer.Serialize(before), JsonSerializer.Serialize(after)));
        await work.SaveChangesAsync(token);
        return after;
    }

    public async Task<TelegramTestResult> TestAsync(bool sendMessage, CancellationToken token)
    {
        var config = await FindAsync(token);
        if (config?.ProtectedBotToken is null || sendMessage && config.ChatId is null) return new(false);
        var result = sendMessage ? await bot.SendAsync(config, "CorleonMatch connection test.", token)
            : await bot.CallAsync(config, "getMe", new { }, token);
        var name = !sendMessage && result is { ValueKind: JsonValueKind.Object } botUser &&
            botUser.TryGetProperty("username", out var username) ? username.GetString() : null;
        return new(result.HasValue, name);
    }

    private Task<TelegramConfiguration?> FindAsync(CancellationToken token) => configurations.FindAsync([TelegramConfiguration.SingletonId], token);

    private static long? ParseLong(string? value) => string.IsNullOrWhiteSpace(value) ? null :
        long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : throw new ArgumentException("Invalid Telegram identifier.");

    private static TelegramSettingsView View(TelegramConfiguration config) => new(config.IsEnabled, config.ProtectedBotToken is not null,
        config.ChatId?.ToString(CultureInfo.InvariantCulture), config.TopicId?.ToString(CultureInfo.InvariantCulture), config.ProxyEnabled, config.ProxyAddress,
        config.AnnounceTournaments, config.NotifyParticipation, config.PublishResults, config.PublishHighlights);
}
