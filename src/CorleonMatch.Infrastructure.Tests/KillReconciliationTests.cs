using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public class KillReconciliationTests
{
    private static readonly Guid RunId = new("123e4567-e89b-12d3-a456-426614174000");
    private static readonly int MapIndex = 0;

    [Fact]
    public void NormalEnemyKillParsedOnce()
    {
        var decoder = new SourceServerCombatDecoder();
        var logLines = new[]
        {
            "CORLEON run=123e4567-e89b-12d3-a456-426614174000 map=0 seq=1 phase=Live",
            "World triggered \"Round_Start\"",
            "\"Attacker<1><0><TERRORIST><CT>\" killed \"Victim<2><0><TERRORIST><CT>\" with \"Weapon\"",
            "World triggered \"Round_End\"",
            "CORLEON_ROUND run=123e4567-e89b-12d3-a456-426614174000 map=0 seq=1 alpha=1 bravo=0"
        };

        decoder.Read(string.Join("\n", logLines), RunId, MapIndex);

        var kills = decoder.Rounds[1].Kills;
        Assert.Single(kills);
        Assert.Equal(1, kills[0].AttackerUserId);
        Assert.Equal(2, kills[0].VictimUserId);
        Assert.Equal("TERRORIST", kills[0].AttackerTeam);
        Assert.Equal("CT", kills[0].VictimTeam);
        Assert.Equal("Weapon", kills[0].Weapon);
    }

    [Fact]
    public void TeamKillParsedWithSameTeams()
    {
        var decoder = new SourceServerCombatDecoder();
        var logLines = new[]
        {
            "CORLEON run=123e4567-e89b-12d3-a456-426614174000 map=0 seq=1 phase=Live",
            "World triggered \"Round_Start\"",
            "\"Attacker<1><0><TERRORIST><TERRORIST>\" killed \"Victim<2><0><TERRORIST><TERRORIST>\" with \"Weapon\"",
            "World triggered \"Round_End\"",
            "CORLEON_ROUND run=123e4567-e89b-12d3-a456-426614174000 map=0 seq=1 alpha=1 bravo=0"
        };

        decoder.Read(string.Join("\n", logLines), RunId, MapIndex);

        var kills = decoder.Rounds[1].Kills;
        Assert.Single(kills);
        Assert.Equal(1, kills[0].AttackerUserId);
        Assert.Equal(2, kills[0].VictimUserId);
        Assert.Equal("TERRORIST", kills[0].AttackerTeam);
        Assert.Equal("TERRORIST", kills[0].VictimTeam);
        Assert.Equal("Weapon", kills[0].Weapon);
    }

    [Fact]
    public void ReplaySameCompleteRoundTwiceDoesNotDoubleCountKills()
    {
        var decoder = new SourceServerCombatDecoder();
        var logLines = new[]
        {
            "CORLEON run=123e4567-e89b-12d3-a456-426614174000 map=0 seq=1 phase=Live",
            "World triggered \"Round_Start\"",
            "\"Attacker<1><0><TERRORIST><CT>\" killed \"Victim<2><0><TERRORIST><CT>\" with \"Weapon\"",
            "World triggered \"Round_End\"",
            "CORLEON_ROUND run=123e4567-e89b-12d3-a456-426614174000 map=0 seq=1 alpha=1 bravo=0"
        };

        decoder.Read(string.Join("\n", logLines), RunId, MapIndex);
        decoder.Read(string.Join("\n", logLines), RunId, MapIndex);

        var kills = decoder.Rounds[1].Kills;
        Assert.Single(kills);
    }
}
