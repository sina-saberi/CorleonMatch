using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Pulse.Entities;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramTournamentPublisher(ApplicationDbContext db, IRepository<Tournament> tournaments, ITelegramBotClient bot,
    CorleonMatch.Infrastructure.Pulse.PulsePublicationService pulse, TelegramWebsiteLinks links)
{
    public async Task PublishAsync(TelegramConfiguration config, CancellationToken token)
    {
        if (!config.ChatId.HasValue) return;
        var linkVersion = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(links.Connect ?? "")))[..8];
        var template = $"tg3:{(config.AnnounceTournaments ? 1 : 0)}{(config.NotifyParticipation ? 1 : 0)}:{linkVersion}:";
        var messages = db.Set<TelegramTournamentMessage>();
        var resultsNeedingLinks = ResultsNeedingDemoLinks(db);
        var hasWebsiteLinks = links.Connect is not null;
        var ids = await db.Set<Tournament>().AsNoTracking().Where(t => t.Kind == SessionKind.Tournament && (
            (t.Status == TournamentStatus.Upcoming && !t.IsArchived && (config.AnnounceTournaments || config.NotifyParticipation || config.PublishResults || config.PublishHighlights) &&
                !messages.Any(m => m.TournamentId == t.Id)) ||
            messages.Any(m => m.TournamentId == t.Id &&
                ((t.Status == TournamentStatus.Upcoming && !t.IsArchived && (m.ChatId != config.ChatId || m.TopicId != config.TopicId || m.BotIdentity != config.BotIdentity)) ||
                (m.ChatId == config.ChatId && m.TopicId == config.TopicId && m.BotIdentity == config.BotIdentity &&
                (((m.MessageId != null || (t.Status == TournamentStatus.Upcoming && !t.IsArchived && (config.AnnounceTournaments || config.NotifyParticipation))) &&
                    (m.AnnouncementVersion != t.Version || m.AnnouncementHash == null || !m.AnnouncementHash.StartsWith(template))) ||
                (m.PollMessageId != null && !m.PollClosed) ||
                (!t.IsArchived && t.Status == TournamentStatus.Completed && (config.PublishResults && (m.ResultsMessageId == null || hasWebsiteLinks && resultsNeedingLinks.Contains(t.Id)) || config.PublishHighlights && m.HighlightsMessageId == null))))))))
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
                if (config.PublishResults) await PublishResultsAsync(config, tournament, tracked, token);
                if (config.PublishHighlights && tracked.HighlightsMessageId is null) await PublishHighlightsAsync(config, tournament, tracked, token);
            }
            await db.SaveChangesAsync(token);
            db.ChangeTracker.Clear();
        }
    }

    internal static IQueryable<Guid?> ResultsNeedingDemoLinks(ApplicationDbContext db)
    {
        var recordedMaps = from map in db.Set<MapMatch>()
            join capture in db.Set<MatchCapture>() on map.Id equals capture.MapMatchId
            join artifact in db.Set<MatchArtifact>() on capture.Id equals artifact.MatchCaptureId
            where artifact.Role == MatchArtifactRole.Demo && artifact.Bytes > 0
            select new { map.TournamentId, map.TournamentMapId };
        return db.Set<PulsePost>().Where(post => post.Status == "live" && post.SourceKey != null && post.SourceKey.EndsWith(":results") &&
            post.TelegramKeyboardJson != null && recordedMaps.Any(map => map.TournamentId == post.TournamentId &&
                !post.TelegramKeyboardJson.Contains(map.TournamentMapId.ToString()))).Select(post => post.TournamentId);
    }

    private async Task AnnounceAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked,
        string template, CancellationToken token)
    {
        var message = TelegramTournamentText.Announcement(config, tournament, links);
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(message.Text + "\n" + message.KeyboardJson)));
        var hash = template + digest[..(64 - template.Length)];
        if (await pulse.PublishSystemAsync(config, $"tournament:{tournament.Id:N}:announcement", tournament.Id,
            tournament.Name, message.Text, message.KeyboardJson, tracked.MessageId, token,
            tournament.CreatedDate.ToDateTime(tournament.CreatedTime)) is int messageId)
            tracked.SetAnnouncement(messageId, hash, tournament.Version);
        await db.SaveChangesAsync(token);
    }

    private async Task PublishResultsAsync(TelegramConfiguration config, Tournament tournament, TelegramTournamentMessage tracked, CancellationToken token)
    {
        var run = await db.Set<TournamentRun>().AsNoTracking().Where(r => r.TournamentId == tournament.Id && r.Phase == "Completed")
            .OrderByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime).FirstOrDefaultAsync(token);
        if (run is null) return;
        var scores = JsonSerializer.Deserialize<MapScore[]>(run.ResultsJson) ?? [];
        var maps = tournament.Maps.OrderBy(m => m.Order).ToArray();
        if (scores.Length != maps.Length || scores.Any(s => s.MapIndex < 0 || s.MapIndex >= maps.Length) || scores.Select(s => s.MapIndex).Distinct().Count() != maps.Length) return;
        var demoMaps = await (from map in db.Set<MapMatch>().AsNoTracking()
            join capture in db.Set<MatchCapture>() on map.Id equals capture.MapMatchId
            join artifact in db.Set<MatchArtifact>() on capture.Id equals artifact.MatchCaptureId
            where map.TournamentId == tournament.Id && artifact.Role == MatchArtifactRole.Demo && artifact.Bytes > 0
            select map.TournamentMapId).Distinct().Take(256).ToArrayAsync(token);
        var message = TelegramTournamentText.Results(tournament.Name, tournament.Id,
            scores.OrderBy(s => s.MapIndex).Select(s => (maps[s.MapIndex].Id, maps[s.MapIndex].MapName, s.Alpha, s.Bravo)).ToArray(), demoMaps.ToHashSet(), links);
        if (await pulse.PublishSystemAsync(config, $"tournament:{tournament.Id:N}:results", tournament.Id,
            tournament.Name + " — نتایج", message.Text, message.KeyboardJson, tracked.ResultsMessageId, token,
            run.UpdatedDate.ToDateTime(run.UpdatedTime)) is int messageId) tracked.SetResults(messageId);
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
            .Select(a => (a.Key, string.Join(", ", a.Winners.Select(w => w.Name)))).ToArray();
        if (awards.Length == 0) return;
        var completedRun = await db.Set<TournamentRun>().AsNoTracking().Where(r => r.TournamentId == tournament.Id && r.Phase == "Completed")
            .OrderByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime).FirstOrDefaultAsync(token);
        if (completedRun is null) return;
        var message = TelegramTournamentText.Highlights(tournament.Name, tournament.Id, awards, links);
        if (await pulse.PublishSystemAsync(config, $"tournament:{tournament.Id:N}:highlights", tournament.Id,
            tournament.Name + " — بهترینامون", message.Text, message.KeyboardJson, tracked.HighlightsMessageId, token,
            completedRun.UpdatedDate.ToDateTime(completedRun.UpdatedTime)) is int messageId)
            tracked.SetHighlights(messageId);
        await db.SaveChangesAsync(token);
    }
    private sealed record MapScore(int MapIndex, int Alpha, int Bravo);
}
