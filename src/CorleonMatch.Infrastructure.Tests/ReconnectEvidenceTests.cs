using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class ReconnectEvidenceTests
{
    [Theory]
    [InlineData(20, 20, 1)]
    [InlineData(40, 40, 1)]
    [InlineData(10, 20, 0)]
    public void ReconnectedContributorsShareOneAssistThreshold(int before, int after, int expected)
    {
        var run = Guid.NewGuid();
        var combat = new SourceServerCombatDecoder();
        combat.Read($"""
            CORLEON run={run} map=0 seq=1 phase=Live
            World triggered "Round_Start"
            "A<1><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "ak47" (damage "{before}") (damage_armor "0") (health "{100-before}") (armor "0")
            "A<1><BOT><CT>" disconnected (reason "timed out")
            "A<4><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "ak47" (damage "{after}") (damage_armor "0") (health "{100-before-after}") (armor "0")
            "B<2><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "ak47" (damage "100") (damage_armor "0") (health "0") (armor "0")
            "B<2><BOT><CT>" killed "C<3><BOT><TERRORIST>" with "ak47"
            World triggered "Round_End"
            CORLEON_ROUND run={run} map=0 seq=2 alpha=1 bravo=0
            """, run, 0);
        var assists = combat.CalculateAssists(new Dictionary<int, int> { [1] = 1, [4] = 1 });
        Assert.Equal(expected, assists.GetValueOrDefault(1));
        Assert.Equal(expected, assists.Values.Sum());
        // A reconnecting killer cannot assist their own kill through an old session.
        combat.Rounds[2] = combat.Rounds[2] with
        { Events = [.. combat.Rounds[2].Events.Take(combat.Rounds[2].Events.Count - 1), new SourceServerCombatDecoder.KillEvent(new(4, 3, "CT", "TERRORIST", "ak47"))] };
        Assert.Equal(0, combat.CalculateAssists(new Dictionary<int, int> { [1] = 1, [4] = 1 }).GetValueOrDefault(1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void DisconnectPreservesDamageAssistsAndOrderedDeaths(int disconnected)
    {
        var run = Guid.NewGuid();
        var combat = new SourceServerCombatDecoder();
        combat.Read($"""
            CORLEON run={run} map=0 seq=1 phase=Live
            World triggered "Round_Start"
            "A<1><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "ak47" (damage "40") (damage_armor "0") (health "60") (armor "0")
            "A<{disconnected}><BOT><CT>" disconnected (reason "timed out")
            "B<2><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "ak47" (damage "100") (damage_armor "0") (health "0") (armor "0")
            "B<2><BOT><CT>" killed "C<3><BOT><TERRORIST>" with "ak47"
            World triggered "Round_End"
            CORLEON_ROUND run={run} map=0 seq=2 alpha=1 bravo=0
            """, run, 0);
        var players = Enumerable.Range(1, 3).Select(i => new MatchPlayer
        {
            UserId = i.ToString(), DisplayName = i.ToString(), MapMatchId = Guid.NewGuid(),
            TournamentId = Guid.NewGuid(), TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid()
        }).ToArray();
        var sessions = players.Select((p, i) => (p, i)).ToDictionary(x => x.i + 1, x => x.p);
        var teams = players.Select((p, i) => (p, i)).ToDictionary(x => x.p.Id, x => x.i < 2 ? TeamSide.Alpha : TeamSide.Bravo);
        var death = new SourceGameEvent(10, 0, "player_death", new Dictionary<string, object>
        { ["attacker"] = 2, ["userid"] = 3, ["weapon"] = "ak47", ["headshot"] = false });
        SourceRound[] rounds = [new(1, 0, 0, 20, 3, 7, "Completed", [death])];
        SourceServerEvidenceDecoder.RoundScore[] scores = [new(2, 1, 0)];

        Assert.True(combat.AssistCoverageComplete);
        Assert.Equal(1, combat.CalculateAssists()[1]);
        var (damage, unknown) = combat.CalculateEnemyDamage();
        Assert.Empty(unknown);
        Assert.Equal(40, damage[1]);
        Assert.Equal(60, damage[2]);
        Assert.True(SourceDamageReconciliation.TryReconcile(rounds, scores, combat, sessions, teams, false));
        Assert.True(SourceKillReconciliation.Ordered(rounds, scores, combat, sessions, teams));

        // A missing lethal attack is still rejected even with a disconnect.
        combat.Rounds[2] = combat.Rounds[2] with
        { Events = combat.Rounds[2].Events.Where(e => e is not SourceServerCombatDecoder.DamageEvent d || d.Value.HealthAfter != 0).ToArray() };
        Assert.False(SourceDamageReconciliation.TryReconcile(rounds, scores, combat, sessions, teams, false));
    }

    [Fact]
    public void DamageToAChangedSessionStillRequiresKnownHealth()
    {
        var run = Guid.NewGuid();
        var combat = new SourceServerCombatDecoder();
        combat.Read($"""
            CORLEON run={run} map=0 seq=1 phase=Live
            World triggered "Round_Start"
            "C<3><BOT><TERRORIST>" joined team "CT"
            "A<1><BOT><TERRORIST>" attacked "C<3><BOT><CT>" with "ak47" (damage "40") (damage_armor "0") (health "60") (armor "0")
            World triggered "Round_End"
            CORLEON_ROUND run={run} map=0 seq=2 alpha=1 bravo=0
            """, run, 0);
        Assert.False(combat.AssistCoverageComplete);
        Assert.Contains(1, combat.CalculateEnemyDamage().UnknownPlayers);
    }
}
