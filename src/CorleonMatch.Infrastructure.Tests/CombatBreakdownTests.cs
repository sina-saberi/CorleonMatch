using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class CombatBreakdownTests
{
    private static MatchPlayer Player(string user) => new()
    {
        UserId = user, DisplayName = user, MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(),
        TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid()
    };

    private static SourceGameEvent Death(int attacker, int victim, string weapon, bool headshot = false) =>
        new(10, 0, "player_death", new Dictionary<string, object>
        { ["attacker"] = attacker, ["userid"] = victim, ["weapon"] = weapon, ["headshot"] = headshot });

    [Fact]
    public void HalftimeReconnectFriendlySelfAndWorldDeathsKeepCorrectSideTotals()
    {
        var alpha = Player("alpha");
        var teammate = Player("teammate");
        var bravo = Player("bravo");
        var sessions = new Dictionary<int, MatchPlayer> { [1] = alpha, [4] = alpha, [2] = teammate, [3] = bravo };
        var teams = new Dictionary<Guid, TeamSide> { [alpha.Id] = TeamSide.Alpha, [teammate.Id] = TeamSide.Alpha, [bravo.Id] = TeamSide.Bravo };
        SourceRound[] rounds =
        [
            new(1, 0, 0, 20, 3, 7, "Completed", [Death(1, 3, " weapon_AK47 ", true), Death(2, 1, "m4a1")]),
            new(2, 0, 30, 50, 2, 8, "Completed", [Death(4, 3, "ak47"), Death(4, 2, "ak47"), Death(4, 4, "world")]),
            new(3, 0, 60, 80, 3, 7, "Completed", [Death(0, 4, "world")]),
            new(4, 0, 90, null, null, null, "Incomplete", [Death(4, 3, "awp")])
        ];
        ExtractedRound[] official =
        [
            new(1, 0, 0, 20, true, "Alpha", "Alpha", null, "{}"),
            new(2, 0, 30, 50, true, "Bravo", "Alpha", null, "{}"),
            new(3, 0, 60, 80, true, "Bravo", "Bravo", null, "{}")
        ];
        var report = SourceCombatBreakdown.Build(alpha.Id, rounds, official, sessions, teams);
        Assert.Equal(new PlayerWeaponResult("ak47", 2, 1), Assert.Single(report.Weapons));
        var ct = report.Sides.Single(s => s.Side == "ct");
        var t = report.Sides.Single(s => s.Side == "t");
        Assert.Equal((1, 1, 1, 1), (ct.Rounds, ct.Kills, ct.Deaths, ct.Headshots));
        Assert.Equal((2, 1, 2, 0), (t.Rounds, t.Kills, t.Deaths, t.Headshots));
    }

    [Fact]
    public void CompleteZeroKillsHasEmptyWeaponListRatherThanMissingCoverage()
    {
        var player = Player("alpha");
        var result = SourceCombatBreakdown.Build(player.Id,
            [new(1, 0, 1, 10, 3, 7, "Completed", [])],
            [new(1, 0, 1, 10, true, "Alpha", "Alpha", null, "{}")],
            new Dictionary<int, MatchPlayer> { [1] = player },
            new Dictionary<Guid, TeamSide> { [player.Id] = TeamSide.Alpha });
        Assert.Empty(result.Weapons);
        Assert.Equal(0, result.Sides.Sum(s => s.Kills));
        Assert.Equal(1, result.Sides.Sum(s => s.Rounds));
    }

    [Fact]
    public void PublicationRejectsWeaponAndSideTotalsThatDoNotMatchPlayerMetrics()
    {
        var player = Player("one");
        var weapon = new PlayerWeaponResult("ak47", 1, 1);
        var breakdown = new PlayerCombatBreakdown([weapon],
            [new("ct", 1, 1, 0, 1, [weapon]), new("t", 0, 0, 0, 0, [])]);
        var stats = new ExtractedPlayerResult(player.Id, 1, 1, 0, null, 1, null, null, null, "{}", breakdown);
        ExtractionResult Result(ExtractedPlayerResult row) => new("analysis/test", "{}",
            [new(1, 0, 1, 10, true, "Alpha", "Alpha", null, "{}")], [row]);
        ExtractedAnalysisPolicy.Validate(Result(stats), [player]);
        // Historical rows without the new breakdown remain valid and unknown.
        ExtractedAnalysisPolicy.Validate(Result(stats with { CombatBreakdown = null }), [player]);
        Assert.Throws<InvalidDataException>(() => ExtractedAnalysisPolicy.Validate(
            Result(stats with { CombatBreakdown = breakdown with { Weapons = [] } }), [player]));
        Assert.Throws<InvalidDataException>(() => ExtractedAnalysisPolicy.Validate(
            Result(stats with { CombatBreakdown = breakdown with { Sides = [breakdown.Sides[0], breakdown.Sides[0]] } }), [player]));
    }
}
