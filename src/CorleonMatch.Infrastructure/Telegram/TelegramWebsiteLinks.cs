using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramWebsiteLinks
{
    private readonly Uri? origin;
    public TelegramWebsiteLinks(IConfiguration settings)
    {
        var value = settings["Pulse:PublicBaseUrl"];
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("Pulse:PublicBaseUrl must be an HTTP(S) website address without credentials, query or fragment.");
        origin = new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    }
    private string? Page(string path) => origin is null ? null : new Uri(origin, path).AbsoluteUri;
    public string? Connect => Page("players/me/settings?section=connected&connectTelegram=1");
    public string? Tournament(Guid id) => Page($"tournaments/{id:D}/overview");
    public string? Statistics(Guid id) => Page($"tournaments/{id:D}/statistics");
    public string? Demo(Guid tournamentId, Guid mapId) => Page($"demo-player?tournamentId={tournamentId:D}&mapId={mapId:D}");
    public string? Pulse(Guid id) => Page($"?pulse={id:D}");
}
