using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class Phase2KillTests
{
    [Theory]
    [InlineData(false, false, false, false, true)]
    [InlineData(true, false, false, false, true)]
    [InlineData(false, true, false, false, true)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, false, true, false)]
    public void ReconcileAllDeaths(bool bot, bool friendly, bool duplicate, bool missingTeam, bool expected)
    {
        MatchPlayer Player(int id) => new()
        {
            MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(),
            TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid(),
            UserId = id.ToString(), DisplayName = id.ToString(), IsBot = bot
        };
        var a = Player(1); var b = Player(2);
        var sessions = new Dictionary<int, MatchPlayer> { [1] = a, [2] = b };
        var teams = new Dictionary<Guid, TeamSide> { [a.Id] = TeamSide.Alpha };
        if (!missingTeam) teams[b.Id] = friendly ? TeamSide.Alpha : TeamSide.Bravo;
        var death = new SourceGameEvent(10, 1, "player_death", new Dictionary<string, object>
            { ["attacker"] = 1, ["userid"] = 2, ["weapon"] = "ak47", ["headshot"] = false });
        var events = duplicate ? new[] { death, death } : new[] { death };
        var round = new SourceRound(1, 0, 0, 20, 3, 1, "Completed", events);
        var combat = new SourceServerCombatDecoder();
        combat.Rounds[1] = new(1, new SourceServerCombatDecoder.CombatLogEvent[]
        {
            new SourceServerCombatDecoder.KillEvent(new(1, 2, "CT", friendly ? "CT" : "TERRORIST", "ak47"))
        });
        Assert.Equal(expected, SourceKillReconciliation.TryReconcile([round],
            [new(1, 1, 0)], combat, sessions, teams));
    }
    [Theory]
    [InlineData(1, 1, false, false, true)]
    [InlineData(0, 0, false, false, true)]
    [InlineData(0, 1, false, false, false)]
    [InlineData(1, 1, true, true, true)]
    [InlineData(1, 1, true, false, false)]
    [InlineData(1, 1, false, true, false)]
    [InlineData(99, 1, false, false, false)]
    public void SelfWorldUnknownAndHeadshotEvidence(int demoAttacker, int serverAttacker,
        bool demoHeadshot, bool serverHeadshot, bool expected)
    {
        var player = new MatchPlayer { MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(),
            TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid(),
            UserId = "one", DisplayName = "one" };
        var death = new SourceGameEvent(10, 1, "player_death", new Dictionary<string, object>
            { ["attacker"] = demoAttacker, ["userid"] = 1, ["weapon"] = "world", ["headshot"] = demoHeadshot });
        var combat = new SourceServerCombatDecoder();
        combat.Rounds[1] = new(1, [new SourceServerCombatDecoder.KillEvent(
            new(serverAttacker, 1, "CT", "CT", "world", serverHeadshot))]);
        Assert.Equal(expected, SourceKillReconciliation.TryReconcile(
            [new(1, 0, 0, 20, 3, 1, "Completed", [death])], [new(1, 1, 0)], combat,
            new Dictionary<int, MatchPlayer> { [1] = player },
            new Dictionary<Guid, TeamSide> { [player.Id] = TeamSide.Alpha }));
    }

}
