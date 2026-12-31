using System.Text.Json;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using CorleonMatch.Infrastructure.Authentication;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class TelegramTournamentTextTests
{
    [Fact]
    public void LateDemoLookupTranslatesForBothProvidersWithoutOpeningConnections()
    {
        using var postgres = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only;Username=unused").Options);
        using var sqlite = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:").Options);
        Assert.Contains("SELECT", TelegramTournamentPublisher.ResultsNeedingDemoLinks(postgres).ToQueryString());
        Assert.Contains("SELECT", TelegramTournamentPublisher.ResultsNeedingDemoLinks(sqlite).ToQueryString());
    }
    private static TelegramWebsiteLinks Links(string? origin = "https://counter.emtedaad.com/") => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Pulse:PublicBaseUrl"] = origin }).Build());
    private static JsonElement[][] Buttons(TelegramTournamentText message) => JsonSerializer.Deserialize<JsonElement[][]>(
        JsonDocument.Parse(message.KeyboardJson).RootElement.GetProperty("inline_keyboard").GetRawText())!;

    [Fact]
    public void AnnouncementUsesFixedCopyAndRealLinksWithoutChangingReadinessPayloads()
    {
        var tournament = Tournament.Create("host", "Friday 🎯", "", new(2026, 12, 30), new(18, 0), ["de_dust2"]);
        var message = TelegramTournamentText.Announcement(TelegramConfiguration.Create(), tournament, Links());
        Assert.Contains("🔥 مسابقه این هفتمون", message.Text); Assert.Contains("🎮 کی پایه‌ست؟", message.Text);
        Assert.Contains("Friday 🎯", message.Text); Assert.Contains("(UTC)", message.Text); Assert.DoesNotContain("کورلئون", message.Text);
        var buttons = Buttons(message);
        Assert.Equal("tournament:ready", buttons[0][0].GetProperty("callback_data").GetString());
        Assert.Equal("tournament:withdraw", buttons[0][1].GetProperty("callback_data").GetString());
        Assert.Equal($"https://counter.emtedaad.com/tournaments/{tournament.Id:D}/overview", buttons[1][0].GetProperty("url").GetString());
        Assert.Equal("https://counter.emtedaad.com/players/me/settings?section=connected&connectTelegram=1", buttons[2][0].GetProperty("url").GetString());
        tournament.Cancel("host", false);
        var closed = TelegramTournamentText.Announcement(TelegramConfiguration.Create(), tournament, Links());
        Assert.All(Buttons(closed).SelectMany(row => row), button => Assert.False(button.TryGetProperty("callback_data", out _)));
    }

    [Fact]
    public void ResultsLinkOnlyAvailableMapDemosAndUseTheCorrectTournament()
    {
        var id = Guid.NewGuid(); var first = Guid.NewGuid(); var second = Guid.NewGuid();
        var message = TelegramTournamentText.Results("Final", id, [(first, "de_dust2", 16, 8), (second, "de_inferno", 16, 10)], new HashSet<Guid> { second }, Links());
        Assert.Contains("🏆 برنده مسابقه تیم آلفا!", message.Text); Assert.Contains("دم همتون گرم", message.Text);
        var buttons = Buttons(message); Assert.Equal(2, buttons.Length);
        Assert.Equal("🎬 دموی de_inferno", buttons[0][0].GetProperty("text").GetString());
        Assert.Equal($"https://counter.emtedaad.com/demo-player?tournamentId={id:D}&mapId={second:D}", buttons[0][0].GetProperty("url").GetString());
        Assert.Equal($"https://counter.emtedaad.com/tournaments/{id:D}/statistics", buttons[1][0].GetProperty("url").GetString());
        var draw = TelegramTournamentText.Results("Draw", id, [(first, "de_dust2", 8, 8)], new HashSet<Guid>(), Links());
        Assert.Contains("🤝 مسابقه مساوی شد!", draw.Text);
    }

    [Fact]
    public void HighlightsUsePersianScriptGamingTermsAndPreservePlayerNames()
    {
        var message = TelegramTournamentText.Highlights("Final", Guid.NewGuid(),
            [("mvp", "sina"), ("mostKills", "علی"), ("accuracy", "Player_3"), ("streak", "A"), ("utility", "B"), ("clutch", "C")], Links());
        Assert.Contains("بهترینامون!", message.Text); Assert.Contains("👑 MVP: sina", message.Text);
        Assert.Contains("🔫 بهترین Accuracy: Player_3", message.Text); Assert.Contains("طولانی‌ترین کیل استریک", message.Text);
        Assert.Contains("دمیج یوتیلیتی", message.Text); Assert.Contains("بهترین کلاچ", message.Text);
        Assert.Contains("GG بچه‌ها، دمتون گرم ❤️", message.Text); Assert.DoesNotContain("Behtarin", message.Text);
        Assert.Single(Buttons(message));
    }

    [Fact]
    public void LinkConfigurationNeverInventsProductionAddressesAndRejectsUnsafeSchemes()
    {
        Assert.Null(Links(null).Connect);
        Assert.StartsWith("http://localhost:5173/", Links("http://localhost:5173/").Connect);
        Assert.Throws<InvalidOperationException>(() => Links("javascript:alert(1)"));
        Assert.Throws<InvalidOperationException>(() => Links("https://user:secret@example.com/"));
        Assert.Equal("https://example.com/app/players/me/settings?section=connected&connectTelegram=1", Links("https://example.com/app").Connect);
    }
}
