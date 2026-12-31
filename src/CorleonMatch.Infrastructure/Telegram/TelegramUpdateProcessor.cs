using System.Globalization;
using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Pulse.Entities;
using CorleonMatch.Application.Pulse;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramUpdateProcessor(ApplicationDbContext db, TelegramLinkService links, ITelegramBotClient bot,
    UserManager<ApplicationUser> users, IRepository<Player> players, IRepository<Tournament> tournaments,
    IRepository<AuditLog> audit, IUnitOfWork work, IEnumerable<ITournamentChangeNotification> notifications,
    IRepository<PulsePost> pulsePosts, IRepository<PulseVote> pulseVotes, TelegramConnection connection, TelegramWebsiteLinks websiteLinks)
{
    public async Task ProcessAsync(TelegramConfiguration observed, JsonElement update, CancellationToken token)
    {
        if (!update.TryGetProperty("update_id", out var identifier) || !identifier.TryGetInt64(out var updateId) || updateId < 0 || updateId == long.MaxValue) return;
        var stored = await db.Set<TelegramConfiguration>().FindAsync([TelegramConfiguration.SingletonId], token);
        if (stored is null) return;
        var config = connection.Resolve(stored);
        if (config?.IsEnabled != true || config.ProtectedBotToken != observed.ProtectedBotToken || updateId < config.NextUpdateId) return;
        stored.TrackBotIdentity(config.BotIdentity);
        stored.AcknowledgeUpdate(updateId);
        Guid? changed = null;
        string? linkedChat = null;
        string? callbackId = null;
        string? callbackError = null;
        bool linked = false;
        try
        {
            if (update.TryGetProperty("message", out var message) && TryPrivateLink(message, out linkedChat, out var code, out var name))
                linked = await links.RedeemAsync(code!, linkedChat!, name, token);
            else if (update.TryGetProperty("callback_query", out var callback) &&
                callback.TryGetProperty("id", out var callbackIdentifier) && callbackIdentifier.GetString() is { } id)
            {
                callbackId = id;
                (changed, callbackError) = await ApplyCallbackAsync(config, callback, token);
            }
            await db.SaveChangesAsync(token);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or UnauthorizedAccessException or KeyNotFoundException)
        {
            // A rejected domain operation may have made tracked changes before validation failed.
            // Discard them and only acknowledge the rejected update.
            db.ChangeTracker.Clear();
            stored = await db.Set<TelegramConfiguration>().FindAsync([TelegramConfiguration.SingletonId], token);
            if (stored is null) return;
            config = connection.Resolve(stored);
            if (config?.IsEnabled != true || config.ProtectedBotToken != observed.ProtectedBotToken) return;
            stored.TrackBotIdentity(config.BotIdentity);
            stored.AcknowledgeUpdate(updateId);
            await db.SaveChangesAsync(token);
            if (callbackId is null) return;
            changed = null;
            var pulseVote = update.TryGetProperty("callback_query", out var rejectedCallback) && rejectedCallback.TryGetProperty("data", out var rejectedData) &&
                rejectedData.ValueKind == JsonValueKind.String && rejectedData.GetString()!.StartsWith("pulse:vote:", StringComparison.Ordinal);
            callbackError = pulseVote ? TelegramCopy.VoteRejected
                : TelegramCopy.ParticipationRejected;
        }
        if (callbackId is not null)
            await bot.CallAsync(config, "answerCallbackQuery", new { callback_query_id = callbackId,
                text = callbackError ?? (IsPulseVote(update) ? TelegramCopy.VoteSaved : TelegramCopy.ParticipationSaved), show_alert = callbackError is not null }, token);
        if (changed.HasValue)
            foreach (var notification in notifications) await notification.ChangedAsync(changed.Value);
        if (linkedChat is not null)
            await bot.CallAsync(config, "sendMessage", new { chat_id = linkedChat, text = linked ? TelegramCopy.Connected : TelegramCopy.InvalidLink,
                reply_markup = new { inline_keyboard = !linked && websiteLinks.Connect is { } url ? new[] { new[] { new { text = TelegramCopy.ConnectLabel, url } } } : [] } }, token);
    }

    private async Task<(Guid? TournamentId, string? Error)> ApplyCallbackAsync(TelegramConfiguration config, JsonElement callback, CancellationToken token)
    {
        if (callback.TryGetProperty("data", out var pulseData) && pulseData.ValueKind == JsonValueKind.String && pulseData.GetString()!.StartsWith("pulse:vote:", StringComparison.Ordinal))
            return (null, await ApplyPulseCallbackAsync(config, callback, pulseData.GetString()!, token));
        const string closed = TelegramCopy.OldTournamentButton;
        if (!config.NotifyParticipation || !callback.TryGetProperty("data", out var payload) ||
            payload.GetString() is not ("tournament:ready" or "tournament:withdraw") ||
            !callback.TryGetProperty("from", out var sender) || !sender.TryGetProperty("id", out var id) || !id.TryGetInt64(out var telegramId) || telegramId <= 0 ||
            !callback.TryGetProperty("message", out var message) || !message.TryGetProperty("message_id", out var messageId) ||
            !messageId.TryGetInt32(out var postedId) || !message.TryGetProperty("chat", out var chat) ||
            !chat.TryGetProperty("id", out var chatId) || !chatId.TryGetInt64(out var postedChat) || postedChat != config.ChatId)
            return (null, closed);
        var reference = await db.Set<TelegramTournamentMessage>().AsNoTracking().SingleOrDefaultAsync(m => m.MessageId == postedId &&
            m.ChatId == postedChat && m.TopicId == config.TopicId && m.BotIdentity == config.BotIdentity, token);
        if (reference is null) return (null, closed);
        var externalId = telegramId.ToString(CultureInfo.InvariantCulture);
        var account = await db.ConnectedAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.Provider == ConnectedAccountProvider.Telegram && a.ExternalId == externalId, token);
        if (account is null) return (null, ConnectionHint());
        var user = await users.FindByIdAsync(account.UserId);
        if (user is null || user.IsDisabled) return (null, TelegramCopy.ParticipationUnavailable);
        var tournament = await tournaments.FindAsync([reference.TournamentId], token);
        if (tournament is null) return (null, closed);
        var actor = await IdentityService.DescribeAsync(user, users, db);
        var action = payload.GetString() == "tournament:ready" ? "ready" : "notReady";
        return (await ChangeMyParticipationHandler.ApplyAsync(new(tournament.Id, tournament.Version, action),
            actor, players, tournaments, audit, work, token), null);
    }

    private async Task<string?> ApplyPulseCallbackAsync(TelegramConfiguration config, JsonElement callback, string payload, CancellationToken token)
    {
        const string closed = TelegramCopy.ClosedPoll;
        if (!Guid.TryParseExact(payload[11..], "N", out var optionId) ||
            !callback.TryGetProperty("from", out var sender) || !sender.TryGetProperty("id", out var senderId) || !senderId.TryGetInt64(out var telegramId) || telegramId <= 0 ||
            !callback.TryGetProperty("message", out var message) || !message.TryGetProperty("message_id", out var messageId) || !messageId.TryGetInt32(out var postedId) ||
            !message.TryGetProperty("chat", out var chat) || !chat.TryGetProperty("id", out var chatId) || !chatId.TryGetInt64(out var postedChat) || postedChat != config.ChatId) return closed;
        var option = await db.Set<PulseOption>().AsNoTracking().SingleOrDefaultAsync(o => o.Id == optionId, token);
        if (option is null || !await db.Set<PulseDelivery>().AnyAsync(d => d.PulseId == option.PulseId && d.MessageId == postedId && d.ChatId == postedChat && d.TopicId == config.TopicId && d.BotIdentity == config.BotIdentity && d.Status == "sent", token)) return closed;
        var externalId = telegramId.ToString(CultureInfo.InvariantCulture);
        var account = await db.ConnectedAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.Provider == ConnectedAccountProvider.Telegram && a.ExternalId == externalId, token);
        if (account is null) return ConnectionHint();
        var user = await users.FindByIdAsync(account.UserId);
        if (user is null || user.IsDisabled) return TelegramCopy.VotingUnavailable;
        await VotePulseHandler.ApplyAsync(new(option.PulseId, optionId), await IdentityService.DescribeAsync(user, users, db), "telegram", pulsePosts, pulseVotes, work, token);
        return null;
    }

    private string ConnectionHint() => websiteLinks.Connect is { } url ? TelegramCopy.NotConnected + "\n" + url : TelegramCopy.NotConnected;
    private static bool IsPulseVote(JsonElement update) => update.TryGetProperty("callback_query", out var callback) && callback.TryGetProperty("data", out var data) &&
        data.ValueKind == JsonValueKind.String && data.GetString()!.StartsWith("pulse:vote:", StringComparison.Ordinal);

    private static bool TryPrivateLink(JsonElement message, out string? chatId, out string? code, out string? name)
    {
        chatId = code = name = null;
        if (!message.TryGetProperty("chat", out var chat) || !chat.TryGetProperty("type", out var type) || type.GetString() != "private" ||
            !chat.TryGetProperty("id", out var id) || !id.TryGetInt64(out var chatNumber) || chatNumber <= 0 ||
            !message.TryGetProperty("from", out var sender) || !sender.TryGetProperty("id", out var userId) || !userId.TryGetInt64(out var telegramId) || telegramId != chatNumber ||
            !message.TryGetProperty("text", out var text) || text.GetString() is not { } content || !content.StartsWith("/start ", StringComparison.Ordinal)) return false;
        code = content[7..].Trim();
        chatId = telegramId.ToString(CultureInfo.InvariantCulture);
        if (sender.TryGetProperty("username", out var username) && username.GetString() is { } handle) name = "@" + handle;
        return true;
    }
}
