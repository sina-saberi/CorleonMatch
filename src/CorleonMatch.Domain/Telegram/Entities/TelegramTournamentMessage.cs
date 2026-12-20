namespace CorleonMatch.Domain.Telegram.Entities;

public sealed class TelegramTournamentMessage
{
    private TelegramTournamentMessage() { }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public long ChatId { get; private set; }
    public int? MessageId { get; private set; }
    public int? TopicId { get; private set; }
    public string? BotIdentity { get; private set; }
    public string? AnnouncementHash { get; private set; }
    public Guid? AnnouncementVersion { get; private set; }
    public int? PollMessageId { get; private set; }
    public string? PollId { get; private set; }
    public string? PollQuestion { get; private set; }
    public Guid? PollVersion { get; private set; }
    public bool PollClosed { get; private set; }
    public int? ResultsMessageId { get; private set; }
    public int? HighlightsMessageId { get; private set; }
    public DateOnly CreatedDate { get; private set; }
    public TimeOnly CreatedTime { get; private set; }

    // Record only a message successfully sent by the Telegram API.
    public static TelegramTournamentMessage Create(Guid tournamentId, long chatId, int messageId)
    {
        if (tournamentId == Guid.Empty) throw new ArgumentException("Tournament ID is required.", nameof(tournamentId));
        if (chatId == 0) throw new ArgumentOutOfRangeException(nameof(chatId));
        if (messageId <= 0) throw new ArgumentOutOfRangeException(nameof(messageId));
        var now = DateTime.UtcNow;
        return new TelegramTournamentMessage
        {
            Id = Guid.NewGuid(), TournamentId = tournamentId,
            ChatId = chatId, MessageId = messageId,
            CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now)
        };
    }

    public static TelegramTournamentMessage Track(Guid tournamentId, long chatId, int? topicId, string? botIdentity)
    {
        var now = DateTime.UtcNow;
        return new TelegramTournamentMessage { Id = Guid.NewGuid(), TournamentId = tournamentId, ChatId = chatId,
            TopicId = topicId, BotIdentity = botIdentity, CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now) };
    }

    public void SetDestination(long chatId, int? topicId, string? botIdentity)
    {
        if (ChatId == chatId && TopicId == topicId && BotIdentity == botIdentity) return;
        ChatId = chatId;
        TopicId = topicId;
        BotIdentity = botIdentity;
        MessageId = null;
        AnnouncementHash = null;
        AnnouncementVersion = null;
        PollMessageId = null;
        PollId = null;
        PollQuestion = null;
        PollVersion = null;
        PollClosed = false;
        ResultsMessageId = null;
        HighlightsMessageId = null;
    }

    public void SetAnnouncement(int messageId, string hash, Guid version) { MessageId = messageId; AnnouncementHash = hash; AnnouncementVersion = version; }
    public void SetPoll(int messageId, string pollId, string question, Guid version) { PollMessageId = messageId; PollId = pollId; PollQuestion = question; PollVersion = version; PollClosed = false; }
    public void ObservePollVersion(Guid version) => PollVersion = version;
    public void ClosePoll() => PollClosed = true;
    public void SetResults(int messageId) => ResultsMessageId = messageId;
    public void SetHighlights(int messageId) => HighlightsMessageId = messageId;

    // Replace the reference only after a replacement announcement has been sent.
    public void ReplaceReference(long chatId, int messageId)
    {
        if (chatId == 0) throw new ArgumentOutOfRangeException(nameof(chatId));
        if (messageId <= 0) throw new ArgumentOutOfRangeException(nameof(messageId));
        ChatId = chatId;
        MessageId = messageId;
    }
}
