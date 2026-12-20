using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Settings;

public sealed record TelegramSettingsView(bool Enabled, bool TokenConfigured, string? ChatId, string? TopicId,
    bool ProxyEnabled, string? ProxyAddress, bool Announce, bool Polls, bool Results, bool Highlights);
public sealed record TelegramSettingsRequest(bool Enabled, string? BotToken, bool ClearToken, string? ChatId, string? TopicId,
    bool ProxyEnabled, string? ProxyAddress, bool Announce, bool Polls, bool Results, bool Highlights)
{
    public override string ToString() => "Telegram settings request";
}
public sealed record TelegramTestResult(bool Success, string? BotName = null);
public sealed record GetTelegramSettings;
public sealed record SaveTelegramSettings(TelegramSettingsRequest Request)
{
    public override string ToString() => "Save Telegram settings";
}
public sealed record TestTelegramSettings(bool SendMessage);

public interface ITelegramSettingsService
{
    Task<TelegramSettingsView> GetAsync(CancellationToken token);
    Task<TelegramSettingsView> SaveAsync(TelegramSettingsRequest request, AuthenticatedUser actor, CancellationToken token);
    Task<TelegramTestResult> TestAsync(bool sendMessage, CancellationToken token);
}

public static class TelegramSettingsHandler
{
    public static async Task<TelegramSettingsView> Handle(GetTelegramSettings query, IAuthenticationService authentication,
        ITelegramSettingsService settings, CancellationToken token)
    {
        await RequireAdministratorAsync(authentication);
        return await settings.GetAsync(token);
    }

    public static async Task<TelegramSettingsView> Handle(SaveTelegramSettings command, IAuthenticationService authentication,
        ITelegramSettingsService settings, CancellationToken token) =>
        await settings.SaveAsync(command.Request, await RequireAdministratorAsync(authentication), token);

    public static async Task<TelegramTestResult> Handle(TestTelegramSettings command, IAuthenticationService authentication,
        ITelegramSettingsService settings, CancellationToken token)
    {
        await RequireAdministratorAsync(authentication);
        return await settings.TestAsync(command.SendMessage, token);
    }

    private static async Task<AuthenticatedUser> RequireAdministratorAsync(IAuthenticationService authentication)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!actor.HasPermission(Permissions.Administration.ManageTelegram)) throw new UnauthorizedAccessException();
        return actor;
    }
}
