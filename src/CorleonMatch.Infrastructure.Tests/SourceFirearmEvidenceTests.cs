using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class SourceFirearmEvidenceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ParticipationEvidenceRequiresEveryFrozenIdentityForEveryRound(bool missing)
    {
        var players = new[] { "alpha", "bravo", "late" }.Select(id => new MatchPlayer
        {
            UserId = id, DisplayName = id, MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(),
            TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = Guid.NewGuid()
        }).ToArray();
        var run = Guid.NewGuid();
        var evidence = new SourceFirearmEvidence();
        var sequence = 0;
        void Row(string kind, int round, int score, string fields = "", string phase = "Live")
        {
            sequence++;
            evidence.Observe($"CMCAP v=1 run={run} map=0 session=1 seq={sequence} tick={sequence} kind={kind} round={round} phase={phase} alpha={score} bravo=0 {fields}", run, 0);
        }
        Row("begin", 0, 0, "participation=1", "Warmup");
        Row("round_start", 1, 0);
        Row("participation", 1, 0, "player=alpha played=1 survived=1");
        Row("participation", 1, 0, "player=bravo played=1 survived=0");
        if (!missing) Row("participation", 1, 0, "player=late played=0 survived=0");
        Row("round_end", 1, 1);
        Row("round_start", 2, 1);
        Row("participation", 2, 1, "player=alpha played=1 survived=0");
        Row("participation", 2, 1, "player=bravo played=1 survived=0");
        Row("participation", 2, 1, "player=late played=1 survived=1");
        Row("round_end", 2, 2);
        Row("end", 2, 2, $"outcome=complete events={sequence + 1} participation=1", "Finalizing");

        Assert.True(evidence.HasParticipation);
        var rounds = evidence.ReadParticipation(players, [new(1, 1, 0), new(2, 2, 0)], false);
        if (missing) { Assert.Null(rounds); return; }
        Assert.NotNull(rounds);
        Assert.Equal(2, rounds.Count);
        Assert.DoesNotContain(players[2].Id, rounds[0].Played);
        Assert.Contains(players[2].Id, rounds[1].Played);
        Assert.Contains(players[2].Id, rounds[1].Survived);
    }

    [Theory]
    [InlineData("valid", "Complete")]
    [InlineData("noShots", "NoShots")]
    [InlineData("gap", "IncompleteEvidence")]
    [InlineData("ambiguous", "IncompleteEvidence")]
    [InlineData("candidate", "IncompleteEvidence")]
    [InlineData("nativeMismatch", "IncompleteEvidence")]
    [InlineData("unmatchedImpact", "IncompleteEvidence")]
    [InlineData("glockBurst", "Complete")]
    [InlineData("famasBurst", "Complete")]
    [InlineData("unconfirmedBurst", "IncompleteEvidence")]
    [InlineData("overlappingBurst", "IncompleteEvidence")]
    [InlineData("nonBurst", "IncompleteEvidence")]
    [InlineData("sameTickMisses", "Complete")]
    [InlineData("sameTickMissingImpact", "IncompleteEvidence")]
    [InlineData("sameTickDamage", "IncompleteEvidence")]
    [InlineData("flash", "Complete")]
    [InlineData("activity", "NoShots")]
    [InlineData("invalidDebit", "NoShots")]
    [InlineData("noDebits", "NoShots")]
    [InlineData("lostBuyHook", "NoShots")]
    [InlineData("spatial", "NoShots")]
    [InlineData("badSpatial", "NoShots")]
    [InlineData("activity", "NoShots", true)]
    [InlineData("spatial", "NoShots", true)]
    [InlineData("activity", "NoShots", false, "fn57", "secondary")]
    [InlineData("activity", "NoShots", false, "fiveseven", "secondary")]
    [InlineData("activity", "NoShots", false, "weapon_fn57", "secondary")]
    public void ReconcileUniqueOfficialFirearmDischarges(string scenario, string expected, bool endedWarmup = false,
        string purchaseItem = "flashbang", string expectedPurchaseCategory = "grenades")
    {
        var run = Guid.NewGuid();
        var alpha = Guid.NewGuid();
        var bravo = Guid.NewGuid();
        var players = Enumerable.Range(1, 4).Select(i => new MatchPlayer
        {
            MapMatchId = Guid.NewGuid(), TournamentId = Guid.NewGuid(), TournamentParticipantId = Guid.NewGuid(),
            TournamentTeamId = i <= 2 ? alpha : bravo, UserId = $"p{i}", DisplayName = $"Player {i}", IsBot = true
        }).ToArray();
        var sessions = players.Select((p, i) => (p, i)).ToDictionary(x => x.i + 1, x => x.p);
        var teams = players.ToDictionary(p => p.Id, p => p.TournamentTeamId == alpha ? TeamSide.Alpha : TeamSide.Bravo);
        var lines = new List<string>();
        var sequence = 0;
        int Row(string kind, int tick, string fields, int round = 1, string phase = "Live", int points = 0)
        {
            sequence++;
            lines.Add($"CMCAP v=1 run={run} map=0 session=1 seq={sequence} tick={tick} kind={kind} round={round} phase={phase} alpha={points} bravo=0 {fields}");
            return sequence;
        }

        var trackedActivity = scenario is "activity" or "invalidDebit" or "noDebits" or "lostBuyHook";
        var spatial = scenario is "spatial" or "badSpatial";
        var capabilities = trackedActivity ? " flashThrows=1 purchaseDebits=1 purchaseItems=1" : spatial ? " spatial=1" : "";
        Row("begin", 0, "accuracy=Unsupported" + capabilities, 0, "Warmup");
        for (var i = 1; i <= 4; i++)
            Row("identity", 0, $"uid={i} slot={i} serial={100+i} player=p{i} team={(i <= 2 ? 3 : 2)} bot=1", 0, "Warmup");
        if (spatial || endedWarmup) lines.Add("World triggered \"Round_Start\"");
        if (endedWarmup)
        {
            Row("purchase_debit", 1, "uid=1 serial=101 team=3 before=16000 after=14000 debit=2000 result=0 item=ak47", 0, "Warmup");
            Row("position", 2, "uid=1 serial=101 team=3 x=4096 y=4096 z=0", 0, "Warmup");
            lines.Add("World triggered \"Round_End\"");
        }
        lines.Add($"CORLEON run={run} map=0 seq=1 phase=Live");
        Row("round_start", 10, "");
        var freezeActivity = scenario == "activity" || spatial;
        if (!freezeActivity) lines.Add("World triggered \"Round_Start\"");

        var burstScenario = scenario is "glockBurst" or "famasBurst" or "unconfirmedBurst" or "overlappingBurst" or "nonBurst";
        if (scenario is "sameTickMisses" or "sameTickMissingImpact" or "sameTickDamage")
        {
            Row("weapon_fire", 20, "uid=1 serial=101 team=3 weapon=p90");
            Row("bullet_impact", 20, "uid=1 serial=101 team=3");
            Row("bullet_impact", 20, "uid=1 serial=101 team=3");
            var secondShot = Row("weapon_fire", 20, "uid=1 serial=101 team=3 weapon=p90");
            if (scenario != "sameTickMissingImpact") Row("bullet_impact", 20, "uid=1 serial=101 team=3");
            if (scenario == "sameTickDamage")
            {
                lines.Add("\"A<1><BOT><CT>\" attacked \"C<3><BOT><TERRORIST>\" with \"p90\" (damage \"25\") (damage_armor \"0\") (health \"75\") (armor \"0\")");
                Row("player_hurt", 20, $"uid=3 serial=103 team=2 attacker=1 attackerSerial=101 attackerTeam=3 weapon=p90 damage=25 armorDamage=0 health=75 armor=0 hitgroup=2 candidate={secondShot}");
            }
        }
        else if (burstScenario)
        {
            var weapon = scenario switch { "famasBurst" => "famas", "nonBurst" => "usp", _ => "glock" };
            if (scenario == "overlappingBurst")
                Row("weapon_fire", 18, $"uid=1 serial=101 team=3 weapon={weapon}");
            Row("weapon_fire", 20, $"uid=1 serial=101 team=3 weapon={weapon}");
            if (scenario != "unconfirmedBurst") Row("bullet_impact", 20, "uid=1 serial=101 team=3");
            var delayedTick = scenario == "famasBurst" ? 26 : 24;
            Row("bullet_impact", delayedTick, "uid=1 serial=101 team=3");
            lines.Add($"\"A<1><BOT><CT>\" attacked \"C<3><BOT><TERRORIST>\" with \"{weapon}\" (damage \"25\") (damage_armor \"0\") (health \"75\") (armor \"0\")");
            Row("player_hurt", delayedTick, $"uid=3 serial=103 team=2 attacker=1 attackerSerial=101 attackerTeam=3 weapon={weapon} damage=25 armorDamage=0 health=75 armor=0 hitgroup=2 candidate=0");
            if (scenario is "glockBurst" or "famasBurst")
                Row("bullet_impact", 29, "uid=1 serial=101 team=3");
        }
        else if (scenario != "noShots" && !trackedActivity && !spatial)
        {
            var shot = Row("weapon_fire", 20, "uid=1 serial=101 team=3 weapon=m3");
            Row("bullet_impact", 20, "uid=1 serial=101 team=3 x=0 y=0 z=0");
            if (scenario == "gap") lines.RemoveAt(lines.Count - 1);
            if (scenario == "ambiguous") Row("weapon_fire", 20, "uid=1 serial=101 team=3 weapon=m3");
            foreach (var victim in new[] { 3, 4 })
            {
                lines.Add($"\"A<1><BOT><CT>\" attacked \"C<{victim}><BOT><TERRORIST>\" with \"m3\" (damage \"25\") (damage_armor \"0\") (health \"75\") (armor \"0\")");
                Row("player_hurt", 20, $"uid={victim} serial={100+victim} team=2 attacker=1 attackerSerial=101 attackerTeam=3 weapon=m3 damage={(scenario == "nativeMismatch" ? 20 : 25)} armorDamage=0 health=75 armor=0 hitgroup=2 candidate={(scenario == "candidate" ? 0 : shot)}");
            }
            // A second shell hits only a teammate and remains an unsuccessful shot.
            var friendlyShot = Row("weapon_fire", 21, "uid=1 serial=101 team=3 weapon=m3");
            lines.Add("\"A<1><BOT><CT>\" attacked \"B<2><BOT><CT>\" with \"m3\" (damage \"10\") (damage_armor \"0\") (health \"90\") (armor \"0\")");
            Row("player_hurt", 21, $"uid=2 serial=102 team=3 attacker=1 attackerSerial=101 attackerTeam=3 weapon=m3 damage=10 armorDamage=0 health=90 armor=0 hitgroup=2 candidate={friendlyShot}");
            if (scenario == "unmatchedImpact") Row("bullet_impact", 22, "uid=1 serial=101 team=3 x=0 y=0 z=0");
            Row("weapon_fire", 22, "uid=1 serial=101 team=3 weapon=m3", phase: "Paused");
            Row("weapon_fire", 23, "uid=1 serial=101 team=3 weapon=hegrenade");
            if (scenario == "flash")
            {
                Row("weapon_fire", 24, "uid=2 serial=102 team=3 weapon=flashbang");
                Row("flashbang_detonate", 26, "uid=2 serial=102 team=3 x=0 y=0 z=0");
                Row("weapon_fire", 27, "uid=1 serial=101 team=3 weapon=flashbang", phase: "Paused");
            }
        }
        if (scenario is "activity" or "invalidDebit" or "lostBuyHook")
        {
            Row("purchase_debit", 18, $"uid=1 serial=101 team=3 before=800 after=600 debit={(scenario == "invalidDebit" ? 201 : 200)} result=0 item={purchaseItem}");
            Row("purchase_debit", 19, "uid=1 serial=101 team=3 before=600 after=600 debit=0 result=2 item=awp");
            if (freezeActivity) lines.Add("World triggered \"Round_Start\"");
            Row("weapon_fire", 20, "uid=1 serial=101 team=3 weapon=flashbang");
        }
        if (spatial)
        {
            Row("position", 18, "uid=1 serial=101 team=3 x=-129 y=255 z=32");
            Row("position", 19, "uid=1 serial=101 team=3 x=-129 y=255 z=32");
            lines.Add("World triggered \"Round_Start\"");
            lines.Add("\"A<1><BOT><CT>\" killed \"C<3><BOT><TERRORIST>\" with \"knife\"");
            Row("player_death", 20, $"uid=3 serial=103 team=2 attacker=1 attackerSerial=101 attackerTeam=3 weapon=knife dx=0 dy=128 dz=0 kx={(scenario == "badSpatial" ? "NaN" : "-129")} ky=255 kz=32");
        }
        lines.Add("World triggered \"Round_End\"");
        Row("round_end", 30, "", points: 1);
        lines.Add($"CORLEON_ROUND run={run} map=0 seq=2 alpha=1 bravo=0");
        var activityCoverage = trackedActivity ? $" flashThrows=1 purchaseDebits={(scenario == "lostBuyHook" ? 0 : 1)} purchaseItems=1" : spatial ? " spatial=1" : "";
        Row("end", 31, $"outcome=complete events={sequence + 1}{activityCoverage}", phase: "Finalizing", points: 1);

        var combat = new SourceServerCombatDecoder();
        combat.Read(string.Join('\n', lines), run, 0);
        var accuracy = combat.FirearmEvidence.Calculate(players, sessions, teams, [new(2, 1, 0)],
            [new ExtractedRound(1, 0, 10, 30, true, "Alpha", "Alpha", null, "{}")], combat.Rounds, true, false, 0.015);

        Assert.Equal(expected, accuracy.Status);
        if (scenario is "valid" or "flash")
        {
            Assert.Equal(((int?)2, (int?)1), accuracy.Players[players[0].Id]);
            Assert.Equal(new WeaponAccuracyEvidence("m3", "ct", 2, 1), Assert.Single(accuracy.Weapons![players[0].Id]));
            Assert.All(players.Skip(1), p => Assert.Equal(((int?)0, (int?)0), accuracy.Players[p.Id]));
        }
        else if (scenario is "glockBurst" or "famasBurst")
            Assert.Equal(((int?)1, (int?)1), accuracy.Players[players[0].Id]);
        else if (scenario == "sameTickMisses")
        {
            Assert.Equal(((int?)2, (int?)0), accuracy.Players[players[0].Id]);
            Assert.Equal(new WeaponAccuracyEvidence("p90", "ct", 2, 0), Assert.Single(accuracy.Weapons![players[0].Id]));
        }
        else if (scenario == "noShots" || trackedActivity || spatial) Assert.All(players, p => Assert.Equal(((int?)0, (int?)0), accuracy.Players[p.Id]));
        else Assert.Empty(accuracy.Players);

        var activity = combat.FirearmEvidence.ReadPlayerActivity(players, sessions, teams, [new(2, 1, 0)],
            [new ExtractedRound(1, 0, 10, 30, true, "Alpha", "Alpha", null, "{}")], combat.Rounds, true, false);
        if (scenario == "flash")
            Assert.Equal(new[] { 0, 1, 0, 0 }, players.Select(p => activity.FlashThrows![p.Id]));
        else if (trackedActivity)
            Assert.Equal(new[] { scenario == "noDebits" ? 0 : 1, 0, 0, 0 }, players.Select(p => activity.FlashThrows![p.Id]));
        else
            Assert.Null(activity.FlashThrows);
        if (scenario is "activity" or "noDebits")
        {
            Assert.Equal(new[] { scenario == "activity" ? 200 : 0, 0, 0, 0 }, players.Select(p => activity.PurchaseSpending![p.Id]));
            var purchase = Assert.Single(activity.RoundPurchases![players[0].Id]);
            Assert.True(purchase.Won);
            if (scenario == "activity") Assert.Equal(new PurchaseCategoryEvidence(expectedPurchaseCategory, 200), Assert.Single(purchase.Categories!));
            else Assert.Empty(purchase.Categories!);
            Assert.False(Assert.Single(activity.RoundPurchases[players[2].Id]).Won);
        }
        else
            Assert.Null(activity.PurchaseSpending);
        if (scenario == "spatial")
        {
            var death = Assert.Single(activity.DeathPositions!);
            Assert.Equal(players[0].Id, death.AttackerMatchPlayerId);
            Assert.Equal(players[2].Id, death.VictimMatchPlayerId);
            Assert.Equal(new WorldPosition(-129, 255, 32), death.KillerPosition);
            Assert.Equal(new WorldPosition(0, 128, 0), death.VictimPosition);
            Assert.Equal(20, death.CaptureTick);
            Assert.Contains(new SpatialEvidence("movement", 1, "ct", -2, 1, 0, 2), activity.Locations![players[0].Id]);
            Assert.Contains(new SpatialEvidence("killLocations", 1, "ct", -2, 1, 0, 1), activity.Locations[players[0].Id]);
            Assert.Contains(new SpatialEvidence("deathLocations", 1, "t", 0, 1, 0, 1), activity.Locations[players[2].Id]);
        }
        else { Assert.Null(activity.Locations); Assert.Null(activity.DeathPositions); }
    }
}
