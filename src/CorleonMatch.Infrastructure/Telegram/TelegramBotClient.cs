using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Domain.Telegram.Entities;
using Microsoft.AspNetCore.DataProtection;

namespace CorleonMatch.Infrastructure.Telegram;

internal interface ITelegramBotClient
{
    string ProtectToken(string token);
    Task<JsonElement?> CallAsync(TelegramConfiguration configuration, string method, object arguments, CancellationToken token);
    Task<JsonElement?> SendAsync(TelegramConfiguration configuration, string text, CancellationToken token);
    async Task<TelegramCallOutcome> CallWithOutcomeAsync(TelegramConfiguration configuration, string method, object arguments, CancellationToken token)
    {
        var result = await CallAsync(configuration, method, arguments, token);
        return new(result, result is null, result is null ? "unconfirmed" : null);
    }
}

internal sealed record TelegramCallOutcome(JsonElement? Result, bool Uncertain, string? ErrorCode);

internal sealed class TelegramBotClient(IDataProtectionProvider protection) : ITelegramBotClient
{
    private readonly IDataProtector protector = protection.CreateProtector("CorleonMatch.Telegram.BotToken.v1");

    public string ProtectToken(string token) => protector.Protect(token);

    public async Task<JsonElement?> CallAsync(TelegramConfiguration configuration, string method, object arguments, CancellationToken token) =>
        (await CallWithOutcomeAsync(configuration, method, arguments, token)).Result;

    public async Task<TelegramCallOutcome> CallWithOutcomeAsync(TelegramConfiguration configuration, string method, object arguments, CancellationToken token)
    {
        if (configuration.ProtectedBotToken is null) return new(null, false, "not_configured");
        try
        {
            var botToken = protector.Unprotect(configuration.ProtectedBotToken);
            using var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseProxy = configuration.ProxyEnabled,
                Proxy = configuration.ProxyEnabled ? new WebProxy(configuration.ProxyAddress!) : null
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(35) };
            using var response = await client.PostAsJsonAsync($"https://api.telegram.org/bot{botToken}/{method}", arguments, token);
            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(token), cancellationToken: token);
            if (body.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True && body.RootElement.TryGetProperty("result", out var result)) return new(result.Clone(), false, null);
            var unchanged = body.RootElement.TryGetProperty("description", out var description) && description.ValueKind == JsonValueKind.String && description.GetString()!.Contains("message is not modified", StringComparison.OrdinalIgnoreCase);
            return new(null, false, unchanged ? "not_modified" : $"telegram_{(int)response.StatusCode}");
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return new(null, true, "timeout"); }
        catch (HttpRequestException) { return new(null, true, "network"); }
        catch (CryptographicException) { return new(null, false, "credentials_unavailable"); }
        catch (JsonException) { return new(null, true, "invalid_response"); }
    }

    public Task<JsonElement?> SendAsync(TelegramConfiguration config, string text, CancellationToken token) =>
        CallAsync(config, "sendMessage", new { chat_id = config.ChatId, message_thread_id = config.TopicId, text }, token);
}
