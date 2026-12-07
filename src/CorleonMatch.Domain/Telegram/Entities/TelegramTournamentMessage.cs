namespace CorleonMatch.Domain.Telegram.Entities;

public sealed class TelegramTournamentMessage
{
    private TelegramTournamentMessage() { }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public long ChatId { get; private set; }
    public int MessageId { get; private set; }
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

    // Replace the reference only after a replacement announcement has been sent.
    public void ReplaceReference(long chatId, int messageId)
    {
        if (chatId == 0) throw new ArgumentOutOfRangeException(nameof(chatId));
        if (messageId <= 0) throw new ArgumentOutOfRangeException(nameof(messageId));
        ChatId = chatId;
        MessageId = messageId;
    }
}
