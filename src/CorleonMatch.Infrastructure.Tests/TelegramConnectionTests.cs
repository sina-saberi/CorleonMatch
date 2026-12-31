using System.Text.Json;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Telegram;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class TelegramConnectionTests
{
    private const string Token = "12345:offline_test_token_1234567890";

    [Fact]
    public void DeploymentConnectionOverridesLegacyValuesWithoutChangingStoredSettings()
    {
        var stored = TelegramConfiguration.Create();
        stored.ConfigureDestination(-111, 42); stored.SetProtectedBotToken("legacy", "old-bot"); stored.SetEnabled(true);
        stored.AcknowledgeUpdate(900); stored.ConfigureProxy(true, "socks5://localhost:1080");
        stored.ConfigureNotifications(false, true, false, true);
        var bot = new OfflineBot(); var connection = Connection(Token, "-1005935655465", bot);
        var effective = connection.Resolve(stored);
        Assert.True(effective.IsEnabled); Assert.Equal(-1005935655465, effective.ChatId); Assert.Null(effective.TopicId);
        Assert.Equal("12345", effective.BotIdentity); Assert.Equal(0, effective.NextUpdateId);
        Assert.Equal("protected", effective.ProtectedBotToken); Assert.Equal(1, bot.ProtectedCount);
        Assert.True(effective.ProxyEnabled); Assert.False(effective.AnnounceTournaments); Assert.True(effective.PublishHighlights);
        Assert.Equal("legacy", stored.ProtectedBotToken); Assert.Equal(-111, stored.ChatId); Assert.Equal(42, stored.TopicId);
        Assert.Equal(901, stored.NextUpdateId);
        Assert.Equal(effective.ProtectedBotToken, connection.Resolve(stored).ProtectedBotToken);
        Assert.Equal(1, bot.ProtectedCount);
    }

    [Fact]
    public void MissingDeploymentTokenNeverFallsBackToLegacyDatabaseToken()
    {
        var stored = TelegramConfiguration.Create(); stored.ConfigureDestination(-111, 42);
        stored.SetProtectedBotToken("legacy", "old-bot"); stored.SetEnabled(true);
        var effective = Connection(null, "-222", new OfflineBot()).Resolve(stored);
        Assert.Null(effective.ProtectedBotToken); Assert.Null(effective.BotIdentity); Assert.Null(effective.TopicId);
        Assert.Equal(-222, effective.ChatId);
        var missingChat = Connection(Token, null, new OfflineBot()).Resolve(stored);
        Assert.Null(missingChat.ChatId);
        Assert.Throws<InvalidOperationException>(() => stored.SetEnabled(true, false));
    }

    [Fact]
    public void CursorSurvivesSameBotAndResetsForDifferentDeploymentBot()
    {
        var stored = TelegramConfiguration.Create(); stored.TrackBotIdentity("12345"); stored.AcknowledgeUpdate(900);
        var connection = Connection(Token, "-222", new OfflineBot());
        Assert.Equal(901, connection.Resolve(stored).NextUpdateId);
        stored.TrackBotIdentity("99999"); Assert.Equal(0, stored.NextUpdateId);
        stored.AcknowledgeUpdate(5); Assert.Equal(0, connection.Resolve(stored).NextUpdateId);
        stored.TrackBotIdentity("12345"); stored.AcknowledgeUpdate(10);
        Assert.Equal(11, connection.Resolve(stored).NextUpdateId);
    }

    [Fact]
    public void InvalidTokenErrorDoesNotIncludeItsValue()
    {
        const string invalid = "invalid-private-token";
        var error = Assert.Throws<InvalidOperationException>(() => Connection(invalid, "-222", new OfflineBot()));
        Assert.DoesNotContain(invalid, error.Message);
        Assert.Throws<InvalidOperationException>(() => Connection(Token, "0", new OfflineBot()));
    }

    private static TelegramConnection Connection(string? token, string? chatId, OfflineBot bot) => new(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Telegram:BotToken"] = token, ["Telegram:ChatId"] = chatId }).Build(), bot);

    private sealed class OfflineBot : ITelegramBotClient
    {
        public int ProtectedCount { get; private set; }
        public string ProtectToken(string token) { ProtectedCount++; return "protected"; }
        public Task<JsonElement?> CallAsync(TelegramConfiguration config, string method, object arguments, CancellationToken token) => throw new NotSupportedException();
        public Task<JsonElement?> SendAsync(TelegramConfiguration config, string text, CancellationToken token) => throw new NotSupportedException();
    }
}
