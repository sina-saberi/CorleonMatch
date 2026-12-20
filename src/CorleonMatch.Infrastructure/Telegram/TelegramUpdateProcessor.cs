using System.Globalization;
using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramUpdateProcessor(ApplicationDbContext db, TelegramLinkService links, ITelegramBotClient bot,
    UserManager<ApplicationUser> users, IRepository<Player> players, IRepository<Tournament> tournaments,
    IRepository<AuditLog> audit, IUnitOfWork work, IEnumerable<ITournamentChangeNotification> notifications)
{
    public async Task ProcessAsync(TelegramConfiguration observed, JsonElement update, CancellationToken token)
    {
        if (!update.TryGetProperty("update_id", out var identifier) || !identifier.TryGetInt64(out var updateId) || updateId < 0 || updateId == long.MaxValue) return;
        var config = await db.Set<TelegramConfiguration>().FindAsync([TelegramConfiguration.SingletonId], token);
        if (config?.IsEnabled != true || config.ProtectedBotToken != observed.ProtectedBotToken || updateId < config.NextUpdateId) return;
        config.AcknowledgeUpdate(updateId);
        Guid? changed = null;
        string? linkedChat = null;
        bool linked = false;
        try
        {
            if (update.TryGetProperty("message", out var message) && TryPrivateLink(message, out linkedChat, out var code, out var name))
                linked = await links.RedeemAsync(code!, linkedChat!, name, token);
            else if (config.NotifyParticipation && update.TryGetProperty("poll_answer", out var answer))
                changed = await ApplyVoteAsync(config, answer, token);
            await db.SaveChangesAsync(token);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            // A rejected domain operation may have made tracked changes before validation failed.
            // Discard them and only acknowledge the rejected update.
            db.ChangeTracker.Clear();
            config = await db.Set<TelegramConfiguration>().FindAsync([TelegramConfiguration.SingletonId], token);
            if (config?.IsEnabled != true || config.ProtectedBotToken != observed.ProtectedBotToken) return;
            config.AcknowledgeUpdate(updateId);
            await db.SaveChangesAsync(token);
            return;
        }
        if (changed.HasValue)
            foreach (var notification in notifications) await notification.ChangedAsync(changed.Value);
        if (linkedChat is not null)
            await bot.CallAsync(config, "sendMessage", new { chat_id = linkedChat, text = linked ? "CorleonMatch account linked." : "This linking request is invalid or expired. Open your CorleonMatch profile to try again." }, token);
    }

    private async Task<Guid?> ApplyVoteAsync(TelegramConfiguration config, JsonElement answer, CancellationToken token)
    {
        if (!answer.TryGetProperty("poll_id", out var poll) || poll.GetString() is not { } pollId ||
            !answer.TryGetProperty("user", out var sender) || !sender.TryGetProperty("id", out var id) || !id.TryGetInt64(out var telegramId) || telegramId <= 0 ||
            !answer.TryGetProperty("option_ids", out var options) || options.ValueKind != JsonValueKind.Array) return null;
        var reference = await db.Set<TelegramTournamentMessage>().AsNoTracking().SingleOrDefaultAsync(m => m.PollId == pollId && !m.PollClosed &&
            m.ChatId == config.ChatId && m.TopicId == config.TopicId && m.BotIdentity == config.BotIdentity, token);
        if (reference is null) return null;
        var externalId = telegramId.ToString(CultureInfo.InvariantCulture);
        var account = await db.ConnectedAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.Provider == ConnectedAccountProvider.Telegram && a.ExternalId == externalId, token);
        if (account is null) return null;
        var user = await users.FindByIdAsync(account.UserId);
        if (user is null || user.IsDisabled) return null;
        var tournament = await tournaments.FindAsync([reference.TournamentId], token);
        if (tournament is null) return null;
        var actor = await IdentityService.DescribeAsync(user, users, db);
        var votes = options.EnumerateArray().Select(v => v.GetInt32()).ToArray();
        if (votes.Length > 1 || votes.Any(v => v is not (0 or 1))) return null;
        return await ChangeMyParticipationHandler.ApplyAsync(new(tournament.Id, tournament.Version, votes.SequenceEqual([0]) ? "ready" : "notReady"),
            actor, players, tournaments, audit, work, token);
    }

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
