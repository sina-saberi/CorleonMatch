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
        var messages = db.Set<TelegramTournamentMessage>();
        var ids = await db.Set<Tournament>().AsNoTracking().Where(t =>
            (t.Status == TournamentStatus.Upcoming && !t.IsArchived && (config.AnnounceTournaments || config.NotifyParticipation || config.PublishResults || config.PublishHighlights) &&
                !messages.Any(m => m.TournamentId == t.Id)) ||
            messages.Any(m => m.TournamentId == t.Id &&
                ((t.Status == TournamentStatus.Upcoming && !t.IsArchived && (m.ChatId != config.ChatId || m.TopicId != config.TopicId || m.BotIdentity != config.BotIdentity ||
                    config.NotifyParticipation && (m.PollMessageId == null || m.PollClosed || m.PollVersion != t.Version))) ||
                (m.ChatId == config.ChatId && m.TopicId == config.TopicId && m.BotIdentity == config.BotIdentity &&
                ((config.AnnounceTournaments && m.AnnouncementVersion != t.Version) ||
                (m.PollMessageId != null && !m.PollClosed && (t.Status != TournamentStatus.Upcoming || t.IsArchived || !config.NotifyParticipation)) ||
                (t.Status == TournamentStatus.Completed && (config.PublishResults && m.ResultsMessageId == null || config.PublishHighlights && m.HighlightsMessageId == null)))))))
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
            await UpdatePollAsync(config, tournament, tracked, token);
            if (config.AnnounceTournaments) await AnnounceAsync(config, tournament, tracked, token);
            if (tournament.Status == TournamentStatus.Completed)
            {
                if (config.PublishResults && tracked.ResultsMessageId is null) await PublishResultsAsync(config, tournament, tracked, token);
                if (config.PublishHighlights && tracked.HighlightsMessageId is null) await PublishHighlightsAsync(config, tournament, tracked, token);
            }
            await db.SaveChangesAsync(token);
            db.ChangeTracker.Clear();
        }
    }

    private async Task AnnounceAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked, CancellationToken token)
    {
        var text = $"{tournament.Name}\n{tournament.Status}\n{tournament.ScheduledDate:yyyy-MM-dd} {tournament.ScheduledTime:HH:mm} UTC\n" +
            $"Ready: {tournament.Participants.Count(p => p.Status == ParticipantStatus.Ready)}/{tournament.Capacity}\nMaps: {string.Join(", ", tournament.Maps.OrderBy(m => m.Order).Select(m => m.MapName))}";
        text = Limit(text, 4000);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        if (tracked.MessageId is int messageId)
        {
            if (tracked.AnnouncementHash == hash || await bot.CallAsync(config, "editMessageText", new { chat_id = config.ChatId, message_id = messageId, text }, token) is not null)
                tracked.SetAnnouncement(messageId, hash, tournament.Version);
        }
        else if (MessageId(await bot.SendAsync(config, text, token)) is int created)
            tracked.SetAnnouncement(created, hash, tournament.Version);
        await db.SaveChangesAsync(token);
    }

    private async Task UpdatePollAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked, CancellationToken token)
    {
        var question = Limit($"Participating in {tournament.Name} on {tournament.ScheduledDate:yyyy-MM-dd} {tournament.ScheduledTime:HH:mm} UTC? Only linked accounts update readiness.", 300);
        var shouldOpen = config.NotifyParticipation && tournament.Status == TournamentStatus.Upcoming && !tournament.IsArchived;
        if (tracked.PollMessageId is int previous && !tracked.PollClosed && (!shouldOpen || tracked.PollQuestion != question))
        {
            if (await bot.CallAsync(config, "stopPoll", new { chat_id = config.ChatId, message_id = previous }, token) is null) return;
            tracked.ClosePoll();
            await db.SaveChangesAsync(token);
        }
        if (!shouldOpen) return;
        if (tracked.PollMessageId is not null && !tracked.PollClosed)
        {
            tracked.ObservePollVersion(tournament.Version);
            return;
        }
        var result = await bot.CallAsync(config, "sendPoll", new { chat_id = config.ChatId, message_thread_id = config.TopicId,
            question, options = new[] { new { text = "Ready" }, new { text = "Not ready" } }, is_anonymous = false, allows_multiple_answers = false }, token);
        if (MessageId(result) is int messageId && result!.Value.TryGetProperty("poll", out var poll) && poll.TryGetProperty("id", out var id) && id.GetString() is { } pollId)
        {
            tracked.SetPoll(messageId, pollId, question, tournament.Version);
            await db.SaveChangesAsync(token);
        }
    }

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
        var winner = alpha == bravo ? "Draw" : alpha > bravo ? "Alpha wins" : "Bravo wins";
        var text = $"{tournament.Name} — {winner}\n" + string.Join('\n', scores.OrderBy(s => s.MapIndex).Select(s => $"{maps[s.MapIndex].MapName}: Alpha {s.Alpha} – {s.Bravo} Bravo"));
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
        if (MessageId(await bot.SendAsync(config, Limit($"{tournament.Name} — Highlights\n" + string.Join('\n', awards), 4000), token)) is int messageId)
            tracked.SetHighlights(messageId);
        await db.SaveChangesAsync(token);
    }

    private static int? MessageId(JsonElement? response) => response is { ValueKind: JsonValueKind.Object } result &&
        result.TryGetProperty("message_id", out var id) && id.TryGetInt32(out var value) && value > 0 ? value : null;
    private static string Limit(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";
    private static string AwardName(string key) => key switch
    {
        "mvp" => "MVP", "mostKills" => "Most kills", "accuracy" => "Best accuracy", "streak" => "Longest streak",
        "utility" => "Utility damage", "clutch" => "Best clutch", _ => key
    };
    private sealed record MapScore(int MapIndex, int Alpha, int Bravo);
}
