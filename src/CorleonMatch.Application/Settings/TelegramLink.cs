using CorleonMatch.Application.Authentication.Interfaces;

namespace CorleonMatch.Application.Settings;

public sealed record BeginTelegramLink;
public sealed record UnlinkTelegram;
public sealed record TelegramLinkReceipt(string Url)
{
    public override string ToString() => "Telegram link receipt";
}

public interface ITelegramLinkService
{
    Task<TelegramLinkReceipt> BeginAsync(string userId, CancellationToken token);
    Task UnlinkAsync(string userId, CancellationToken token);
}

public static class TelegramLinkHandler
{
    public static async Task<TelegramLinkReceipt> Handle(BeginTelegramLink command, IAuthenticationService authentication,
        ITelegramLinkService links, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        return await links.BeginAsync(user.Id, token);
    }

    public static async Task Handle(UnlinkTelegram command, IAuthenticationService authentication,
        ITelegramLinkService links, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        await links.UnlinkAsync(user.Id, token);
    }
}
