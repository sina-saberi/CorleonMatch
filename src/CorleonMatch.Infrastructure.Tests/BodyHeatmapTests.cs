using System.Text.Json;
using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

/// <summary>Body evidence checks independent of infrastructure, capture and live gameplay.</summary>
public sealed class BodyHeatmapTests
{
    [Theory]
    [InlineData("head", "Head")]
    [InlineData("1", "Head")]
    [InlineData("2", "Chest")]
    [InlineData("3", "Stomach")]
    [InlineData("4", "LeftArm")]
    [InlineData("5", "RightArm")]
    [InlineData("6", "LeftLeg")]
    [InlineData("7", "RightLeg")]
    [InlineData("0", "Generic")]
    [InlineData("-1", "Unknown")]
    [InlineData("stomach", "Stomach")]
    [InlineData("left arm", "LeftArm")]
    [InlineData("right arm", "RightArm")]
    [InlineData("left leg", "LeftLeg")]
    [InlineData("right leg", "RightLeg")]
    [InlineData("generic", "Generic")]
    [InlineData("unknown", "Unknown")]
    [InlineData("8", "Unsupported")]
    [InlineData(null, null)]
    public void MapsHitgroupsWithoutInventingMissingRegions(string? value, string? expected) =>
        Assert.Equal(expected, BodyRegions.Map(value));

    [Fact]
    public void NativeEvidenceIncludesNonfatalHitsCapsDamageAndExcludesFriendlySelfAndUnofficialRounds()
    {
        var fixture = new Fixture();
        var body = fixture.Extract();
        Assert.Equal("Complete", body.HitStatus);
        Assert.Equal("Complete", body.DamageStatus);
        Assert.Equal(3, body.Hits.Sum(h => h.Hits));
        Assert.Equal(100, body.Hits.Sum(h => h.EffectiveEnemyDamage));
        Assert.Equal(70, body.Hits.Single(h => h.Region == "Head").EffectiveEnemyDamage);
        Assert.All(body.Hits, h => Assert.Equal(7, h.RoundSequence));
        Assert.Equal(10, body.Hits.Single(h => h.Region == "Generic").EffectiveEnemyDamage);
        Assert.Equal("ak47", body.Hits[0].Weapon);
    }

    [Fact]
    public void PercentagesIncludeGenericAndVerifiedZeroHasNoZeroDenominatorPercentage()
    {
        var fixture = new Fixture();
        var report = BodyHeatmapCalculator.Build([fixture.Map()]);
        Assert.Equal(3, report.TotalHits);
        Assert.Equal(100, report.TotalDamage);
        Assert.Equal(1m / 3, report.Regions.Single(r => r.Region == "Head").HitPercentage);
        Assert.Equal(.7m, report.Regions.Single(r => r.Region == "Head").DamagePercentage);
        Assert.Equal(0, report.Regions.Single(r => r.Region == "LeftArm").Hits);
        var zero = BodyHeatmapCalculator.Build([fixture.Map()], weapon: "usp");
        Assert.Equal("Complete", zero.HitStatus);
        Assert.Equal(0, zero.TotalHits);
        Assert.All(zero.Regions, r => { Assert.Equal(0, r.Hits); Assert.Null(r.HitPercentage); Assert.Null(r.DamagePercentage); });
    }

    [Fact]
    public void FiltersApplyBeforeDenominatorsAndDoNotMixMapTeamPlayerOrWeapon()
    {
        var fixture = new Fixture();
        var first = fixture.Map();
        var second = first with { TournamentMapId = Guid.NewGuid() };
        Assert.Equal(6, BodyHeatmapCalculator.Build([first, second]).TotalHits);
        Assert.Equal(3, BodyHeatmapCalculator.Build([first, second], first.TournamentMapId, "Alpha", "a", "ak47").TotalHits);
        Assert.Equal(0, BodyHeatmapCalculator.Build([first], team: "Bravo").TotalHits);
        Assert.Equal(0, BodyHeatmapCalculator.Build([first], player: "b").TotalHits);
        Assert.Equal("NotRecorded", BodyHeatmapCalculator.Build([first], Guid.NewGuid()).HitStatus);
    }

    [Fact]
    public void MissingHitgroupOrFailedReconciliationCannotBecomeVerifiedZero()
    {
        var fixture = new Fixture();
        Assert.Equal("IncompleteEvidence", fixture.Extract(reconciled: false).HitStatus);
        var round = fixture.Combat.Rounds[4];
        fixture.Combat.Rounds[4] = round with { Events = round.Events.Select(e => e is SourceServerCombatDecoder.DamageEvent d
            ? new SourceServerCombatDecoder.DamageEvent(d.Value with { Hitgroup = null }) : e).ToArray() };
        var body = fixture.Extract();
        Assert.Equal("IncompleteEvidence", body.HitStatus);
        Assert.Empty(body.Hits);
    }

    [Fact]
    public void MissingHpLedgerKeepsHitsAvailableButDamageUnavailable()
    {
        var fixture = new Fixture();
        var round = fixture.Combat.Rounds[4];
        fixture.Combat.Rounds[4] = round with { Events = round.Events.Select(e => e is SourceServerCombatDecoder.DamageEvent d
            ? new SourceServerCombatDecoder.DamageEvent(d.Value with { EffectiveDamage = null }) : e).ToArray() };
        var report = BodyHeatmapCalculator.Build([fixture.Map()]);
        Assert.Equal("Complete", report.HitStatus);
        Assert.Equal(3, report.TotalHits);
        Assert.Equal("IncompleteEvidence", report.DamageStatus);
        Assert.Null(report.TotalDamage);
        Assert.All(report.Regions, r => Assert.Null(r.EffectiveEnemyDamage));
    }

    [Fact]
    public void HistoricalJsonRemainsReadableAndNewRevisionDoesNotAlterOldEvidence()
    {
        var fixture = new Fixture();
        var original = fixture.Map();
        var json = JsonSerializer.Serialize(original.Statistics! with { BodyHits = null });
        // Model the absent property in saved revisions, rather than a synthetic zero list.
        var old = JsonSerializer.Deserialize<ExtractedStatistics>(json.Replace(",\"BodyHits\":null", ""))!;
        Assert.Null(old.BodyHits);
        var historical = original with { Statistics = old };
        Assert.Equal("NotRecorded", BodyHeatmapCalculator.Build([historical]).HitStatus);
        Assert.Null(BodyHeatmapCalculator.Build([historical]).TotalHits);
        Assert.Equal(3, BodyHeatmapCalculator.Build([original]).TotalHits);
        Assert.Null(historical.Statistics!.BodyHits);
        Assert.Equal("PendingAnalysis", BodyHeatmapCalculator.Build([original with { Completed = false }]).HitStatus);
        Assert.Equal("NotRecorded", BodyHeatmapCalculator.Build([original, historical]).HitStatus);
        Assert.Equal(3, BodyHeatmapCalculator.Build([original, historical with { TournamentMapId = Guid.NewGuid() }], original.TournamentMapId).TotalHits);
    }

    [Theory]
    [InlineData("region")]
    [InlineData("duplicate")]
    [InlineData("unofficial")]
    [InlineData("self")]
    [InlineData("friendly")]
    [InlineData("unknownPlayer")]
    [InlineData("damage")]
    [InlineData("coverage")]
    public void PublicationValidationRejectsInvalidOrUnreconciledBodyEvidence(string defect)
    {
        var fixture = new Fixture();
        var map = fixture.Map();
        var teams = new Dictionary<string, Guid> { ["Alpha"] = Guid.NewGuid(), ["Bravo"] = Guid.NewGuid() };
        var roster = map.Players.Select(p => new MatchPlayer { Id = p.MatchPlayerId, UserId = p.UserId, DisplayName = p.Name,
            MapMatchId = map.MapMatchId!.Value, TournamentId = Guid.NewGuid(), TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = teams[p.Team] }).ToArray();
        var totals = roster.Select(p => new ExtractedPlayerResult(p.Id, 1, 0, 0, 0, 0, p.UserId == "a" ? 100 : 0, null, null, "{}")).ToArray();
        var advanced = map.Statistics! with { Players = roster.Select(p =>
            new AdvancedPlayerStatistics(p.Id, null, null, 0, null, "corleon-rating-v1")).ToArray() };
        var result = new ExtractionResult("result.json", "{}", [new(7, 0, 0, 100, true, "Alpha", "Alpha", null, "{}")], totals, advanced);
        ExtractedAnalysisPolicy.Validate(result, roster);
        var original = advanced.BodyHits!;
        var hit = original.Hits[0];
        var broken = defect switch
        {
            "region" => hit with { Region = "Neck" },
            "unofficial" => hit with { RoundSequence = 8 },
            "self" => hit with { VictimMatchPlayerId = hit.AttackerMatchPlayerId },
            "friendly" => hit with { VictimMatchPlayerId = roster.Single(p => p.UserId == "friend").Id },
            "unknownPlayer" => hit with { AttackerMatchPlayerId = Guid.NewGuid() },
            "damage" => hit with { EffectiveEnemyDamage = 200 },
            _ => hit
        };
        var coverage = original with { Hits = defect == "duplicate" ? [..original.Hits, hit] : [broken, ..original.Hits.Skip(1)],
            HitStatus = defect == "coverage" ? "IncompleteEvidence" : "Complete" };
        Assert.Throws<InvalidDataException>(() => ExtractedAnalysisPolicy.Validate(result with { Statistics = advanced with { BodyHits = coverage } }, roster));
    }

    [Theory]
    [InlineData("CT", null)]
    [InlineData(null, "weapon with spaces")]
    [InlineData(null, "")]
    public async Task ApiRejectsInvalidFiltersBeforeLoadingData(string? team, string? weapon)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => GetTournamentBodyHeatmapHandler.Handle(
            new(Guid.NewGuid(), Team: team, Weapon: weapon), null!, CancellationToken.None));
    }

    /// <summary>A native log with lethal/nonlethal enemy hits and deliberately excluded observations.</summary>
    private sealed class Fixture
    {
        public SourceServerCombatDecoder Combat { get; } = new();
        private readonly MatchPlayer _a = Player("a");
        private readonly MatchPlayer _b = Player("b");
        private readonly MatchPlayer _friend = Player("friend");
        private readonly ExtractedRound[] _rounds = [new(7, 0, 0, 100, true, "Alpha", "Alpha", "", "{}")];
        public Fixture()
        {
            var run = Guid.NewGuid();
            Combat.Read($"""
                CORLEON run={run} map=0 seq=1 phase=Warmup
                World triggered "Round_Start"
                "A<1><BOT><CT>" attacked "B<2><BOT><TERRORIST>" with "usp" (damage "50") (damage_armor "0") (health "50") (armor "0") (hitgroup "head")
                World triggered "Round_End"
                CORLEON run={run} map=0 seq=2 phase=Live
                World triggered "Round_Start"
                "A<1><BOT><CT>" attacked "F<3><BOT><CT>" with "ak47" (damage "5") (damage_armor "0") (health "95") (armor "0") (hitgroup "head")
                "A<1><BOT><CT>" attacked "A<1><BOT><CT>" with "ak47" (damage "5") (damage_armor "0") (health "95") (armor "0") (hitgroup "chest")
                "A<1><BOT><CT>" attacked "B<2><BOT><TERRORIST>" with "weapon_ak47" (damage "20") (damage_armor "0") (health "80") (armor "0") (hitgroup "chest")
                "A<1><BOT><CT>" attacked "B<2><BOT><TERRORIST>" with "ak47" (damage "10") (damage_armor "0") (health "70") (armor "0") (hitgroup "generic")
                "A<1><BOT><CT>" attacked "B<2><BOT><TERRORIST>" with "ak47" (damage "200") (damage_armor "0") (health "0") (armor "0") (hitgroup "head")
                World triggered "Round_End"
                CORLEON_ROUND run={run} map=0 seq=4 alpha=1 bravo=0
                World triggered "Round_Start"
                "A<1><BOT><CT>" attacked "B<2><BOT><TERRORIST>" with "usp" (damage "50") (damage_armor "0") (health "50") (armor "0") (hitgroup "head")
                """, run, 0);
        }

        public BodyHitCoverage Extract(bool reconciled = true) => SourceBodyHitEvidence.Build(Combat, [new(4, 1, 0)], _rounds,
            new Dictionary<int, MatchPlayer> { [1] = _a, [2] = _b, [3] = _friend },
            new Dictionary<Guid, TeamSide> { [_a.Id] = TeamSide.Alpha, [_b.Id] = TeamSide.Bravo, [_friend.Id] = TeamSide.Alpha }, reconciled);

        public TournamentMapResult Map() => new(Guid.NewGuid(), Guid.NewGuid(), "de_dust2", 0, true, 1, 0, "Succeeded", null,
            [Row(_a, "Alpha"), Row(_b, "Bravo"), Row(_friend, "Alpha")], [new AnalysisRound(7, true, "Alpha", "Alpha")],
            new("corleon-rating-v1", true, true, [], [], [], [], BodyHits: Extract()));

        private static MatchPlayer Player(string id) => new() { UserId = id, DisplayName = id,
            MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(), TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid() };
        private static TournamentPlayerResult Row(MatchPlayer p, string team) => new(p.UserId, p.DisplayName, true, team,
            1, 0, 0, 0, 0, 0, null, null, "{}", null, p.Id);
    }
}
