using System.Text.Json;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Statistics;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class OpeningDuelReportTests
{
    private static TournamentMapResult Map()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        TournamentPlayerResult Player(Guid id, string user, string team) => new(user, user, false, team, 2, 1, 1,
            0, 0, 0, null, null, "{}", null, id);
        return new(Guid.NewGuid(), Guid.NewGuid(), "de_dust2", 0, true, 1, 1, "Succeeded", null,
            [Player(a, "a", "Alpha"), Player(b, "b", "Bravo")],
            [new(7, true, "Alpha", "Alpha"), new(9, true, "Bravo", "Bravo")],
            new("v1", true, true, [], [], [], [], OpeningDuels: [
                new(7, 100, a, b, "usp", new(-129.25, 255.5, 32), new(0, 128, 0), 10, 500),
                new(9, 200, b, a, "ak47", null, null)]));
    }

    [Fact]
    public void ReportsExplicitPartialCoverageAndRoundIdentityWithoutFabricatingPositions()
    {
        var map = Map();
        var report = OpeningDuelReportCalculator.Build([map], new(Guid.NewGuid()));
        Assert.Equal("Complete", report.EventStatus); Assert.Equal("Partial", report.PositionStatus);
        Assert.Equal(2, report.MatchingEvents); Assert.Equal(1, report.MissingPositions);
        Assert.Equal(new[] { 7, 9 }, report.Events.Select(e => e.RoundSequence));
        Assert.Equal(new[] { 1, 2 }, report.Events.Select(e => e.RoundNumber));
        Assert.Equal(new WorldPosition(-129.25, 255.5, 32), report.Events[0].KillerPosition);
        Assert.Null(report.Events[1].VictimPosition);
        Assert.All(report.Events, e => Assert.True(e.KillerWonRound));
        var restored = JsonSerializer.Deserialize<OpeningDuelReport>(JsonSerializer.Serialize(report));
        Assert.Equal(report.Events[0], restored!.Events[0]);
    }

    [Theory]
    [InlineData("Killer", "Alpha", "a", "CT", 1)]
    [InlineData("Victim", "Bravo", "b", "T", 1)]
    [InlineData("Victim", "Alpha", "a", "T", 1)]
    [InlineData("Killer", "Bravo", "b", "T", 0)]
    [InlineData("Victim", "Alpha", "b", null, 0)]
    public void FiltersTheChosenParticipantWithRoundSpecificSides(string role, string team, string player, string? side, int count)
    {
        var map = Map();
        var result = OpeningDuelReportCalculator.Build([map], new(Guid.NewGuid(), map.TournamentMapId, team, player, side, role));
        Assert.Equal(count, result.MatchingEvents);
        Assert.Equal("Complete", result.EventStatus);
        if (count == 0) { Assert.Empty(result.Events); Assert.Equal("Complete", result.PositionStatus); }
    }

    [Fact]
    public void MissingHistoryAndPendingAnalysisDoNotBecomeVerifiedEmptyResults()
    {
        var map = Map();
        var historical = map with { Statistics = map.Statistics! with { OpeningDuels = null } };
        var absent = OpeningDuelReportCalculator.Build([historical], new(Guid.NewGuid()));
        Assert.Equal("NotRecorded", absent.EventStatus); Assert.Null(absent.MatchingEvents);
        Assert.Equal("PendingAnalysis", OpeningDuelReportCalculator.Build([map with { Completed = false }], new(Guid.NewGuid())).EventStatus);
        Assert.Equal("NotRecorded", OpeningDuelReportCalculator.Build([map, historical], new(Guid.NewGuid())).EventStatus);
        Assert.Equal(2, OpeningDuelReportCalculator.Build([map, historical with { TournamentMapId = Guid.NewGuid() }], new(Guid.NewGuid(), map.TournamentMapId)).MatchingEvents);
        var empty = OpeningDuelReportCalculator.Build([map with { Statistics = map.Statistics! with { OpeningDuels = [] } }], new(Guid.NewGuid()));
        Assert.Equal("Complete", empty.EventStatus); Assert.Equal(0, empty.MatchingEvents);
    }

    [Fact]
    public void RejectsEventsOutsideOfficialRoundsOrWithFriendlyIdentity()
    {
        var map = Map();
        var bad = map.Statistics!.OpeningDuels![0] with { RoundSequence = 10 };
        Assert.Equal("IncompleteEvidence", OpeningDuelReportCalculator.Build([map with { Statistics = map.Statistics with { OpeningDuels = [bad] } }], new(Guid.NewGuid())).EventStatus);
        var friendly = map with { Players = map.Players.Select(p => p with { Team = "Alpha" }).ToArray() };
        Assert.Equal("IncompleteEvidence", OpeningDuelReportCalculator.Build([friendly], new(Guid.NewGuid())).EventStatus);
    }

    [Theory]
    [InlineData("CT", null, "Killer")]
    [InlineData(null, "Alpha", "Killer")]
    [InlineData(null, null, "Attacker")]
    public async Task InvalidFiltersFailBeforeDataAccess(string? team, string? side, string role) =>
        await Assert.ThrowsAsync<ArgumentException>(() => GetTournamentOpeningDuelsHandler.Handle(
            new(Guid.NewGuid(), Team: team, Side: side, Role: role), null!, CancellationToken.None));

    [Theory]
    [InlineData("duplicate")]
    [InlineData("round")]
    [InlineData("nonfinite")]
    [InlineData("onePosition")]
    [InlineData("captureIdentity")]
    [InlineData("totals")]
    public void PublicationValidationRequiresOfficialUniquePairedFiniteEvidence(string defect)
    {
        var map = Map();
        var teams = new Dictionary<string, Guid> { ["Alpha"] = Guid.NewGuid(), ["Bravo"] = Guid.NewGuid() };
        var roster = map.Players.Select(p => new MatchPlayer { Id = p.MatchPlayerId, UserId = p.UserId, DisplayName = p.Name,
            MapMatchId = map.MapMatchId!.Value, TournamentId = Guid.NewGuid(), TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = teams[p.Team] }).ToArray();
        var advanced = map.Statistics! with { Players = roster.Select(p =>
            new AdvancedPlayerStatistics(p.Id, null, null, null, null, CorleonRating.Version, 1, 1)).ToArray() };
        var result = new ExtractionResult("result.json", "{}", [new(7, 0, 0, 150, true, "Alpha", "Alpha", null, "{}"),
            new(9, 0, 151, 300, true, "Bravo", "Bravo", null, "{}")],
            roster.Select(p => new ExtractedPlayerResult(p.Id, 2, 1, 1, 0, 0, 0, null, null, "{}")).ToArray(), advanced);
        ExtractedAnalysisPolicy.Validate(result, roster);
        var e = advanced.OpeningDuels![0];
        var broken = defect switch {
            "round" => e with { RoundSequence = 8 },
            "nonfinite" => e with { KillerPosition = new(double.NaN, 0, 0) },
            "onePosition" => e with { VictimPosition = null },
            "captureIdentity" => e with { CaptureSequence = null },
            _ => e
        };
        var changed = advanced with { OpeningDuels = defect == "duplicate" ? [e, e, advanced.OpeningDuels[1]] :
            defect == "totals" ? [e] : [broken, advanced.OpeningDuels[1]] };
        Assert.Throws<InvalidDataException>(() => ExtractedAnalysisPolicy.Validate(result with { Statistics = changed }, roster));
    }
}
