using CorleonMatch.Domain.Identity.Enums;

namespace CorleonMatch.Domain.Identity.Entities;

public sealed class ConnectedAccount
{
    private ConnectedAccount() { }

    // Only call after the provider's identity has been verified by the application.
    public static ConnectedAccount LinkVerified(string userId, ConnectedAccountProvider provider,
        string externalId, string? displayName, DateOnly connectedDate, TimeOnly connectedTime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(externalId);
        if (!Enum.IsDefined(provider)) throw new ArgumentOutOfRangeException(nameof(provider));
        externalId = externalId.Trim();
        if (externalId.Length > 128) throw new ArgumentException("External ID is too long.", nameof(externalId));
        if (displayName?.Length > 256) throw new ArgumentException("Display name is too long.", nameof(displayName));

        return new ConnectedAccount
        {
            Id = Guid.NewGuid(), UserId = userId, Provider = provider,
            ExternalId = externalId, DisplayName = displayName?.Trim(),
            ConnectedDate = connectedDate, ConnectedTime = connectedTime
        };
    }

    // Trusted LAN association, not a claim of verified Steam ownership.
    public static ConnectedAccount LinkLanGame(string userId, string gameId, DateOnly date, TimeOnly time) =>
        LinkVerified(userId, ConnectedAccountProvider.LanGame, gameId, null, date, time);

    public void RelinkLanGame(string gameId, DateOnly date, TimeOnly time)
    {
        if (Provider != ConnectedAccountProvider.LanGame) throw new InvalidOperationException("Not a LAN game account.");
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        if (gameId.Length > 128) throw new ArgumentException("Invalid game ID.", nameof(gameId));
        ExternalId = gameId;
        ConnectedDate = date;
        ConnectedTime = time;
    }

    public Guid Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public ConnectedAccountProvider Provider { get; private set; }
    public string ExternalId { get; private set; } = null!;
    public string? DisplayName { get; private set; }
    public DateOnly ConnectedDate { get; private set; }
    public TimeOnly ConnectedTime { get; private set; }
}
