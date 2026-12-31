namespace CorleonMatch.Domain.Pulse.Entities;

public sealed class PulseDelivery
{
    private PulseDelivery() { }
    public Guid Id { get; private set; }
    public Guid PulseId { get; private set; }
    public string Destination { get; private set; } = "";
    public long ChatId { get; private set; }
    public int? TopicId { get; private set; }
    public string? BotIdentity { get; private set; }
    public int? MessageId { get; private set; }
    public string Status { get; private set; } = "pending";
    public string? SentHash { get; private set; }
    public Guid? SentContentVersion { get; private set; }
    public string? ErrorCode { get; private set; }
    public int Attempts { get; private set; }
    public Guid Version { get; private set; }
    public DateOnly UpdatedDate { get; private set; }
    public TimeOnly UpdatedTime { get; private set; }
    public DateOnly? RetryDate { get; private set; }
    public TimeOnly? RetryTime { get; private set; }
    public static PulseDelivery Create(Guid pulseId, string destination, long chatId, int? topic, string? bot, int? existingMessage, DateTime now)
    {
        var item = new PulseDelivery { Id = Guid.NewGuid(), PulseId = pulseId, Destination = destination, ChatId = chatId, TopicId = topic, BotIdentity = bot, MessageId = existingMessage };
        item.Touch(now); return item;
    }
    public bool Ready(DateTime now) => Status == "pending" || Status == "failed" && Attempts < 5 && (!RetryDate.HasValue || RetryDate.Value.ToDateTime(RetryTime!.Value) <= now);
    public void Begin(DateTime now) { Status = "sending"; Attempts++; ErrorCode = null; Touch(now); }
    public void Expire(DateTime now)
    {
        if (MessageId.HasValue || Status is "sending" or "uncertain" or "expired") return;
        Status = "expired"; ErrorCode = "publication_expired"; RetryDate = null; RetryTime = null; Touch(now);
    }
    public void Sent(int messageId, string hash, Guid contentVersion, DateTime now) { MessageId = messageId; SentHash = hash; SentContentVersion = contentVersion; Status = "sent"; ErrorCode = null; Attempts = 0; RetryDate = null; RetryTime = null; Touch(now); }
    public void Failed(bool uncertain, string errorCode, DateTime now)
    {
        Status = uncertain ? "uncertain" : "failed"; ErrorCode = errorCode;
        var retry = now.AddSeconds(Math.Min(300, 5 * Math.Pow(2, Math.Min(Attempts, 6))));
        RetryDate = DateOnly.FromDateTime(retry); RetryTime = TimeOnly.FromDateTime(retry); Touch(now);
    }
    public void Retry(bool confirmUncertain, DateTime now)
    {
        if (Status is not ("failed" or "uncertain")) throw new InvalidOperationException("Only unsuccessful deliveries can be retried.");
        if (Status == "uncertain" && !confirmUncertain) throw new InvalidOperationException("Confirm potential duplicate delivery before retrying an uncertain send.");
        Status = "pending"; Attempts = 0; RetryDate = null; RetryTime = null; Touch(now);
    }
    private void Touch(DateTime now) { Version = Guid.NewGuid(); UpdatedDate = DateOnly.FromDateTime(now); UpdatedTime = TimeOnly.FromDateTime(now); }
}
