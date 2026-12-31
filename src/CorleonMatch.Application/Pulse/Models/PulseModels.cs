namespace CorleonMatch.Application.Pulse.Models;

public sealed record PulseEditor(string Type, string Title, string SummaryJson, bool Website, bool Telegram, bool AutoOpen,
    bool AllowVoteChanges, IReadOnlyList<string> Answers, DateOnly? ClosingDate, TimeOnly? ClosingTime, Guid? Version);
public sealed record PulsePublication(Guid Version, DateOnly? Date = null, TimeOnly? Time = null);
public sealed record PulseVersion(Guid Version);
public sealed record PulseReadRequest(bool Dismiss = false);
public sealed record PulseVoteRequest(Guid OptionId);
public sealed record PulseRetryRequest(bool ConfirmUncertain = false);
public sealed record PulseOptionView(Guid Id, string Text, int Votes);
public sealed record PulseDeliveryView(Guid Id, string Status, int Attempts, string? ErrorCode,
    DateOnly UpdatedDate, TimeOnly UpdatedTime);
public sealed record PulseView(Guid Id, Guid Version, string Type, string Status, string Title, string SummaryJson,
    string SummaryText, bool Website, bool Telegram, bool AutoOpen, bool AllowVoteChanges,
    DateOnly Date, TimeOnly Time, DateOnly? ClosingDate, TimeOnly? ClosingTime,
    IReadOnlyList<PulseOptionView> Answers, int Views, int Votes, int WebsiteVotes, int TelegramVotes,
    bool Seen, bool Dismissed, Guid? AnswerId, string TelegramStatus, IReadOnlyList<PulseDeliveryView> Deliveries,
    string? SourceKey, Guid? TournamentId);
public sealed record PulseCounts(int Total, int Live, int Drafts, int Scheduled);
public sealed record PulseCatalog(IReadOnlyList<PulseView> Items, int Total, int Page, int PageSize, PulseCounts Counts);
public sealed record PulseInbox(IReadOnlyList<PulseView> Items, IReadOnlyList<PulseView> Automatic, int Unseen);
public sealed record PulseViewer(string UserId, string Name, DateOnly ReadDate, TimeOnly ReadTime);
public sealed record PulseViewerPage(IReadOnlyList<PulseViewer> Items, int Total, int Page, int PageSize);

public interface IPulseQueries
{
    Task<PulseCatalog> CatalogAsync(string userId, bool administration, string? search, string? type, string? status,
        bool oldest, int page, int pageSize, CancellationToken token);
    Task<PulseView> DetailAsync(Guid id, string userId, bool administration, CancellationToken token);
    Task<PulseInbox> InboxAsync(string userId, CancellationToken token);
    Task<IReadOnlyList<Guid>> UnreadIdsAsync(string userId, DateTime now, int skip, int take, CancellationToken token);
    Task<PulseViewerPage> ViewersAsync(Guid id, int page, int pageSize, CancellationToken token);
}
