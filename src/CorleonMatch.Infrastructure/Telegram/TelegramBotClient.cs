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
}

internal sealed class TelegramBotClient(IDataProtectionProvider protection) : ITelegramBotClient
{
    private readonly IDataProtector protector = protection.CreateProtector("CorleonMatch.Telegram.BotToken.v1");

    public string ProtectToken(string token) => protector.Protect(token);

    public async Task<JsonElement?> CallAsync(TelegramConfiguration configuration, string method, object arguments, CancellationToken token)
    {
        if (configuration.ProtectedBotToken is null) return null;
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
            if (!response.IsSuccessStatusCode) return null;
            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(token), cancellationToken: token);
            return body.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True &&
                body.RootElement.TryGetProperty("result", out var result) ? result.Clone() : null;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return null; }
        catch (HttpRequestException) { return null; }
        catch (CryptographicException) { return null; }
        catch (JsonException) { return null; }
    }

    public Task<JsonElement?> SendAsync(TelegramConfiguration config, string text, CancellationToken token) =>
        CallAsync(config, "sendMessage", new { chat_id = config.ChatId, message_thread_id = config.TopicId, text }, token);
}
