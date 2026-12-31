using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CorleonMatch.Application.Pulse;
using CorleonMatch.Domain.Pulse.Entities;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CorleonMatch.Infrastructure.Pulse;

internal sealed class PulsePublicationService(ApplicationDbContext db, ITelegramBotClient bot, IConfiguration settings,
    ILogger<PulsePublicationService> logger, TimeProvider? clock = null)
{
    private DateTime UtcNow => (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
    public async Task AdvanceAsync(CancellationToken token)
    {
        var now = UtcNow; var date = DateOnly.FromDateTime(now); var time = TimeOnly.FromDateTime(now);
        var due = await db.Set<PulsePost>().Where(p =>
            p.Status == "scheduled" && (p.PublicationDate < date || p.PublicationDate == date && p.PublicationTime <= time) ||
            p.Status == "live" && p.ClosingDate != null && (p.ClosingDate < date || p.ClosingDate == date && p.ClosingTime <= time))
            .OrderBy(p => p.UpdatedDate).ThenBy(p => p.UpdatedTime).Take(100).ToArrayAsync(token);
        foreach (var post in due) post.Advance(now);
        var cutoff = now.AddDays(-1); var cutoffDate = DateOnly.FromDateTime(cutoff); var cutoffTime = TimeOnly.FromDateTime(cutoff);
        var expired = await (from delivery in db.Set<PulseDelivery>()
            join post in db.Set<PulsePost>() on delivery.PulseId equals post.Id
            where delivery.MessageId == null && (delivery.Status == "pending" || delivery.Status == "failed") &&
                (post.PublicationDate < cutoffDate || post.PublicationDate == cutoffDate && post.PublicationTime <= cutoffTime)
            orderby delivery.UpdatedDate, delivery.UpdatedTime
            select delivery).Take(100).ToArrayAsync(token);
        foreach (var delivery in expired) delivery.Expire(now);
        await db.SaveChangesAsync(token);
    }

    public async Task<int?> PublishSystemAsync(TelegramConfiguration config, string key, Guid tournamentId,
        string title, string text, string keyboard, int? knownMessageId, CancellationToken token, DateTime? publishedAt = null)
    {
        var content = PulseContent.Plain(text);
        var post = await db.Set<PulsePost>().SingleOrDefaultAsync(p => p.SourceKey == key, token);
        if (post is null)
        {
            post = PulsePost.System(key, tournamentId, title.Length > 180 ? title[..180] : title, content.Json, content.Text, text, keyboard, publishedAt ?? UtcNow);
            db.Add(post);
        }
        else post.SynchronizeSystem(title.Length > 180 ? title[..180] : title, content.Json, content.Text, text, keyboard, UtcNow);
        if (publishedAt.HasValue) post.PreserveSystemPublication(publishedAt.Value);
        await db.SaveChangesAsync(token);
        return await DeliverAsync(config, post, knownMessageId, token);
    }

    public async Task DispatchAsync(TelegramConfiguration config, CancellationToken token)
    {
        if (!config.IsEnabled || !config.ChatId.HasValue || config.ProtectedBotToken is null) return;
        var destination = Destination(config);
        var deliveries = db.Set<PulseDelivery>();
        var ids = await db.Set<PulsePost>().AsNoTracking().Where(p => p.Telegram && (p.Status == "live" || p.Status == "closed") &&
            (p.SourceKey == null || deliveries.Any(d => d.PulseId == p.Id && d.Destination == destination)) &&
            !deliveries.Any(d => d.PulseId == p.Id && d.Destination == destination &&
                (d.Status == "sent" && d.SentContentVersion == p.ContentVersion || d.Status == "uncertain" || d.Status == "expired" || d.Status == "failed" && d.Attempts >= 5)))
            .OrderBy(p => p.UpdatedDate).ThenBy(p => p.UpdatedTime).Select(p => p.Id).Take(50).ToArrayAsync(token);
        foreach (var id in ids)
        {
            var post = await db.Set<PulsePost>().FindAsync([id], token);
            if (post is not null) await DeliverAsync(config, post, null, token);
        }
    }

    private async Task<int?> DeliverAsync(TelegramConfiguration config, PulsePost post, int? knownMessageId, CancellationToken token)
    {
        if (!config.IsEnabled || !config.ChatId.HasValue || config.ProtectedBotToken is null || post.Status is not ("live" or "closed")) return null;
        var now = UtcNow;
        if (post.PublicationDate?.ToDateTime(post.PublicationTime!.Value) > now || post.Type == "announcement" && post.ClosingDate?.ToDateTime(post.ClosingTime!.Value) <= now) return null;
        var destination = Destination(config);
        var delivery = await db.Set<PulseDelivery>().SingleOrDefaultAsync(d => d.PulseId == post.Id && d.Destination == destination, token);
        if (delivery is null)
        {
            delivery = PulseDelivery.Create(post.Id, destination, config.ChatId.Value, config.TopicId, config.BotIdentity, knownMessageId, now);
            db.Add(delivery); await db.SaveChangesAsync(token);
        }
        if (delivery.Status == "sending")
        {
            if (delivery.UpdatedDate.ToDateTime(delivery.UpdatedTime) < now.AddMinutes(-2))
            { delivery.Failed(true, "interrupted_send", now); await db.SaveChangesAsync(token); }
            return null;
        }
        if (!delivery.MessageId.HasValue && post.TelegramDeliveryExpired(now))
        {
            delivery.Expire(now);
            await db.SaveChangesAsync(token);
            return null;
        }
        var (content, markup) = Message(post);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content.Text + "\n" + JsonSerializer.Serialize(content.Entities) + "\n" + JsonSerializer.Serialize(markup))));
        if (delivery.Status == "sent" && delivery.SentHash == hash)
        {
            delivery.Sent(delivery.MessageId!.Value, hash, post.ContentVersion, now);
            await db.SaveChangesAsync(token); return delivery.MessageId;
        }
        if (delivery.Status != "sent" && !delivery.Ready(now)) return null;
        delivery.Begin(now);
        await db.SaveChangesAsync(token); // Commit the claim before any external side effect.
        var arguments = new Dictionary<string, object?> { ["chat_id"] = delivery.ChatId, ["text"] = content.Text, ["entities"] = content.Entities, ["reply_markup"] = markup };
        var editing = delivery.MessageId.HasValue;
        if (editing) arguments["message_id"] = delivery.MessageId;
        else arguments["message_thread_id"] = delivery.TopicId;
        var outcome = await bot.CallWithOutcomeAsync(config, editing ? "editMessageText" : "sendMessage", arguments, token);
        var id = outcome.Result is { ValueKind: JsonValueKind.Object } response && response.TryGetProperty("message_id", out var property) && property.TryGetInt32(out var messageId) ? messageId
            : editing && outcome.ErrorCode == "not_modified" ? delivery.MessageId : null;
        if (id is > 0) delivery.Sent(id.Value, hash, post.ContentVersion, UtcNow);
        else
        {
            delivery.Failed(outcome.Uncertain || outcome.Result.HasValue, outcome.ErrorCode ?? "missing_receipt", UtcNow);
            logger.LogWarning("Pulse delivery {DeliveryId} failed with {ErrorCode} ({Status}).", delivery.Id, delivery.ErrorCode, delivery.Status);
        }
        await db.SaveChangesAsync(token);
        return delivery.Status == "sent" ? delivery.MessageId : null;
    }

    private (PulseTelegramText Content, object Markup) Message(PulsePost post)
    {
        var content = post.TelegramText is { } systemText
            ? new PulseTelegramText(systemText, []) : PulseTelegramText.Render(post.Title, post.SummaryJson);
        if (post.TelegramKeyboardJson is { } keyboard) return (content, JsonSerializer.Deserialize<JsonElement>(keyboard));
        var buttons = new List<object[]>();
        if (post.CanVote(UtcNow)) foreach (var option in post.Options.OrderBy(o => o.Order))
            buttons.Add([new { text = option.Text, callback_data = $"pulse:vote:{option.Id:N}" }]);
        var links = new TelegramWebsiteLinks(settings);
        if (post.Website && links.Pulse(post.Id) is { } pulseUrl)
            buttons.Add([new { text = TelegramCopy.WebsiteLabel, url = pulseUrl }]);
        if (post.Type == "poll" && links.Connect is { } connectUrl)
            buttons.Add([new { text = TelegramCopy.ConnectLabel, url = connectUrl }]);
        return (content, new { inline_keyboard = buttons });
    }
    private static string Destination(TelegramConfiguration config) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{config.BotIdentity ?? config.ProtectedBotToken}:{config.ChatId}:{config.TopicId}")));
}
