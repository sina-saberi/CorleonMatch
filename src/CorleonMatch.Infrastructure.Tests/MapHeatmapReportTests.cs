using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class MapHeatmapReportTests
{
    private static TournamentMapResult Map()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        TournamentPlayerResult Player(Guid id, string user, string team) => new(user, user, false, team,
            2, 1, 1, 0, 0, 0, null, null, "{}", null, id);
        AdvancedPlayerStatistics Stats(Guid id, params SpatialEvidence[] locations) =>
            new(id, null, null, null, null, "v1", Locations: locations);
        return new(Guid.NewGuid(), Guid.NewGuid(), "de_dust2", 0, true, 1, 1, "Succeeded", null,
            [Player(a, "a", "Alpha"), Player(b, "b", "Bravo")],
            [new(7, true, "Alpha", "Alpha"), new(9, true, "Bravo", "Bravo"), new(10, false, null, null)],
            new("v1", true, true, [
                Stats(a, new("killLocations", 7, "ct", -2, 1, 0, 2), new("killLocations", 9, "t", -2, 1, 4, 3),
                    new("deathLocations", 7, "ct", 4, 5, 0, 1), new("movement", 7, "ct", 99, 99, 0, 100),
                    new("killLocations", 10, "ct", 99, 99, 0, 10)),
                Stats(b, new("killLocations", 7, "t", -2, 1, -2, 1), new("deathLocations", 9, "ct", 7, 8, 0, 2))
            ], [], [], []));
    }

    [Fact]
    public void EveryoneAggregatesEnemyKillsAcrossPlayersRoundsAndElevations()
    {
        var report = MapHeatmapCalculator.Build([Map()], new(Guid.NewGuid()));
        Assert.Equal("Complete", report.Status);
        Assert.Equal(128, report.CellSize);
        Assert.Equal(2, report.CoveredPlayers);
        Assert.Equal(6, report.MatchingEvents);
        Assert.Equal(new MapHeatmapCell(-2, 1, 6), Assert.Single(report.Cells));
    }

    [Theory]
    [InlineData("Kills", "a", null, null, 5)]
    [InlineData("Kills", "a", "Alpha", "CT", 2)]
    [InlineData("Kills", null, "Bravo", "T", 1)]
    [InlineData("Deaths", "b", null, "CT", 2)]
    [InlineData("Deaths", null, null, null, 3)]
    [InlineData("Kills", "a", "Bravo", null, 0)]
    public void FiltersTheChosenPlayerTeamSideAndEventKind(string mode, string? player, string? team, string? side, int count)
    {
        var map = Map();
        var report = MapHeatmapCalculator.Build([map], new(Guid.NewGuid(), map.TournamentMapId, team, player, side, mode));
        Assert.Equal("Complete", report.Status);
        Assert.Equal(count, report.MatchingEvents);
    }

    [Fact]
    public void MissingCoverageAndPendingAnalysisStayDistinctFromVerifiedEmpty()
    {
        var map = Map();
        var absent = map with { Statistics = null };
        Assert.Equal("NotRecorded", MapHeatmapCalculator.Build([absent], new(Guid.NewGuid())).Status);
        Assert.Null(MapHeatmapCalculator.Build([absent], new(Guid.NewGuid())).MatchingEvents);
        Assert.Equal("PendingAnalysis", MapHeatmapCalculator.Build([map with { AnalysisStatus = "Processing" }], new(Guid.NewGuid())).Status);
        var partial = map with { Statistics = map.Statistics! with { Players = [map.Statistics.Players[0]] } };
        Assert.Equal("NotRecorded", MapHeatmapCalculator.Build([partial], new(Guid.NewGuid())).Status);
        Assert.Equal("Complete", MapHeatmapCalculator.Build([partial], new(Guid.NewGuid(), Player: "a")).Status);
        var empty = map with { Statistics = map.Statistics! with { Players = map.Statistics.Players.Select(p => p with { Locations = [] }).ToArray() } };
        var report = MapHeatmapCalculator.Build([empty], new(Guid.NewGuid()));
        Assert.Equal("Complete", report.Status); Assert.Equal(0, report.MatchingEvents); Assert.Empty(report.Cells);
        absent = absent with { TournamentMapId = Guid.NewGuid() };
        Assert.Equal(6, MapHeatmapCalculator.Build([map, absent], new(Guid.NewGuid(), map.TournamentMapId)).MatchingEvents);
    }

    [Theory]
    [InlineData("Movement", null, null)]
    [InlineData("Kills", "CT", null)]
    [InlineData("Deaths", null, "Alpha")]
    public async Task InvalidFiltersFailBeforeDataAccess(string mode, string? team, string? side) =>
        await Assert.ThrowsAsync<ArgumentException>(() => GetTournamentMapHeatmapHandler.Handle(
            new(Guid.NewGuid(), Team: team, Side: side, Mode: mode), null!, CancellationToken.None));
}
