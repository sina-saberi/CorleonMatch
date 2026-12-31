using CorleonMatch.Application.Pulse.Models;
using CorleonMatch.Domain.Pulse.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Pulse;

internal sealed class PulseQueries(ApplicationDbContext db) : IPulseQueries
{
    public async Task<PulseViewerPage> ViewersAsync(Guid id, int page, int pageSize, CancellationToken token)
    {
        if (!await db.Set<PulsePost>().AnyAsync(post => post.Id == id, token)) throw new KeyNotFoundException();
        var viewers = from state in db.Set<PulseUserState>().AsNoTracking()
            join user in db.Users.AsNoTracking() on state.UserId equals user.Id
            where state.PulseId == id && state.SeenDate != null && state.SeenTime != null
            select new { UserId = user.Id, Name = user.DisplayName, ReadDate = state.SeenDate!.Value, ReadTime = state.SeenTime!.Value };
        var total = await viewers.CountAsync(token);
        var current = Math.Min(page, Math.Max(0, (total - 1) / pageSize));
        var items = await viewers.OrderByDescending(viewer => viewer.ReadDate).ThenByDescending(viewer => viewer.ReadTime)
            .ThenBy(viewer => viewer.UserId).Skip(current * pageSize).Take(pageSize)
            .Select(viewer => new PulseViewer(viewer.UserId, viewer.Name, viewer.ReadDate, viewer.ReadTime)).ToArrayAsync(token);
        return new(items, total, current, pageSize);
    }

    private IQueryable<PulsePost> Unread(string userId, DateTime now) => Visible(db.Set<PulsePost>().AsNoTracking(), now)
        .Where(post => !db.Set<PulseUserState>().Any(state => state.PulseId == post.Id && state.UserId == userId && state.SeenDate != null));

    public async Task<IReadOnlyList<Guid>> UnreadIdsAsync(string userId, DateTime now, int skip, int take, CancellationToken token) =>
        await Unread(userId, now).OrderBy(post => post.Id).Select(post => post.Id).Skip(skip).Take(take).ToArrayAsync(token);

    internal static IQueryable<PulsePost> Visible(IQueryable<PulsePost> query, DateTime now)
    {
        var date = DateOnly.FromDateTime(now); var time = TimeOnly.FromDateTime(now);
        return query.Where(p => p.Website && (p.Status == "live" || p.Status == "closed") && p.PublicationDate != null &&
            (p.PublicationDate < date || p.PublicationDate == date && p.PublicationTime <= time) &&
            (p.Type == "poll" || p.ClosingDate == null || p.ClosingDate > date || p.ClosingDate == date && p.ClosingTime > time));
    }
    public async Task<PulseCatalog> CatalogAsync(string userId, bool administration, string? search, string? type, string? status, bool oldest, int page, int pageSize, CancellationToken token)
    {
        var all = administration ? db.Set<PulsePost>().AsNoTracking() : Visible(db.Set<PulsePost>().AsNoTracking(), DateTime.UtcNow);
        var counts = new PulseCounts(await all.CountAsync(token), await all.CountAsync(p => p.Status == "live", token),
            administration ? await all.CountAsync(p => p.Status == "draft", token) : 0, administration ? await all.CountAsync(p => p.Status == "scheduled", token) : 0);
        var filtered = all;
        if (!string.IsNullOrWhiteSpace(search)) { var term = search.Trim().ToLower(); filtered = filtered.Where(p => p.Title.ToLower().Contains(term) || p.SummaryText.ToLower().Contains(term)); }
        if (type is not (null or "" or "all")) filtered = filtered.Where(p => p.Type == type);
        if (status is not (null or "" or "all")) filtered = filtered.Where(p => p.Status == status);
        var total = await filtered.CountAsync(token);
        var current = Math.Min(page, Math.Max(0, (total - 1) / pageSize));
        var ordered = oldest ? filtered.OrderBy(p => p.PublicationDate ?? p.CreatedDate).ThenBy(p => p.PublicationTime ?? p.CreatedTime).ThenBy(p => p.Id)
            : filtered.OrderByDescending(p => p.PublicationDate ?? p.CreatedDate).ThenByDescending(p => p.PublicationTime ?? p.CreatedTime).ThenBy(p => p.Id);
        var posts = await ordered.Skip(current * pageSize).Take(pageSize).ToArrayAsync(token);
        return new(await MapAsync(posts, userId, administration, token), total, current, pageSize, counts);
    }
    public async Task<PulseView> DetailAsync(Guid id, string userId, bool administration, CancellationToken token)
    {
        var query = db.Set<PulsePost>().AsNoTracking();
        if (!administration) query = Visible(query, DateTime.UtcNow);
        var post = await query.SingleOrDefaultAsync(p => p.Id == id, token) ?? throw new KeyNotFoundException();
        return (await MapAsync([post], userId, administration, token))[0];
    }
    public async Task<PulseInbox> InboxAsync(string userId, CancellationToken token)
    {
        var now = DateTime.UtcNow; var date = DateOnly.FromDateTime(now); var time = TimeOnly.FromDateTime(now);
        var visible = Visible(db.Set<PulsePost>().AsNoTracking(), now);
        var latest = await visible.OrderByDescending(p => p.PublicationDate).ThenByDescending(p => p.PublicationTime).ThenBy(p => p.Id).Take(5).ToArrayAsync(token);
        var states = db.Set<PulseUserState>();
        var automatic = await visible.Where(p => p.AutoOpen && p.Status == "live" &&
            (p.ClosingDate == null || p.ClosingDate > date || p.ClosingDate == date && p.ClosingTime > time) &&
            !states.Any(s => s.PulseId == p.Id && s.UserId == userId && (s.SeenDate != null || s.DismissedDate != null)))
            .OrderByDescending(p => p.PublicationDate).ThenByDescending(p => p.PublicationTime).Take(20).ToArrayAsync(token);
        var mapped = await MapAsync(latest.Concat(automatic).DistinctBy(p => p.Id).ToArray(), userId, false, token);
        var lookup = mapped.ToDictionary(p => p.Id);
        return new(latest.Select(p => lookup[p.Id]).ToArray(), automatic.Select(p => lookup[p.Id]).ToArray(), await Unread(userId, now).CountAsync(token));
    }
    private async Task<PulseView[]> MapAsync(PulsePost[] posts, string userId, bool administration, CancellationToken token)
    {
        if (posts.Length == 0) return [];
        var ids = posts.Select(p => p.Id).ToArray();
        var states = await db.Set<PulseUserState>().AsNoTracking().Where(s => ids.Contains(s.PulseId) && s.UserId == userId).ToDictionaryAsync(s => s.PulseId, token);
        var reads = await db.Set<PulseUserState>().AsNoTracking().Where(s => ids.Contains(s.PulseId) && s.SeenDate != null).GroupBy(s => s.PulseId).Select(g => new { Id = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count, token);
        var votes = await db.Set<PulseVote>().AsNoTracking().Where(v => ids.Contains(v.PulseId)).GroupBy(v => new { v.PulseId, v.OptionId, v.Channel }).Select(g => new { g.Key.PulseId, g.Key.OptionId, g.Key.Channel, Count = g.Count() }).ToArrayAsync(token);
        var ownVotes = await db.Set<PulseVote>().AsNoTracking().Where(v => ids.Contains(v.PulseId) && v.UserId == userId).ToDictionaryAsync(v => v.PulseId, v => v.OptionId, token);
        var deliveries = administration ? await db.Set<PulseDelivery>().AsNoTracking().Where(d => ids.Contains(d.PulseId)).ToArrayAsync(token) : [];
        var now = DateTime.UtcNow;
        return posts.Select(post => {
            states.TryGetValue(post.Id, out var state);
            var counts = votes.Where(v => v.PulseId == post.Id).ToArray();
            var channel = deliveries.Where(d => d.PulseId == post.Id).OrderByDescending(d => d.UpdatedDate).ThenByDescending(d => d.UpdatedTime).ToArray();
            var status = post.Status == "live" && post.Type == "poll" && !post.CanVote(now) ? "closed" : post.Status;
            return new PulseView(post.Id, post.Version, post.Type, status, post.Title, post.SummaryJson, post.SummaryText,
                post.Website, post.Telegram, post.AutoOpen, post.AllowVoteChanges, post.PublicationDate ?? post.CreatedDate, post.PublicationTime ?? post.CreatedTime,
                post.ClosingDate, post.ClosingTime, post.Options.OrderBy(o => o.Order).Select(o => new PulseOptionView(o.Id, o.Text, counts.Where(v => v.OptionId == o.Id).Sum(v => v.Count))).ToArray(),
                administration ? reads.GetValueOrDefault(post.Id) : 0, counts.Sum(v => v.Count), administration ? counts.Where(v => v.Channel == "website").Sum(v => v.Count) : 0,
                administration ? counts.Where(v => v.Channel == "telegram").Sum(v => v.Count) : 0, state?.SeenDate is not null, state?.DismissedDate is not null,
                ownVotes.TryGetValue(post.Id, out var answer) ? answer : null,
                !post.Telegram ? "disabled" : channel.FirstOrDefault()?.Status ?? (post.Status is "draft" or "scheduled" ? "pending" : "queued"),
                channel.Select(d => new PulseDeliveryView(d.Id, d.Status, d.Attempts, d.ErrorCode, d.UpdatedDate, d.UpdatedTime)).ToArray(), post.SourceKey, post.TournamentId);
        }).ToArray();
    }
}
