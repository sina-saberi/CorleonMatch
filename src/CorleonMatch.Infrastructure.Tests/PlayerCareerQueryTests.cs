using System.Text.Json;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Players;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class PlayerCareerQueryTests
{
    [Theory]
    [InlineData("PostgreSql")]
    [InlineData("Sqlite")]
    public void CareerQueriesTranslateJoinsAndLatestRevisionSelection(string provider)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>();
        if (provider == "PostgreSql") options.UseNpgsql("Host=127.0.0.1;Database=unused;Username=unused");
        else options.UseSqlite("Data Source=:memory:");
        using var db = new ApplicationDbContext(options.Options);
        var query = new PlayerCareerQuery(db);
        var maps = query.MapQuery(["visible-player"], "visible-host").Take(128).ToQueryString();
        var players = query.PlayerQuery([Guid.NewGuid()], ["visible-player"], [Guid.NewGuid()]).ToQueryString();
        Assert.Contains("IsArchived", maps);
        Assert.Contains("JOIN", maps);
        Assert.Contains("LEFT JOIN", players);
        Assert.Contains("MatchAnalysisRevisions", maps);
        Assert.Contains("visible-host", maps);
        Assert.Contains("visible-player", players);
    }

    [Fact]
    public void CareerSummaryPreservesPairedCoverageMapWinsAndRoundWeightedRating()
    {
        var id = Guid.NewGuid();
        var accumulator = new PlayerCareerAccumulator();
        PlayerCareerEntry Entry(int? rounds, int? kills, int? deaths) => new(Guid.Empty, id, "player", TeamSide.Alpha, rounds, kills, deaths);
        accumulator.Add(Map(10, 6, id, 1m), [Entry(10, 20, 10)]);
        accumulator.Add(Map(6, 10, id, 2m), [Entry(30, 30, 10)]);
        accumulator.Add(Map(8, 8, id, 9m), [Entry(null, 99, null)]);
        accumulator.Add(Map(10, 6, id, 9m), [Entry(0, 100, 1)]);
        var summary = accumulator.Summaries()["player"];
        Assert.Equal(3, summary.Matches);
        Assert.Equal(2.5, summary.Kd);
        Assert.Equal(1d / 3, summary.WinRate);
        Assert.Equal(1.75m, summary.Rating);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("bad json")]
    [InlineData("[]")]
    [InlineData("[{\"MapIndex\":1,\"Alpha\":10,\"Bravo\":6}]")]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":1,\"Bravo\":0}]")]
    public void MissingOrIncompleteScoreEvidenceCannotAddMatches(string? scores)
    {
        var accumulator = new PlayerCareerAccumulator();
        accumulator.Add(new(Guid.Empty, null, 0, 16, scores, null), [new(Guid.Empty, Guid.NewGuid(), "player", TeamSide.Alpha, 16, 1, 1)]);
        Assert.Empty(accumulator.Summaries());
    }

    [Fact]
    public void MissingAndUnsupportedRatingsRemainUnknownWithoutHidingMatches()
    {
        var id = Guid.NewGuid();
        var accumulator = new PlayerCareerAccumulator();
        accumulator.Add(Map(10, 6, id, 3m) with { StatisticsJson = "{\"FormulaVersion\":\"unknown\"}" },
            [new(Guid.Empty, id, "player", TeamSide.Alpha, null, null, null)]);
        var summary = accumulator.Summaries()["player"];
        Assert.Equal(1, summary.Matches);
        Assert.Null(summary.Kd);
        Assert.Null(summary.Rating);
        Assert.Equal(1d, summary.WinRate);
    }

    private static PlayerCareerMap Map(int alpha, int bravo, Guid playerId, decimal rating) => new(Guid.Empty, null, 0, 16,
        JsonSerializer.Serialize(new[] { new { MapIndex = 0, Alpha = alpha, Bravo = bravo } }),
        JsonSerializer.Serialize(new { FormulaVersion = "corleon-rating-v1", Players = new[] {
            new { MatchPlayerId = playerId, Rating = rating, FormulaVersion = "corleon-rating-v1" } } }));
}
