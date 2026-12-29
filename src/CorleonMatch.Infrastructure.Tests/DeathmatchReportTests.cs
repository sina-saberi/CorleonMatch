using System.Text;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class DeathmatchReportTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void SameTeamKillsDependOnFreeForAllAndAllDeathsStillCount(bool freeForAll, int expected)
    {
        var fixture = new Fixture();
        var result = fixture.Build(freeForAll);
        DeathmatchAnalysisPolicy.Validate(result, fixture.Players);
        Assert.Empty(result.Rounds);
        Assert.Equal(expected, result.PlayerResults[0].Kills);
        Assert.Equal(1, result.PlayerResults[1].Deaths);
        Assert.Null(result.PlayerResults[0].EligibleRounds);
        Assert.Null(result.Statistics!.Players[0].Rating);
        Assert.Equal(expected, result.Statistics.BodyHits!.Hits.Count);
        Assert.Equal(expected, result.Statistics.Duels!.Count);
        Assert.Equal(1, result.PlayerResults[0].EligibleShots);
        Assert.Equal(expected, result.PlayerResults[0].EnemyHitShots);
    }

    [Fact]
    public void IndividualReportsKeepSameTeamDuelsAndHeatmapsButExcludeRoundAndTeamMetrics()
    {
        var fixture = new Fixture();
        var extracted = fixture.Build(true);
        var map = fixture.Map(extracted);
        var report = TournamentStatisticsCalculator.Build([map], deathmatch: true);
        Assert.Empty(report.Teams);
        Assert.Empty(report.Maps);
        Assert.DoesNotContain(report.Awards, a => a.Key is "mvp" or "clutch" or "utility");
        Assert.DoesNotContain("adr", report.Players[0].Metrics.Keys);
        Assert.DoesNotContain("rating", report.Players[0].Metrics.Keys);
        Assert.Equal("", report.Players[0].Team);
        Assert.Equal("Complete", report.Duels!.Status);
        Assert.Equal(1, Assert.Single(report.Duels.Pairs).Kills);
        Assert.Equal(1, BodyHeatmapCalculator.Build([map]).TotalHits);
        Assert.Equal(100, BodyHeatmapCalculator.Build([map]).TotalDamage);
        Assert.Equal(1, MapHeatmapCalculator.Build([map], new(map.TournamentMapId, Mode: "Kills")).MatchingEvents);
        Assert.Equal(1, MapHeatmapCalculator.Build([map], new(map.TournamentMapId, Mode: "Deaths")).MatchingEvents);
    }

    [Fact]
    public void AmbiguousSameTickShotsDoNotPublishInventedAccuracy()
    {
        var fixture = new Fixture(ambiguous: true);
        var result = fixture.Build(true);
        DeathmatchAnalysisPolicy.Validate(result, fixture.Players);
        Assert.Equal(1, result.PlayerResults[0].Kills);
        Assert.Null(result.PlayerResults[0].EligibleShots);
        Assert.Null(result.PlayerResults[0].EnemyHitShots);
        Assert.Equal("IncompleteEvidence", result.Statistics!.AccuracyStatus);
    }

    [Fact]
    public void MissingCaptureRowsOrDisagreementWithDemoFailInsteadOfPublishingPartialCounts()
    {
        var fixture = new Fixture();
        fixture.Demo.Clear();
        Assert.Throws<InvalidDataException>(() => fixture.Build(true));
        fixture = new Fixture();
        fixture.Log.Replace("seq=3 ", "seq=30 ");
        Assert.Throws<InvalidDataException>(() => fixture.Build(true));
        fixture = new Fixture();
        Assert.Throws<InvalidDataException>(() => SourceDeathmatchAnalysis.Build(fixture.Run, 0, fixture.Players,
            fixture.Log.ToString(), fixture.Demo, true, false));
    }

    [Fact]
    public void NewDeathmatchesDefaultToRandomFreeForAllAndSettingsCanBeEditedBeforeStart()
    {
        var match = Tournament.CreateCasual("host", "DM", "de_mirage", SessionKind.Deathmatch, "", new(), 10, []);
        Assert.True(match.RandomSpawns);
        Assert.True(match.FreeForAll);
        match.EditCasual("host", false, "DM", "", "de_mirage", new(), 10, [], 10, false, false);
        Assert.False(match.RandomSpawns);
        Assert.False(match.FreeForAll);
        Assert.Equal(10, match.DeathmatchMinutes);
    }

    private sealed class Fixture
    {
        public Guid Run { get; } = Guid.NewGuid();
        public MatchPlayer[] Players { get; }
        public StringBuilder Log { get; } = new();
        public List<SourceGameEvent> Demo { get; } = [];

        public Fixture(bool ambiguous = false)
        {
            var team = Guid.NewGuid();
            Players = new[] { "one", "two" }.Select(id => new MatchPlayer
            {
                UserId = id, DisplayName = id, MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(),
                TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = team
            }).ToArray();
            var sequence = 0;
            void Row(string kind, string details = "", string phase = "Live")
            {
                sequence++;
                Log.AppendLine($"CMCAP v=1 run={Run} map=0 session=1 seq={sequence} tick=10 kind={kind} round=1 phase={phase} alpha=0 bravo=0 {details}");
            }
            void Fire()
            {
                Row("weapon_fire", "uid=1 serial=11 team=2 weapon=ak47");
                Demo.Add(new(10, sequence, "weapon_fire", new Dictionary<string, object> { ["userid"] = 1, ["weapon"] = "ak47" }));
            }
            Row("begin", "", "Prepared");
            Row("identity", "uid=1 serial=11 player=one", "Prepared");
            Row("identity", "uid=2 serial=12 player=two", "Prepared");
            Log.AppendLine($"CORLEON run={Run} map=0 seq=1 phase=Live");
            Log.AppendLine("World triggered \"Round_Start\"");
            Row("round_start");
            Fire();
            if (ambiguous) Fire();
            var candidate = sequence;
            Log.AppendLine("\"One<1><BOT><TERRORIST>\" attacked \"Two<2><BOT><TERRORIST>\" with \"ak47\" (damage \"140\") (damage_armor \"0\") (health \"0\") (armor \"0\")");
            Row("player_hurt", $"uid=2 serial=12 team=2 attacker=1 attackerSerial=11 attackerTeam=2 weapon=ak47 damage=140 health=0 armorDamage=0 hitgroup=1 candidate={candidate}");
            Demo.Add(new(10, sequence, "player_hurt", new Dictionary<string, object>
                { ["userid"] = 2, ["attacker"] = 1, ["weapon"] = "ak47", ["dmg_health"] = 140, ["health"] = 0, ["hitgroup"] = 1 }));
            Row("player_death", "uid=2 serial=12 team=2 attacker=1 attackerSerial=11 attackerTeam=2 weapon=ak47 headshot=1 kx=256 ky=256 kz=0 dx=512 dy=512 dz=0");
            Demo.Add(new(10, sequence, "player_death", new Dictionary<string, object>
                { ["userid"] = 2, ["attacker"] = 1, ["weapon"] = "ak47", ["headshot"] = true }));
            Row("session_end", "", "Paused");
            Row("end", $"events={sequence + 1} outcome=complete", "Finalizing");
        }

        public ExtractionResult Build(bool freeForAll) => SourceDeathmatchAnalysis.Build(Run, 0, Players, Log.ToString(), Demo, freeForAll, true);
        public TournamentMapResult Map(ExtractionResult result) => new(Guid.NewGuid(), Guid.NewGuid(), "de_mirage", 0,
            true, 0, 0, "Succeeded", null, result.PlayerResults.Select((p, i) => new TournamentPlayerResult(Players[i].UserId,
                Players[i].DisplayName, true, "Alpha", p.EligibleRounds, p.Kills, p.Deaths, p.Assists, p.Headshots,
                p.EffectiveEnemyDamage, p.EligibleShots, p.EnemyHitShots, p.CoverageJson, p.CombatBreakdown, p.MatchPlayerId)).ToArray(), [], result.Statistics);
    }
}
