namespace CorleonMatch.Domain.Identity.Entities;

public sealed class GameAdmissionTicket
{
    private GameAdmissionTicket() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid RunId { get; private set; }
    public int MapIndex { get; private set; }
    public string GameId { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public DateOnly ExpiresDate { get; private set; }
    public TimeOnly ExpiresTime { get; private set; }
    public int Attempts { get; private set; }

    public static GameAdmissionTicket Create(Guid runId, int mapIndex, string gameId, string hash, DateTime expiration)
    {
        var ticket = new GameAdmissionTicket { RunId = runId, MapIndex = mapIndex, GameId = gameId };
        ticket.Renew(hash, expiration);
        return ticket;
    }

    public void Renew(string hash, DateTime expiration)
    {
        TokenHash = hash;
        ExpiresDate = DateOnly.FromDateTime(expiration);
        ExpiresTime = TimeOnly.FromDateTime(expiration);
        Attempts = 0;
    }

    public bool CanAttempt(DateTime now) => Attempts < 5 && ExpiresDate.ToDateTime(ExpiresTime, DateTimeKind.Utc) > now;
    public void Attempt() => Attempts++;
}
