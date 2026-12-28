using System.Text.Json;
using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Statistics;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class TournamentStatisticsPolicyTests
{
    [Fact]
    public void TournamentWinnerUsesAggregateRoundsAndRequiresCompleteScores()
    {
        var map = ReportMap(16, 0, 0, 0, 0);
        var first = map with { AlphaScore = 5, BravoScore = 11 };
        var second = map with { AlphaScore = 10, BravoScore = 6 };
        Assert.Equal("Bravo", TournamentStatisticsCalculator.Winner([first, second]));
        Assert.Equal("Alpha", TournamentStatisticsCalculator.Winner([first with { AlphaScore = 11, BravoScore = 5 }, second]));
        Assert.Equal("Draw", TournamentStatisticsCalculator.Winner([first, first with { AlphaScore = 11, BravoScore = 5 }]));
        Assert.Null(TournamentStatisticsCalculator.Winner([first, second with { Completed = false }]));
        Assert.Null(TournamentStatisticsCalculator.Winner([first, second with { AlphaScore = null }]));
        Assert.Null(TournamentStatisticsCalculator.Winner([]));
    }

    [Fact]
    public void ReferenceRatingIsOneAndUnknownInputCannotBecomeZero()
    {
        Assert.Equal(1m, CorleonRating.Calculate(14, 20, 3, 1500, 7));
        Assert.Null(CorleonRating.Calculate(14, 20, null, 1500, 7));
        Assert.Null(CorleonRating.Calculate(0, 0, 0, 0, 0));
    }

    [Fact]
    public void CombinedTournamentRatingUsesTotalsAndSharesExactMvpTies()
    {
        var first = ReportMap(2, 2, 1, 150, 1);
        var second = ReportMap(8, 1, 0, 200, 3);
        var report = TournamentStatisticsCalculator.Build([first, second]);
        var expected = CorleonRating.Calculate(3, 10, 1, 350, 4);
        Assert.Equal(expected, report.Players[0].Metrics["rating"].Value);
        Assert.NotEqual((first.Statistics!.Players[0].Rating + second.Statistics!.Players[0].Rating)/2, expected);
        Assert.Equal(2, report.Awards.Single(a => a.Key == "mvp").Winners.Count);
        var missing = second with { Players = second.Players.Select(p => p with { Assists = null }).ToArray() };
        Assert.Empty(TournamentStatisticsCalculator.Build([first, missing]).Awards.Single(a => a.Key == "mvp").Winners);
        var unknownRoster=second with {Players=[]};
        Assert.All(TournamentStatisticsCalculator.Build([first,unknownRoster]).Players,p=>Assert.Equal("IncompleteEvidence",p.Metrics["rating"].Status));
    }

    [Fact]
    public void VerifiedZeroParticipationMapsDoNotSuppressRatingsOrAwards()
    {
        var first = ReportMap(2, 2, 1, 150, 1);
        var second = ReportMap(8, 1, 0, 200, 3);
        var absent = second.Players[0] with { Rounds = 0, Kills = 0, Deaths = 0, Assists = 0, EffectiveEnemyDamage = 0 };
        second = second with { Players = [absent, second.Players[1]] };
        var report = TournamentStatisticsCalculator.Build([first, second]);
        var player = report.Players.Single(p => p.UserId == absent.UserId);
        Assert.Equal(CorleonRating.Calculate(2, 2, 1, 150, 1), player.Metrics["rating"].Value);
        Assert.DoesNotContain(report.Maps[1].Players, p => p.UserId == absent.UserId);
        Assert.NotEmpty(report.Awards.Single(a => a.Key == "mvp").Winners);
    }

    [Fact]
    public void DenominatorStatesAndDynamicWeaponSharesRemainHonest()
    {
        var map = ReportMap(4, 0, 0, 0, 4);
        var noKills = TournamentStatisticsCalculator.Build([map]);
        Assert.Equal("NoDeaths", noKills.Players[0].Metrics["kd"].Status);
        Assert.Equal("NoKills", noKills.Players[0].Metrics["hs"].Status);
        Assert.Equal("NotRecorded", noKills.Players[0].Metrics["accuracy"].Status);
        var weapons = new[] { new PlayerWeaponResult("knife", 7, 0), new("ak47", 6, 3), new("m4a1", 5, 2), new("awp", 4, 0), new("usp", 3, 1), new("deagle", 2, 1) };
        map = map with { Players = map.Players.Select(p => p with { Kills = 27, CombatBreakdown = new(weapons, []) }).ToArray() };
        var report = TournamentStatisticsCalculator.Build([map]);
        Assert.Equal(5, report.Weapons.Count);
        Assert.Equal("knife", report.Weapons[0].Weapon);
        Assert.Equal(14m/54m, report.Weapons[0].Share.Value);
        Assert.DoesNotContain(report.Weapons, w => w.Weapon == "deagle");
        Assert.Equal("ak47", SourceCombatBreakdown.NormalizeWeapon(" WEAPON_AK47 "));
        Assert.Equal("mp5navy", SourceCombatBreakdown.NormalizeWeapon("mp5"));
        map=map with {Players=map.Players.Select(p=>p with {Shots=1,Hits=0}).ToArray(),Statistics=map.Statistics! with {AccuracyStatus="Complete"}};
        var zeroAccuracy=TournamentStatisticsCalculator.Build([map]);
        Assert.Equal(0,zeroAccuracy.Players[0].Metrics["accuracy"].Value);
        Assert.Equal(2,zeroAccuracy.Awards.Single(a=>a.Key=="accuracy").Winners.Count);
        map=map with {Players=map.Players.Select(p=>p with {Shots=0,Hits=0}).ToArray()};
        Assert.Equal("NoShots",TournamentStatisticsCalculator.Build([map]).Players[0].Metrics["accuracy"].Status);
    }

    [Fact]
    public void AccuracyDeduplicatesDischargesAndPreservesMissingMissAndNoShotStates()
    {
        Assert.Equal((1, 1, "Complete"), FirearmAccuracy.Calculate([new("one", true, true),new("one", true, true)], true, true));
        Assert.Equal((1, 0, "Complete"), FirearmAccuracy.Calculate([new("miss", true, false)], true, true));
        Assert.Equal((0, 0, "NoShots"), FirearmAccuracy.Calculate([], true, true));
        Assert.Equal("NotRecorded", FirearmAccuracy.Calculate([], false, false).Status);
        Assert.Equal("IncompleteEvidence", FirearmAccuracy.Calculate([new("one", true, null)], true, true).Status);
        Assert.Equal("IncompleteEvidence", FirearmAccuracy.Calculate([new("one", true, true), new("one", true, false)], true, true).Status);
    }

    [Fact]
    public void TeamTotalsDeduplicateClutchRoundsAndKeepPistolHalfOpeners()
    {
        var map=ReportMap(4,2,0,100,2);
        var p=map.Players[0];
        var clutch=new ClutchEvidence(p.MatchPlayerId,Guid.NewGuid(),"Alpha","CT",1,10,2,"Won");
        map=map with { Statistics=map.Statistics! with {Clutches=[clutch,clutch]} };
        var report=TournamentStatisticsCalculator.Build([map]);
        var alpha=report.Teams.Single(t=>t.Team=="Alpha");
        Assert.Equal(1,alpha.Metrics["clutches"].Value);
        Assert.Equal(2,alpha.Metrics["pistolRounds"].Value);
        var substitute=map with {Players=[map.Players[1]],Statistics=map.Statistics! with {Players=[map.Statistics!.Players[1]],Clutches=[]}};
        Assert.Equal("Complete",TournamentStatisticsCalculator.Build([substitute,map]).Players.Single(x=>x.UserId==p.UserId).Metrics["rating"].Status);
    }

    [Fact]
    public void PlantsCountEvenWhenPlantingTeamLosesAndHeExcludesSelfFriendlyAndUnofficialDamage()
    {
        var f=new Fixture(2,1);
        var plant=new SourceGameEvent(150,1,"bomb_planted",new Dictionary<string,object>{["userid"]=1});
        var report=f.Build([f.Round(1,100,200,[plant],false)],["Bravo"],["Bravo"],configure:combat=>
        {
            combat.Plants.Add(new(1,1));
            combat.Rounds[1]=new(1,[
                new SourceServerCombatDecoder.DamageEvent(new(1,3,"TERRORIST","CT","hegrenade",200,0,0,100)),
                new SourceServerCombatDecoder.DamageEvent(new(1,2,"TERRORIST","TERRORIST","hegrenade",50,50,0,50)),
                new SourceServerCombatDecoder.DamageEvent(new(1,1,"TERRORIST","TERRORIST","hegrenade",50,50,0,50))]);
            combat.Rounds[999]=new(999,[new SourceServerCombatDecoder.DamageEvent(new(1,3,"TERRORIST","CT","hegrenade",500,0,0,500))]);
        });
        Assert.True(report.PlantsComplete);
        Assert.Equal("Alpha",Assert.Single(report.Plants).Team);
        Assert.Equal("T",report.Plants[0].Side);
        Assert.Equal(100,report.Players[0].EnemyHeDamage);
    }

    [Theory]
    [InlineData(false, true, "Won")]
    [InlineData(true, true, "Lost")]
    [InlineData(false, false, "Lost")]
    public void ClutchPreservesOriginalDifficultyObjectiveOutcomeAndSurvival(bool die, bool win, string outcome)
    {
        var fixture = new Fixture(2,3);
        var deaths = new List<SourceGameEvent> { fixture.Death(3,2,110) };
        // No enemy kills are required for an objective clutch victory.
        if (die) deaths.Add(fixture.Death(3,1,120));
        var stats = fixture.Build([fixture.Round(1,100,200,deaths.ToArray(),win)], ["Alpha"], [win ? "Alpha" : "Bravo"]);
        var clutch = Assert.Single(stats.Clutches, c => c.MatchPlayerId == fixture.Players[0].Id);
        Assert.Equal(3,clutch.Opponents);
        Assert.Equal(outcome,clutch.Outcome);
        Assert.Equal("CT",clutch.Side);
    }

    [Fact]
    public void StreakCarriesAcrossRoundsAndSideSwitchButResetsOnAnyDeath()
    {
        var f = new Fixture(1,1);
        var rounds = new[] { f.Round(1,100,200,[f.Death(1,2,110)]), f.Round(2,300,400,[f.Death(1,2,310)]) };
        var report = f.Build(rounds,["Alpha","Bravo"],["Alpha","Alpha"]);
        Assert.Equal(2,report.Players[0].LongestStreak);
        rounds[0] = f.Round(1,100,200,[f.Death(1,2,110),f.Death(0,1,120)]);
        Assert.Equal(1,f.Build(rounds,["Alpha","Bravo"],["Alpha","Alpha"]).Players[0].LongestStreak);
        var newMap = f.Build([rounds[1]],["Bravo"],["Alpha"]);
        Assert.Equal(1,newMap.Players[0].LongestStreak);
    }

    [Fact]
    public void OpeningDuelEvidenceSurvivesPersistenceAndHistoricalApiSerialization()
    {
        var f = new Fixture(1,1);
        var stats = f.Build([f.Round(1,100,200,[f.Death(1,2,110)])], ["Alpha"], ["Alpha"]);
        var restored = JsonSerializer.Deserialize<ExtractedStatistics>(JsonSerializer.Serialize(stats))!;
        Assert.Equal(1, restored.Players[0].OpeningKills);
        Assert.Equal(0, restored.Players[0].OpeningDeaths);
        var map = ReportMap(1,1,0,100,1) with { Statistics = restored };
        var historical = new HistoricalMapResult(Guid.NewGuid(), "Test", null, null, map, true, "Alpha");
        using var api = JsonDocument.Parse(JsonSerializer.Serialize(historical, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var player = api.RootElement.GetProperty("result").GetProperty("statistics").GetProperty("players")[0];
        Assert.Equal(1, player.GetProperty("openingKills").GetInt32());
        Assert.Equal(0, player.GetProperty("openingDeaths").GetInt32());
        var legacy = JsonSerializer.Deserialize<AdvancedPlayerStatistics>("{}")!;
        Assert.Null(legacy.OpeningKills);
        Assert.Null(legacy.OpeningDeaths);
    }


    [Fact]
    public void OpeningDuelsCountOnlyFirstEnemyDeathPerRound()
    {
        var f = new Fixture(3, 3);
        var stats = f.Build([
            f.Round(1,100,200,[f.Death(0,1,110),f.Death(2,3,120),f.Death(2,4,130),f.Death(2,5,140)]),
            f.Round(2,300,400,[f.Death(4,2,310),f.Death(3,5,320)]),
            f.Round(3,500,600,[])
        ], ["Alpha","Bravo","Alpha"], ["Alpha","Bravo","Alpha"]);
        Assert.Equal(new int?[] {0,1,0,1,0,0}, stats.Players.Select(p => p.OpeningKills));
        var openings = stats.OpeningDuels!;
        Assert.Equal(new[] { 1, 2 }, openings.Select(e => e.RoundSequence));
        Assert.Equal(new[] { 130, 310 }, openings.Select(e => e.Tick));
        Assert.All(openings, e => { Assert.Null(e.KillerPosition); Assert.Null(e.VictimPosition); });
        Assert.Equal(new int?[] {0,1,0,1,0,0}, stats.Players.Select(p => p.OpeningDeaths));
    }

    [Fact]
    public void OpeningDuelsRemainUnknownWhenNativeOrderDisagrees()
    {
        var f = new Fixture(1,2);
        var stats = f.Build([f.Round(1,100,200,[f.Death(1,2,110),f.Death(1,3,120)])],
            ["Alpha"], ["Alpha"], reverseNative:true);
        Assert.Null(stats.OpeningDuels);
        Assert.All(stats.Players, p =>
        {
            Assert.Null(p.OpeningKills);
            Assert.Null(p.OpeningDeaths);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OpeningPositionsMustBelongToTheExistingSelectedEnemyDeath(bool matches)
    {
        var fixture = new Fixture(1, 2);
        var captured = new SourceFirearmEvidence.CapturedDeathPosition(1, fixture.Players[0].Id,
            fixture.Players[matches ? 1 : 2].Id, "ak47", new(-129.25, 255, 32), new(0, 128.5, 0), 42, 900);
        var activity = new SourceFirearmEvidence.PlayerActivity(null, null, DeathPositions: [captured]);
        var stats = fixture.Build([fixture.Round(1,100,200,[fixture.Death(1,2,110),fixture.Death(1,3,120)])],
            ["Alpha"], ["Alpha"], activity: activity);
        var opening = Assert.Single(stats.OpeningDuels!);
        Assert.Equal(110, opening.Tick);
        Assert.Equal(fixture.Players[1].Id, opening.VictimMatchPlayerId);
        if (matches)
        {
            Assert.Equal(captured.KillerPosition, opening.KillerPosition);
            Assert.Equal(captured.VictimPosition, opening.VictimPosition);
            Assert.Equal(42, opening.CaptureSequence);
        }
        else { Assert.Null(opening.KillerPosition); Assert.Null(opening.CaptureSequence); }
    }

    [Fact]
    public void TradeKillCountsOnlyRepliesInsideFiveDemoSeconds()
    {
        var fixture = new Fixture(2, 2);
        var rounds = new[]
        {
            fixture.Round(1, 100, 800, [fixture.Death(1, 3, 110), fixture.Death(4, 1, 410)]),
            fixture.Round(2, 900, 1600, [fixture.Death(1, 3, 910), fixture.Death(4, 1, 1311)])
        };
        var stats = fixture.Build(rounds, ["Alpha", "Alpha"], ["Bravo", "Bravo"], secondsPerTick: 0.015);
        Assert.Equal(new int?[] { 0, 0, 0, 1 }, stats.Players.Select(p => p.TradeKills));
    }

    [Fact]
    public void DefusesAndFriendlyDamageRequireVerifiedOfficialEvidence()
    {
        var fixture = new Fixture(2, 2);
        var decoder = new SourceRoundDecoder();
        decoder.Observe(new(100, 0, "round_start", new Dictionary<string, object>()));
        decoder.Observe(new(180, 1, "round_end", new Dictionary<string, object> { ["winner"] = 3, ["reason"] = 6 }));
        decoder.Observe(new(180, 2, "bomb_defused", new Dictionary<string, object> { ["userid"] = 1 }));
        var stats = fixture.Build(decoder.Rounds.ToArray(), ["Alpha"], ["Alpha"], configure: combat =>
        {
            combat.Rounds[1] = new(1, [
                new SourceServerCombatDecoder.DamageEvent(new(1, 2, "CT", "CT", "usp", 7, 93, 0, 7)),
                new SourceServerCombatDecoder.DamageEvent(new(1, 1, "CT", "CT", "hegrenade", 12, 88, 0, 12))
            ]) { Defusers = [1] };
        });
        Assert.Equal(new int?[] { 1, 0, 0, 0 }, stats.Players.Select(p => p.BombDefuses));
        Assert.Equal(new int?[] { 7, 0, 0, 0 }, stats.Players.Select(p => p.FriendlyFireDamage));
        var missing = fixture.Build(decoder.Rounds.ToArray(), ["Alpha"], ["Alpha"]);
        Assert.All(missing.Players, p => Assert.Null(p.BombDefuses));
    }


    [Fact]
    public void WrongNativeDeathOrderFailsClosedWithoutInventingStreaks()
    {
        var f = new Fixture(1,2);
        var round = f.Round(1,100,200,[f.Death(1,2,110),f.Death(1,3,120)]);
        var stats = f.Build([round],["Alpha"],["Alpha"], reverseNative:true);
        Assert.False(stats.OrderedCombatComplete);
        Assert.All(stats.Players,p => Assert.Null(p.LongestStreak));
    }

    [Fact]
    public void UtilityEvidencePreservesUnofficialFlashAndOfficialSmokeWithoutInventingThrowers()
    {
        var f = new Fixture(1,1);
        var collector = new SourceEntityStatisticsCollector();
        collector.Flash.Add((250,1,1,4.2,255,"{}"));
        var smoke = new SourceGameEvent(150,2,"smokegrenade_detonate",new Dictionary<string,object>{["userid"]=1,["x"]=1f,["y"]=2f,["z"]=3f});
        var stats = f.Build([f.Round(1,100,200,[])],["Alpha"],["Alpha"], collector:collector, extra:[smoke]);
        var flash = stats.Utility.Single(u => u.Kind == "FlashParameters");
        Assert.False(flash.Official);Assert.Null(flash.ThrowerId);Assert.Equal(4.2,flash.DurationParameter);
        var savedSmoke = stats.Utility.Single(u => u.Kind == "smokegrenade_detonate");
        Assert.True(savedSmoke.Official);Assert.Equal(f.Players[0].Id,savedSmoke.ThrowerId);Assert.Equal(3,savedSmoke.Z);
    }

    [Fact]
    public void PlayerResourceObservationsEstablishAliveStateWhenIndividualDefaultsAreOmitted()
    {
        var collector=new SourceEntityStatisticsCollector();
        var bytes=new byte[132];System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(32,4),42);
        using var identity=JsonDocument.Parse(JsonSerializer.Serialize(new{kind="identitySnapshot",slot=0,hasUserData=true,hex=Convert.ToHexString(bytes)}));
        collector.Observe(identity.RootElement,null);
        using var resource=JsonDocument.Parse("""{"kind":"entityUpdate","class":"DT_CSPlayerResource","properties":[{"name":"m_iHealth.001","value":100}]}""");
        collector.Observe(resource.RootElement,null);
        using var marker=JsonDocument.Parse("""{"kind":"gameEvent"}""");
        collector.Observe(marker.RootElement,new(1,0,"round_start",new Dictionary<string,object>()));
        Assert.Contains(42,collector.AliveAtStart[1]);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(32,4),43);
        using var replacement=JsonDocument.Parse(JsonSerializer.Serialize(new{kind="identitySnapshot",slot=0,hasUserData=true,hex=Convert.ToHexString(bytes)}));
        collector.Observe(replacement.RootElement,null);
        collector.Observe(marker.RootElement,new(3,0,"round_start",new Dictionary<string,object>()));
        Assert.DoesNotContain(43,collector.AliveAtStart[3]);
        using var dead=JsonDocument.Parse("""{"kind":"entityUpdate","class":"DT_CSPlayerResource","properties":[{"name":"m_iHealth.001","value":100},{"name":"m_bAlive.001","value":0}]}""");
        collector.Observe(dead.RootElement,null);
        collector.Observe(marker.RootElement,new(4,0,"round_start",new Dictionary<string,object>()));
        Assert.DoesNotContain(43,collector.AliveAtStart[4]);
    }

    [Fact]
    public void OpeningRosterIncludesRespawnUpdatesDeliveredAfterRoundStartButBeforeCombat()
    {
        var collector = new SourceEntityStatisticsCollector();
        var bytes = new byte[132];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(32, 4), 28);
        using var identity = JsonDocument.Parse(JsonSerializer.Serialize(new { kind = "identitySnapshot", slot = 6, hasUserData = true, hex = Convert.ToHexString(bytes) }));
        using var marker = JsonDocument.Parse("""{"kind":"gameEvent"}""");
        using var alive = JsonDocument.Parse("""{"kind":"entityUpdate","class":"DT_CSPlayerResource","properties":[{"name":"m_bAlive.007","value":1}]}""");
        collector.Observe(identity.RootElement, null);
        collector.Observe(marker.RootElement, new(6880, 0, "round_start", new Dictionary<string, object>()));
        Assert.DoesNotContain(28, collector.AliveAtStart[6880]);
        collector.Observe(alive.RootElement, null);
        Assert.Contains(28, collector.AliveAtStart[6880]);

        var late = new SourceEntityStatisticsCollector();
        late.Observe(identity.RootElement, null);
        late.Observe(marker.RootElement, new(6880, 0, "round_start", new Dictionary<string, object>()));
        late.Observe(marker.RootElement, new(6900, 0, "weapon_fire", new Dictionary<string, object>()));
        late.Observe(alive.RootElement, null);
        Assert.DoesNotContain(28, late.AliveAtStart[6880]);
    }

    [Fact]
    public void WorldDamageUpdatesHealthWithoutCreditingAPlayerOrInvalidatingAssists()
    {
        var run = Guid.NewGuid();
        var decoder = new SourceServerCombatDecoder();
        decoder.Read($"""
            CORLEON run={run} map=1 seq=1 phase=Live
            World triggered "Round_Start"
            CMCAP v=1 run={run} map=1 session=1 seq=2 tick=10 kind=player_hurt round=1 phase=Live alpha=0 bravo=0 uid=23 serial=5634 team=3 attacker=0 attackerSerial=0 attackerTeam=0 weapon= damage=3 armorDamage=0 health=97 armor=0 hitgroup=1 candidate=0
            "A<25><BOT><TERRORIST>" attacked "C<23><BOT><CT>" with "galil" (damage "40") (damage_armor "0") (health "57") (armor "0")
            "B<26><BOT><TERRORIST>" attacked "C<23><BOT><CT>" with "galil" (damage "100") (damage_armor "0") (health "0") (armor "0")
            "B<26><BOT><TERRORIST>" killed "C<23><BOT><CT>" with "galil"
            World triggered "Round_End"
            CORLEON_ROUND run={run} map=1 seq=3 alpha=1 bravo=0
            """, run, 1);
        Assert.True(decoder.AssistCoverageComplete);
        Assert.Equal(1, decoder.CalculateAssists().GetValueOrDefault(25));
        var (damage, unknown) = decoder.CalculateEnemyDamage();
        Assert.Empty(unknown);
        Assert.Equal(40, damage[25]);
        Assert.Equal(57, damage[26]);
        Assert.Equal(97, damage.Values.Sum());
    }

    [Theory]
    [InlineData(39, false)]
    [InlineData(40, true)]
    public void NativeDamageCapsOverkillAndRetainsFortyHpAssistThreshold(int contribution, bool assist)
    {
        var run = Guid.NewGuid();var decoder = new SourceServerCombatDecoder();
        decoder.Read($"""
            CORLEON run={run} map=0 seq=1 phase=Live
            World triggered "Round_Start"
            "A<1><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "hegrenade" (damage "{contribution}") (damage_armor "0") (health "{100-contribution}") (armor "0")
            "B<2><BOT><CT>" attacked "C<3><BOT><TERRORIST>" with "ak47" (damage "200") (damage_armor "0") (health "0") (armor "0")
            "B<2><BOT><CT>" killed "C<3><BOT><TERRORIST>" with "ak47"
            World triggered "Round_End"
            CORLEON_ROUND run={run} map=0 seq=2 alpha=1 bravo=0
            """,run,0);
        Assert.Equal(100-contribution,decoder.Rounds[2].Attacks[1].EffectiveDamage);
        Assert.Equal(assist?1:0,decoder.CalculateAssists().GetValueOrDefault(1));
    }

    [Fact]
    public void DisconnectKeepsOtherPlayersSurvivalAndReconciledOpeningKills()
    {
        var fixture = new Fixture(2, 1);
        var disconnect = new SourceGameEvent(150, 0, "player_disconnect",
            new Dictionary<string, object> { ["userid"] = 2 });
        var round = fixture.Round(1, 100, 200, [fixture.Death(1, 3, 110), disconnect]);
        var stats = fixture.Build([round], ["Alpha"], ["Alpha"], extra: [disconnect], configure: combat =>
            combat.Rounds[1] = combat.Rounds[1] with { Events = [.. combat.Rounds[1].Events, new SourceServerCombatDecoder.SessionEvent(2)] });
        Assert.False(stats.OrderedCombatComplete); // Clutches still require stable life evidence.
        Assert.Equal(new int?[] { 1, 0, 0 }, stats.Players.Select(p => p.RoundsSurvived));
        Assert.Equal(new int?[] { 1, 0, 0 }, stats.Players.Select(p => p.OpeningKills));
        Assert.All(stats.Players, p => Assert.NotNull(p.Rating));
    }

    private static TournamentMapResult ReportMap(int rounds,int kills,int assists,int damage,int survived)
    {
        var roster = Enumerable.Range(1,2).Select(i => new TournamentPlayerResult(i.ToString(),"Player "+i,i==2,i==1?"Alpha":"Bravo",
            rounds,kills,0,assists,0,damage,null,null,"{}",new([],[]),Guid.NewGuid())).ToArray();
        var advanced = roster.Select(p => new AdvancedPlayerStatistics(p.MatchPlayerId,survived,kills,0,
            CorleonRating.Calculate(kills,rounds,assists,damage,survived),CorleonRating.Version)).ToArray();
        return new(Guid.NewGuid(),Guid.NewGuid(),"map",0,true,rounds,0,"Succeeded",null,roster,
            Enumerable.Range(1,rounds).Select(i => new AnalysisRound(i,true,"Alpha",i<=rounds/2?"Alpha":"Bravo")).ToArray(),
            new(CorleonRating.Version,true,true,advanced,[],[],[]));
    }

    private sealed class Fixture
    {
        public MatchPlayer[] Players { get; }
        private readonly Dictionary<int,MatchPlayer> _sessions;
        private readonly Dictionary<Guid,TeamSide> _teams;
        public Fixture(int alpha,int bravo)
        {
            var a=Guid.NewGuid();var b=Guid.NewGuid();
            Players=Enumerable.Range(1,alpha+bravo).Select(i=>new MatchPlayer{UserId=i.ToString(),DisplayName=i.ToString(),MapMatchId=Guid.NewGuid(),TournamentId=Guid.NewGuid(),TournamentParticipantId=Guid.NewGuid(),TournamentTeamId=i<=alpha?a:b}).ToArray();
            _sessions=Players.Select((p,i)=>(p,i)).ToDictionary(x=>x.i+1,x=>x.p);
            _teams=Players.Select((p,i)=>(p,i)).ToDictionary(x=>x.p.Id,x=>x.i<alpha?TeamSide.Alpha:TeamSide.Bravo);
        }
        public SourceGameEvent Death(int attacker,int victim,int tick)=>new(tick,0,"player_death",new Dictionary<string,object>{["attacker"]=attacker,["userid"]=victim,["weapon"]=attacker==0?"world":"ak47",["headshot"]=false});
        public SourceRound Round(int seq,int start,int end,SourceGameEvent[] events,bool alphaWins=true)=>new(seq,0,start,end,alphaWins?3:2,7,"Completed",events);
        public ExtractedStatistics Build(SourceRound[] input,string[] ct,string[] winners,bool reverseNative=false,SourceEntityStatisticsCollector? collector=null,SourceGameEvent[]? extra=null,Action<SourceServerCombatDecoder>? configure=null,double? secondsPerTick=null, SourceFirearmEvidence.PlayerActivity? activity=null)
        {
            var official=input.Select((r,i)=>new ExtractedRound(r.Sequence,0,r.StartTick,r.EndTick,true,ct[i],winners[i],null,"{}")).ToArray();
            var combat=new SourceServerCombatDecoder();var evidence=new List<SourceServerEvidenceDecoder.RoundScore>();
            var a=0;var b=0;collector??=new();
            for(var i=0;i<input.Length;i++)
            {
                if(winners[i]=="Alpha")a++;else b++;evidence.Add(new(input[i].Sequence,a,b));
                collector.AliveAtStart[input[i].StartTick]=_sessions.Keys.ToHashSet();
                var deaths=input[i].CombatEvents.Where(e=>e.Name=="player_death").Select(e=>{
                    var attacker=(int)e.Fields["attacker"];var victim=(int)e.Fields["userid"];
                    string Team(int id)=>id==0?"CT":(_teams[_sessions[id].Id].ToString()==ct[i]?"CT":"TERRORIST");
                    return (SourceServerCombatDecoder.CombatLogEvent)new SourceServerCombatDecoder.KillEvent(new(attacker,victim,Team(attacker),Team(victim),(string)e.Fields["weapon"],false));
                }).ToArray();
                combat.Rounds[input[i].Sequence]=new(input[i].Sequence,reverseNative?deaths.Reverse().ToArray():deaths);
            }
            var totals=Players.Select(p=>new ExtractedPlayerResult(p.Id,input.Length,0,0,0,0,0,null,null,"{}")).ToArray();
            configure?.Invoke(combat);
            return SourceAdvancedStatistics.Build(Players,_sessions,_teams,input,official,evidence,combat,totals,true,true,collector,extra??[],secondsPerTick,activity);
        }
    }
}
