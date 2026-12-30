using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramTournamentPublisher(ApplicationDbContext db, IRepository<Tournament> tournaments, ITelegramBotClient bot)
{
    public async Task PublishAsync(TelegramConfiguration config, CancellationToken token)
    {
        if (!config.ChatId.HasValue) return;
        var template = $"tg2:{(config.AnnounceTournaments ? 1 : 0)}{(config.NotifyParticipation ? 1 : 0)}:";
        var messages = db.Set<TelegramTournamentMessage>();
        var ids = await db.Set<Tournament>().AsNoTracking().Where(t => t.Kind == SessionKind.Tournament && (
            (t.Status == TournamentStatus.Upcoming && !t.IsArchived && (config.AnnounceTournaments || config.NotifyParticipation || config.PublishResults || config.PublishHighlights) &&
                !messages.Any(m => m.TournamentId == t.Id)) ||
            messages.Any(m => m.TournamentId == t.Id &&
                ((t.Status == TournamentStatus.Upcoming && !t.IsArchived && (m.ChatId != config.ChatId || m.TopicId != config.TopicId || m.BotIdentity != config.BotIdentity)) ||
                (m.ChatId == config.ChatId && m.TopicId == config.TopicId && m.BotIdentity == config.BotIdentity &&
                (((m.MessageId != null || (t.Status == TournamentStatus.Upcoming && !t.IsArchived && (config.AnnounceTournaments || config.NotifyParticipation))) &&
                    (m.AnnouncementVersion != t.Version || m.AnnouncementHash == null || !m.AnnouncementHash.StartsWith(template))) ||
                (m.PollMessageId != null && !m.PollClosed) ||
                (!t.IsArchived && t.Status == TournamentStatus.Completed && (config.PublishResults && m.ResultsMessageId == null || config.PublishHighlights && m.HighlightsMessageId == null))))))))
            .OrderByDescending(t => t.Status == TournamentStatus.Upcoming).ThenByDescending(t => t.CreatedDate).ThenByDescending(t => t.CreatedTime).Select(t => t.Id).Take(100).ToArrayAsync(token);
        foreach (var id in ids)
        {
            var tournament = await tournaments.FindAsync([id], token);
            if (tournament is null) continue;
            var tracked = await messages.SingleOrDefaultAsync(m => m.TournamentId == id, token);
            if (tracked is null)
            {
                tracked = TelegramTournamentMessage.Track(id, config.ChatId.Value, config.TopicId, config.BotIdentity);
                messages.Add(tracked);
                await db.SaveChangesAsync(token);
            }
            if (tournament.Status == TournamentStatus.Upcoming && !tournament.IsArchived)
            {
                if (tracked.BotIdentity == config.BotIdentity && (tracked.ChatId != config.ChatId || tracked.TopicId != config.TopicId) &&
                    tracked.PollMessageId is int oldPoll && !tracked.PollClosed)
                    await bot.CallAsync(config, "stopPoll", new { chat_id = tracked.ChatId, message_id = oldPoll }, token);
                tracked.SetDestination(config.ChatId.Value, config.TopicId, config.BotIdentity);
            }
            if (tracked.ChatId != config.ChatId || tracked.TopicId != config.TopicId || tracked.BotIdentity != config.BotIdentity) continue;
            if (tracked.PollMessageId is int oldMessage && !tracked.PollClosed &&
                await bot.CallAsync(config, "stopPoll", new { chat_id = config.ChatId, message_id = oldMessage }, token) is not null)
                tracked.ClosePoll();
            if (tracked.MessageId.HasValue || (tournament.Status == TournamentStatus.Upcoming && !tournament.IsArchived &&
                (config.AnnounceTournaments || config.NotifyParticipation)))
                await AnnounceAsync(config, tournament, tracked, template, token);
            if (!tournament.IsArchived && tournament.Status == TournamentStatus.Completed)
            {
                if (config.PublishResults && tracked.ResultsMessageId is null) await PublishResultsAsync(config, tournament, tracked, token);
                if (config.PublishHighlights && tracked.HighlightsMessageId is null) await PublishHighlightsAsync(config, tournament, tracked, token);
            }
            await db.SaveChangesAsync(token);
            db.ChangeTracker.Clear();
        }
    }

    private static readonly CultureInfo Persian = CultureInfo.GetCultureInfo("fa-IR");

    private async Task AnnounceAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked,
        string template, CancellationToken token)
    {
        var accepting = config.NotifyParticipation && tournament.Status == TournamentStatus.Upcoming && !tournament.IsArchived;
        var ready = tournament.Participants.Count(p => p.Status == ParticipantStatus.Ready);
        var withdrawn = tournament.Participants.Count(p => p.Status == ParticipantStatus.Withdrawn);
        var text = $"⚔️ {Limit(tournament.Name, 256)}";
        if (config.AnnounceTournaments)
        {
            var scheduled = tournament.ScheduledDate.ToDateTime(tournament.ScheduledTime);
            var maps = string.Join('\n', tournament.Maps.OrderBy(m => m.Order).Select(m => $"• {m.MapName}"));
            text = $"🔥 مسابقه این هفته کورلئون‌مچ\n\n{text}\n\n" +
                $"📅 زمان: {PersianDigits(scheduled.ToString("dddd، d MMMM yyyy 'ساعت' HH:mm", Persian))} (UTC)\n\n" +
                $"🗺 نقشه‌ها:\n{maps}\n\n👥 ظرفیت: {Number(tournament.Capacity)} بازیکن\n" +
                $"🎯 فرمت: {Number(tournament.Configuration.Rounds)} راند در هر نقشه | " +
                $"تعویض سمت بعد از راند {Number(tournament.Configuration.SwitchAfter)}";
        }
        if (config.NotifyParticipation)
        {
            text += $"\n\n🎮 آمادگی برای مسابقه\n✅ آماده: {Number(ready)} / {Number(tournament.Capacity)}\n❌ انصراف: {Number(withdrawn)}";
            text += accepting ? "\n\nبرای اعلام آمادگی یا انصراف، حساب تلگرام خود را در پروفایل کورلئون‌مچ متصل کنید."
                : "\n\nثبت آمادگی و انصراف بسته است.";
        }

        var keyboard = accepting
            ? new[] { new[] { new { text = "✅ آماده‌ام", callback_data = "tournament:ready" },
                             new { text = "❌ انصراف", callback_data = "tournament:withdraw" } } }
            : [];
        text = Limit(text, 4000);
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{accepting}\n{text}")));
        var hash = template + digest[..(64 - template.Length)];
        var markup = new { inline_keyboard = keyboard };
        if (tracked.MessageId is int messageId)
        {
            if (tracked.AnnouncementHash == hash || await bot.CallAsync(config, "editMessageText",
                new { chat_id = config.ChatId, message_id = messageId, text, reply_markup = markup }, token) is not null)
                tracked.SetAnnouncement(messageId, hash, tournament.Version);
        }
        else if (MessageId(await bot.CallAsync(config, "sendMessage",
            new { chat_id = config.ChatId, message_thread_id = config.TopicId, text, reply_markup = markup }, token)) is int created)
            tracked.SetAnnouncement(created, hash, tournament.Version);
        await db.SaveChangesAsync(token);
    }

    private static string Number(int value) => PersianDigits(value.ToString(CultureInfo.InvariantCulture));
    private static string PersianDigits(string value) =>
        string.Concat(value.Select(character => character is >= '0' and <= '9' ? (char)('۰' + character - '0') : character));

    private async Task PublishResultsAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked, CancellationToken token)
    {
        var run = await db.Set<TournamentRun>().AsNoTracking().Where(r => r.TournamentId == tournament.Id && r.Phase == "Completed")
            .OrderByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime).FirstOrDefaultAsync(token);
        if (run is null) return;
        var scores = JsonSerializer.Deserialize<MapScore[]>(run.ResultsJson) ?? [];
        var maps = tournament.Maps.OrderBy(m => m.Order).ToArray();
        if (scores.Length != maps.Length || scores.Any(s => s.MapIndex < 0 || s.MapIndex >= maps.Length)) return;
        var alpha = scores.Count(s => s.Alpha > s.Bravo);
        var bravo = scores.Count(s => s.Bravo > s.Alpha);
        var winner = alpha == bravo ? "مساوی" : alpha > bravo ? "برد تیم آلفا" : "برد تیم براوو";
        var text = $"{tournament.Name} — {winner}\n" + string.Join('\n', scores.OrderBy(s => s.MapIndex).Select(s => $"{maps[s.MapIndex].MapName}: آلفا {Number(s.Alpha)} – {Number(s.Bravo)} براوو"));
        if (MessageId(await bot.SendAsync(config, Limit(text, 4000), token)) is int messageId) tracked.SetResults(messageId);
        await db.SaveChangesAsync(token);
    }

    private async Task PublishHighlightsAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked, CancellationToken token)
    {
        var snapshot = await db.Set<TournamentStatisticsSnapshot>().AsNoTracking().Where(s => s.TournamentId == tournament.Id)
            .OrderByDescending(s => s.CreatedDate).ThenByDescending(s => s.CreatedTime).FirstOrDefaultAsync(token);
        if (snapshot is null) return;
        var report = JsonSerializer.Deserialize<TournamentStatisticsReport>(snapshot.ReportJson);
        if (report is null || report.SourceRevisions.Count < tournament.Maps.Count || report.Maps.Count != tournament.Maps.Count) return;
        var awards = report.Awards.Where(a => a.Metric.Status == "Complete" && a.Winners.Count > 0)
            .Select(a => $"{AwardName(a.Key)}: {string.Join(", ", a.Winners.Select(w => w.Name))}").ToArray();
        if (awards.Length == 0) return;
        if (MessageId(await bot.SendAsync(config, Limit($"{tournament.Name} — برترین‌ها\n" + string.Join('\n', awards), 4000), token)) is int messageId)
            tracked.SetHighlights(messageId);
        await db.SaveChangesAsync(token);
    }

    private static int? MessageId(JsonElement? response) => response is { ValueKind: JsonValueKind.Object } result &&
        result.TryGetProperty("message_id", out var id) && id.TryGetInt32(out var value) && value > 0 ? value : null;
    private static string Limit(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";
    private static string AwardName(string key) => key switch
    {
        "mvp" => "ارزشمندترین بازیکن", "mostKills" => "بیشترین کشتار", "accuracy" => "بیشترین دقت", "streak" => "طولانی‌ترین رشته کشتار",
        "utility" => "آسیب تجهیزات", "clutch" => "بهترین کلاچ", _ => key
    };
    private sealed record MapScore(int MapIndex, int Alpha, int Bravo);
}
