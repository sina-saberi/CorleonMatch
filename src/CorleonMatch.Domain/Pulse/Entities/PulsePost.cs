namespace CorleonMatch.Domain.Pulse.Entities;

public sealed class PulsePost
{
    private PulsePost() { }
    public Guid Id { get; private set; }
    public Guid Version { get; private set; }
    public Guid ContentVersion { get; private set; }
    public string Type { get; private set; } = "announcement";
    public string Status { get; private set; } = "draft";
    public string Title { get; private set; } = "";
    public string SummaryJson { get; private set; } = "";
    public string SummaryText { get; private set; } = "";
    public bool Website { get; private set; }
    public bool Telegram { get; private set; }
    public bool AutoOpen { get; private set; }
    public bool AllowVoteChanges { get; private set; }
    public string? AuthorUserId { get; private set; }
    public string? SourceKey { get; private set; }
    public Guid? TournamentId { get; private set; }
    public string? TelegramText { get; private set; }
    public string? TelegramKeyboardJson { get; private set; }
    public DateOnly CreatedDate { get; private set; }
    public TimeOnly CreatedTime { get; private set; }
    public DateOnly UpdatedDate { get; private set; }
    public TimeOnly UpdatedTime { get; private set; }
    public DateOnly? PublicationDate { get; private set; }
    public TimeOnly? PublicationTime { get; private set; }
    public DateOnly? ClosingDate { get; private set; }
    public TimeOnly? ClosingTime { get; private set; }
    public List<PulseOption> Options { get; private set; } = [];

    public static PulsePost Draft(string authorId, string type, string title, string summaryJson, string summaryText,
        bool website, bool telegram, bool autoOpen, bool allowVoteChanges, IReadOnlyList<string> answers,
        DateOnly? closingDate, TimeOnly? closingTime, DateTime now)
    {
        var post = new PulsePost { Id = Guid.NewGuid(), AuthorUserId = authorId,
            CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now) };
        post.Edit(type, title, summaryJson, summaryText, website, telegram, autoOpen, allowVoteChanges, answers, closingDate, closingTime, now);
        return post;
    }

    public void Edit(string type, string title, string summaryJson, string summaryText, bool website, bool telegram,
        bool autoOpen, bool allowVoteChanges, IReadOnlyList<string> answers, DateOnly? closingDate, TimeOnly? closingTime, DateTime now)
    {
        if (SourceKey is not null || Status != "draft") throw new InvalidOperationException("Only manual drafts can be edited.");
        if (type is not ("announcement" or "poll") || string.IsNullOrWhiteSpace(title) || title.Trim().Length > 180)
            throw new ArgumentException("Invalid Pulse title or type.");
        if (closingDate.HasValue != closingTime.HasValue) throw new ArgumentException("Closing date and time must be supplied together.");
        ArgumentNullException.ThrowIfNull(answers);
        var options = answers.Select(a => a?.Trim() ?? "").ToArray();
        if (type == "poll" && (options.Length is < 2 or > 10 || options.Any(a => a.Length is < 1 or > 180) ||
            options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Length)) throw new ArgumentException("Polls require 2–10 distinct answers.");
        Type = type; Title = title.Trim(); SummaryJson = summaryJson; SummaryText = summaryText;
        Website = website; Telegram = telegram; AutoOpen = website && autoOpen; AllowVoteChanges = allowVoteChanges;
        ClosingDate = closingDate; ClosingTime = closingTime;
        Options = type == "poll" ? options.Select((text, order) => PulseOption.Create(Id, text, order)).ToList() : [];
        ChangeContent(now);
    }

    public void Publish(DateOnly? date, TimeOnly? time, DateTime now)
    {
        if (Status != "draft" || SourceKey is not null) throw new InvalidOperationException("Only manual drafts can be published.");
        if (!Website && !Telegram) throw new ArgumentException("Select at least one publication channel.");
        if (date.HasValue != time.HasValue) throw new ArgumentException("Publication date and time must be supplied together.");
        var instant = date.HasValue ? date.Value.ToDateTime(time!.Value) : now;
        if (ClosingDate.HasValue && ClosingDate.Value.ToDateTime(ClosingTime!.Value) <= instant) throw new ArgumentException("Closing time must follow publication.");
        PublicationDate = DateOnly.FromDateTime(instant); PublicationTime = TimeOnly.FromDateTime(instant);
        Status = instant > now ? "scheduled" : "live";
        ChangeContent(now);
    }

    public bool Advance(DateTime now)
    {
        var changed = false;
        if (Status == "scheduled" && PublicationDate!.Value.ToDateTime(PublicationTime!.Value) <= now) { Status = "live"; changed = true; }
        if (Status == "live" && ClosingDate.HasValue && ClosingDate.Value.ToDateTime(ClosingTime!.Value) <= now) { Status = Type == "poll" ? "closed" : "archived"; changed = true; }
        if (changed) ChangeContent(now);
        return changed;
    }

    public bool IsVisible(DateTime now) => Website && Status is "live" or "closed" &&
        PublicationDate.HasValue && PublicationDate.Value.ToDateTime(PublicationTime!.Value) <= now &&
        (Type == "poll" || !ClosingDate.HasValue || ClosingDate.Value.ToDateTime(ClosingTime!.Value) > now);

    public bool CanVote(DateTime now) => Type == "poll" && Status == "live" &&
        PublicationDate.HasValue && PublicationDate.Value.ToDateTime(PublicationTime!.Value) <= now &&
        (!ClosingDate.HasValue || ClosingDate.Value.ToDateTime(ClosingTime!.Value) > now);

    public void Transition(string action, DateTime now)
    {
        if (action == "archive" && Status != "archived") Status = "archived";
        else if (action == "restore" && Status == "archived" && SourceKey is null) { Status = "draft"; PublicationDate = null; PublicationTime = null; }
        else if (action == "close" && Type == "poll" && Status == "live") Status = "closed";
        else throw new InvalidOperationException("Invalid Pulse transition.");
        ChangeContent(now);
    }

    public void SerializeVote() => Version = Guid.NewGuid();
    public bool TelegramDeliveryExpired(DateTime now) => PublicationDate.HasValue && PublicationTime.HasValue &&
        PublicationDate.Value.ToDateTime(PublicationTime.Value) <= now.AddDays(-1);

    public void PreserveSystemPublication(DateTime publication)
    {
        if (SourceKey is null) throw new InvalidOperationException("Only system posts have source publication times.");
        if (!PublicationDate.HasValue || publication < PublicationDate.Value.ToDateTime(PublicationTime!.Value))
        {
            PublicationDate = DateOnly.FromDateTime(publication);
            PublicationTime = TimeOnly.FromDateTime(publication);
        }
    }
    public void RequireVersion(Guid version) { if (version != Version) throw new InvalidOperationException("Pulse changed; refresh and try again."); }

    public static PulsePost System(string key, Guid tournamentId, string title, string json, string text,
        string telegramText, string keyboard, DateTime now)
    {
        var post = Draft("system", "announcement", title, json, text, true, true, false, false, [], null, null, now);
        post.AuthorUserId = null; post.SourceKey = key; post.TournamentId = tournamentId;
        post.Status = "live"; post.PublicationDate = DateOnly.FromDateTime(now); post.PublicationTime = TimeOnly.FromDateTime(now);
        post.TelegramText = telegramText; post.TelegramKeyboardJson = keyboard;
        return post;
    }

    public void SynchronizeSystem(string title, string json, string text, string telegramText, string keyboard, DateTime now)
    {
        if (SourceKey is null) throw new InvalidOperationException();
        if (Title == title && SummaryJson == json && TelegramText == telegramText && TelegramKeyboardJson == keyboard) return;
        Title = title; SummaryJson = json; SummaryText = text; TelegramText = telegramText; TelegramKeyboardJson = keyboard;
        ChangeContent(now);
    }

    private void ChangeContent(DateTime now)
    {
        Version = Guid.NewGuid(); ContentVersion = Guid.NewGuid();
        UpdatedDate = DateOnly.FromDateTime(now); UpdatedTime = TimeOnly.FromDateTime(now);
    }
}

public sealed class PulseOption
{
    private PulseOption() { }
    public Guid Id { get; private set; }
    public Guid PulseId { get; private set; }
    public string Text { get; private set; } = "";
    public int Order { get; private set; }
    public static PulseOption Create(Guid pulseId, string text, int order) => new() { Id = Guid.NewGuid(), PulseId = pulseId, Text = text, Order = order };
}
