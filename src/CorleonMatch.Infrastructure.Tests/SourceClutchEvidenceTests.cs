using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class SourceClutchEvidenceTests
{
    [Theory]
    [InlineData("valid")]
    [InlineData("objectiveOnly")]
    [InlineData("gap")]
    [InlineData("missingIdentity")]
    [InlineData("wrongSurvivor")]
    [InlineData("wrongDeathOrder")]
    [InlineData("missingTeamEvent")]
    public void ReconnectLifeRequiresContinuousIdentitiesDeathsAndFinalSurvivors(string scenario)
    {
        var players = Enumerable.Range(1, 3).Select(i => new MatchPlayer
        {
            UserId = i.ToString(), DisplayName = i.ToString(), MapMatchId = Guid.NewGuid(),
            TournamentId = Guid.NewGuid(), TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid()
        }).ToArray();
        var sessions = new Dictionary<int, MatchPlayer> { [1] = players[0], [2] = players[1], [3] = players[2], [4] = players[1] };
        var teams = players.Select((p, i) => (p, i)).ToDictionary(x => x.p.Id, x => x.i < 2 ? TeamSide.Alpha : TeamSide.Bravo);
        var run = Guid.NewGuid();
        var evidence = new SourceFirearmEvidence();
        var seq = 0;
        void Row(string kind, string fields = "", int round = 1, int alpha = 0)
        {
            seq++;
            evidence.Observe($"CMCAP v=1 run={run} map=0 session=1 seq={seq} tick={seq} kind={kind} round={round} phase=Live alpha={alpha} bravo=0 {fields}", run, 0);
        }
        Row("begin", "participation=1", 0);
        foreach (var uid in new[] { 1, 2, 3, 4 })
        {
            if (uid == 4 && scenario == "missingIdentity") continue;
            Row("identity", $"uid={uid} serial={uid} player={(uid == 4 ? 2 : uid)}", 0);
        }
        foreach (var uid in new[] { 1, 2, 3 }) Row("player_spawn", $"uid={uid} serial={uid} team={(uid == 3 ? 2 : 3)}", 0);
        Row("round_start");
        if (scenario == "objectiveOnly")
        {
            foreach (var uid in new[] { 1, 2, 3 }) Row("participation", $"player={uid} played=1 survived=1");
            Row("round_end", alpha: 1);
            Row("end", $"outcome=complete events={seq + 1} participation=1", alpha: 1);
            SourceRound[] objectiveDemo = [new(1, 0, 100, 150, 3, 7, "Completed", [])];
            SourceServerEvidenceDecoder.RoundScore[] objectiveScores = [new(1, 1, 0)];
            ExtractedRound[] objectiveOfficial = [new(1, 0, 100, 150, true, "Alpha", "Alpha", null, "{}")];
            var objectiveCombat = new SourceServerCombatDecoder();
            objectiveCombat.Rounds[1] = new(1, []);
            var objectiveClutches = evidence.ReadClutches(players, sessions, teams, objectiveScores, objectiveOfficial,
                objectiveDemo, objectiveCombat, true, evidence.ReadParticipation(players, objectiveScores, false));
            var attempt = Assert.Single(objectiveClutches!);
            Assert.Equal(players[2].Id, attempt.MatchPlayerId);
            Assert.Equal((2, "Lost", 100), (attempt.Opponents, attempt.Outcome, attempt.StartTick));
            return;
        }
        Row("player_death", "uid=2 serial=2 team=3 attacker=3 weapon=ak47 headshot=0");
        Row("player_disconnect", "uid=2 serial=2 team=3");
        Row("player_spawn", "uid=9 serial=9 team=1"); // Unadmitted spectator.
        Row("player_spawn", "uid=4 serial=4 team=3");
        Row("player_team", "uid=4 serial=4 team=3 newTeam=0 oldTeam=3");
        Row("player_team", "uid=4 serial=4 team=0 newTeam=3 oldTeam=0"); // Team selection is not a respawn.
        if (scenario == "gap") seq++;
        Row("player_death", "uid=3 serial=3 team=2 attacker=1 weapon=ak47 headshot=0");
        Row("participation", "player=1 played=1 survived=1");
        Row("participation", $"player=2 played=1 survived={(scenario == "wrongSurvivor" ? 1 : 0)}");
        Row("participation", "player=3 played=1 survived=0");
        Row("round_end", alpha: 1);
        Row("end", $"outcome=complete events={seq + 1} participation=1", alpha: 1);
        SourceGameEvent Event(int tick, string name, Dictionary<string, object> fields) => new(tick, 0, name, fields);
        SourceGameEvent Death(int tick, int a, int v) => Event(tick, "player_death", new() { ["attacker"] = a, ["userid"] = v, ["weapon"] = "ak47", ["headshot"] = false });
        var changes = new[] { Event(115, "player_disconnect", new() { ["userid"] = 2 }), Event(120, "player_team", new() { ["userid"] = 4, ["team"] = 0, ["oldteam"] = 3 }) };
        SourceRound[] demo = [new(1, 0, 100, 150, 3, 7, "Completed", [Death(110, 3, 2), .. scenario == "missingTeamEvent" ? changes.Take(1) : changes, Death(130, 1, 3)])];
        SourceServerEvidenceDecoder.RoundScore[] scores = [new(1, 1, 0)];
        ExtractedRound[] official = [new(1, 0, 100, 150, true, "Alpha", "Alpha", null, "{}")];
        var combat = new SourceServerCombatDecoder();
        SourceServerCombatDecoder.CombatLogEvent[] kills = [new SourceServerCombatDecoder.KillEvent(new(3, 2, "TERRORIST", "CT", "ak47")), new SourceServerCombatDecoder.KillEvent(new(1, 3, "CT", "TERRORIST", "ak47"))];
        combat.Rounds[1] = new(1, scenario == "wrongDeathOrder" ? kills.Reverse().ToArray() : kills);
        var participation = evidence.ReadParticipation(players, scores, false);
        var clutches = evidence.ReadClutches(players, sessions, teams, scores, official, demo, combat, true, participation);
        if (scenario != "valid") { Assert.Null(clutches); return; }
        var win = Assert.Single(clutches!, c => c.Outcome == "Won");
        Assert.Equal(players[0].Id, win.MatchPlayerId);
        Assert.Equal(1, win.Opponents);
        Assert.Equal(120, win.StartTick);
        Assert.DoesNotContain(clutches!, c => c.MatchPlayerId == players[1].Id);
        var totals = players.Select(p => new ExtractedPlayerResult(p.Id, 1, 0, 0, 0, 0, 0, null, null, "{}")).ToArray();
        var stats = SourceAdvancedStatistics.Build(players, sessions, teams, demo, official, scores, combat, totals,
            true, true, new SourceEntityStatisticsCollector(), changes, participation: participation, reconciledClutches: clutches);
        Assert.True(stats.OrderedCombatComplete);
        Assert.Equal(win, Assert.Single(stats.Clutches, c => c.Outcome == "Won"));
    }
}
