namespace CorleonMatch.Domain.Telegram.Entities;

public sealed class TelegramConfiguration
{
    public static readonly Guid SingletonId = new("2fa309d2-2e9d-4f38-a701-ff70be4e1435");

    private TelegramConfiguration() { }

    public Guid Id { get; private set; } = SingletonId;
    public bool IsEnabled { get; private set; }
    // Only protected ciphertext supplied by Infrastructure belongs here.
    public string? ProtectedBotToken { get; private set; }
    public string? BotIdentity { get; private set; }
    public long NextUpdateId { get; private set; }
    public long? ChatId { get; private set; }
    public int? TopicId { get; private set; }
    public bool ProxyEnabled { get; private set; }
    public string? ProxyAddress { get; private set; }
    public bool AnnounceTournaments { get; private set; } = true;
    public bool NotifyParticipation { get; private set; } = true;
    public bool PublishResults { get; private set; } = true;
    public bool PublishHighlights { get; private set; } = true;

    public static TelegramConfiguration Create() => new();

    // A detached runtime snapshot; deployment credentials/destination are not saved by EF.
    public TelegramConfiguration WithConnection(string? protectedToken, string? botIdentity, long? chatId) => new()
    {
        IsEnabled = IsEnabled, ProtectedBotToken = protectedToken, BotIdentity = botIdentity,
        NextUpdateId = BotIdentity == botIdentity ? NextUpdateId : 0, ChatId = chatId, TopicId = null,
        ProxyEnabled = ProxyEnabled, ProxyAddress = ProxyAddress,
        AnnounceTournaments = AnnounceTournaments, NotifyParticipation = NotifyParticipation,
        PublishResults = PublishResults, PublishHighlights = PublishHighlights
    };

    public void TrackBotIdentity(string? identity)
    {
        if (BotIdentity != identity) NextUpdateId = 0;
        BotIdentity = identity;
    }

    public void ConfigureDestination(long? chatId, int? topicId)
    {
        if (chatId == 0) throw new ArgumentOutOfRangeException(nameof(chatId));
        if (topicId is <= 0 || (topicId.HasValue && !chatId.HasValue))
            throw new ArgumentException("A topic requires a valid chat.", nameof(topicId));
        if (IsEnabled && !chatId.HasValue)
            throw new InvalidOperationException("Disable Telegram before removing its destination.");
        ChatId = chatId;
        TopicId = topicId;
    }

    public void SetProtectedBotToken(string protectedToken, string? botIdentity = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedToken);
        if (BotIdentity != botIdentity) NextUpdateId = 0;
        ProtectedBotToken = protectedToken;
        BotIdentity = botIdentity;
    }

    public void ClearBotToken()
    {
        if (IsEnabled) throw new InvalidOperationException("Disable Telegram before removing its token.");
        ProtectedBotToken = null;
        BotIdentity = null;
        NextUpdateId = 0;
    }

    public void AcknowledgeUpdate(long updateId)
    {
        if (updateId < 0 || updateId == long.MaxValue) throw new ArgumentOutOfRangeException(nameof(updateId));
        NextUpdateId = Math.Max(NextUpdateId, updateId + 1);
    }

    public void ConfigureProxy(bool enabled, string? address)
    {
        address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        if (address is not null &&
            (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
             uri.Scheme is not ("http" or "https" or "socks5") ||
             string.IsNullOrWhiteSpace(uri.Host) || uri.Port <= 0 ||
             !string.IsNullOrEmpty(uri.UserInfo) ||
             uri.AbsolutePath is not ("" or "/") ||
             !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
             address.Length > 512))
            throw new ArgumentException("Use an HTTP, HTTPS or SOCKS5 proxy address without credentials.", nameof(address));
        if (enabled && address is null)
            throw new ArgumentException("An enabled proxy requires an address.", nameof(address));
        ProxyEnabled = enabled;
        ProxyAddress = address;
    }

    public void ConfigureNotifications(bool announceTournaments, bool notifyParticipation, bool publishResults, bool publishHighlights = true)
    {
        AnnounceTournaments = announceTournaments;
        NotifyParticipation = notifyParticipation;
        PublishResults = publishResults;
        PublishHighlights = publishHighlights;
    }

    public void SetEnabled(bool enabled, bool? connectionConfigured = null)
    {
        if (enabled && !(connectionConfigured ?? (!string.IsNullOrWhiteSpace(ProtectedBotToken) && ChatId.HasValue)))
            throw new InvalidOperationException("Telegram requires a configured token and chat.");
        IsEnabled = enabled;
    }
}
