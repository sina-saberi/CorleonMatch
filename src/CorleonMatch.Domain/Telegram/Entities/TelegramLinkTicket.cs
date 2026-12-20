namespace CorleonMatch.Domain.Telegram.Entities;

public sealed class TelegramLinkTicket
{
    private TelegramLinkTicket() { }

    public string UserId { get; private set; } = null!;
    public string CodeHash { get; private set; } = null!;
    public DateOnly ExpiresDate { get; private set; }
    public TimeOnly ExpiresTime { get; private set; }

    public static TelegramLinkTicket Create(string userId, string codeHash, DateTime expiresUtc)
    {
        var ticket = new TelegramLinkTicket { UserId = userId };
        ticket.Renew(codeHash, expiresUtc);
        return ticket;
    }

    public void Renew(string codeHash, DateTime expiresUtc)
    {
        CodeHash = codeHash;
        ExpiresDate = DateOnly.FromDateTime(expiresUtc);
        ExpiresTime = TimeOnly.FromDateTime(expiresUtc);
    }

    public bool IsExpired(DateTime utcNow) => ExpiresDate.ToDateTime(ExpiresTime, DateTimeKind.Utc) <= utcNow;
}
