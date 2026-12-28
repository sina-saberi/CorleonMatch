using System.Text.Json;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Statistics;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceAdvancedStatistics
{
    public static ExtractedStatistics Build(IReadOnlyList<MatchPlayer> players,
        IReadOnlyDictionary<int, MatchPlayer> sessions, IReadOnlyDictionary<Guid, TeamSide> teams,
        IReadOnlyList<SourceRound> rounds, IReadOnlyList<ExtractedRound> official,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative, SourceServerCombatDecoder combat,
        IReadOnlyList<ExtractedPlayerResult> totals, bool combatComplete, bool damageComplete,
        SourceEntityStatisticsCollector entities, IReadOnlyList<SourceGameEvent> events,
        double? demoSecondsPerTick = null, SourceFirearmEvidence.PlayerActivity? activity = null,
        IReadOnlyList<SourceFirearmEvidence.RoundParticipation>? participation = null,
        IReadOnlyList<ClutchEvidence>? reconciledClutches = null)
    {
        var completed = rounds.Where(r => official.Any(o => o.Sequence == r.Sequence && o.Eligible)).ToArray();
        var stable = !completed.Any(r => events.Any(e => e.Tick > r.StartTick && e.Tick < r.EndTick &&
            e.Name is "player_disconnect" or "player_team" or "player_spawn" &&
            e.Fields.TryGetValue("userid", out var user) && user is int uid && sessions.ContainsKey(uid))) && completed.Select((r,index) => (r,index)).All(entry =>
            entities.AliveAtStart.TryGetValue(entry.r.StartTick, out var alive) &&
            (participation?[entry.index].Played ?? players.Select(p => p.Id).ToHashSet()).All(id =>
                sessions.Any(s => s.Value.Id == id && alive.Contains(s.Key))));
        var orderedDeaths = combatComplete && SourceKillReconciliation.Ordered(completed, authoritative, combat, sessions, teams);
        var ordered = orderedDeaths && stable;
        var duelKills = new Dictionary<(Guid Attacker, Guid Victim), int>();
        var duelOpeningKills = new Dictionary<(Guid Attacker, Guid Victim), int>();
        var openingDuels = new List<OpeningDuelEvidence>();
        var survived = players.ToDictionary(p => p.Id, _ => 0);
        var streak = players.ToDictionary(p => p.Id, _ => 0);
        var best = players.ToDictionary(p => p.Id, _ => 0);
        var openingKills = players.ToDictionary(p => p.Id, _ => 0);
        var openingDeaths = players.ToDictionary(p => p.Id, _ => 0);
        var tradeKills = players.ToDictionary(p => p.Id, _ => 0);
        var defuses = players.ToDictionary(p => p.Id, _ => 0);
        var friendlyDamage = players.ToDictionary(p => p.Id, _ => (int?)0);
        var defusesComplete = combatComplete && combat.UnparsedDefuses == 0;
        var tradeWindowTicks = demoSecondsPerTick is >= 0.001 and <= 0.1 ? 5 / demoSecondsPerTick : null;
        var clutches = new List<ClutchEvidence>();
        var plants = new List<PlantEvidence>();
        var plantComplete = combatComplete && combat.UnparsedPlants == 0;
        for (var index = 0; index < completed.Length; index++)
        {
            var round = completed[index];
            var boundary = official.Single(o => o.Sequence == round.Sequence);
            string Side(Guid id) => teams[id].ToString() == boundary.CounterTerroristTeam ? "CT" : "T";
            if (defusesComplete)
            {
                var native = combat.Rounds[authoritative[index].Sequence].Defusers;
                var demo = round.CombatEvents.Where(e => e.Name == "bomb_defused").ToArray();
                if (round.Reason == 6 && native.Count == 1 && demo.Length == 1 &&
                    demo[0].Fields.TryGetValue("userid", out var user) && user is int uid && uid == native[0] &&
                    sessions.TryGetValue(uid, out var defuser) && Side(defuser.Id) == "CT")
                    defuses[defuser.Id]++;
                else if (round.Reason == 6 || native.Count != 0 || demo.Length != 0)
                    defusesComplete = false;
            }
            if (orderedDeaths)
            {
                var openingRecorded = false;
                var latestEnemyKill = new Dictionary<Guid, int>();
                foreach (var e in round.CombatEvents.Where(e => e.Name == "player_death"))
                {
                    var victim = sessions[(int)e.Fields["userid"]];
                    if (sessions.TryGetValue((int)e.Fields["attacker"], out var attacker) && teams[attacker.Id] != teams[victim.Id])
                    {
                        if (tradeWindowTicks is double window && latestEnemyKill.TryGetValue(victim.Id, out var precedingTick) &&
                            e.Tick - precedingTick <= window)
                            tradeKills[attacker.Id]++;
                        var duel = (attacker.Id, victim.Id);
                        duelKills[duel] = duelKills.GetValueOrDefault(duel) + 1;
                        latestEnemyKill[attacker.Id] = e.Tick;
                        best[attacker.Id] = Math.Max(best[attacker.Id], ++streak[attacker.Id]);
                        if (!openingRecorded)
                        {
                            duelOpeningKills[duel] = duelOpeningKills.GetValueOrDefault(duel) + 1;
                            openingKills[attacker.Id]++;
                            openingDeaths[victim.Id]++;
                            // ReadPlayerActivity already reconciles every enemy death in native order.
                            // The first entry belongs to this same existing opening calculation.
                            var captured = activity?.DeathPositions?.FirstOrDefault(p => p.RoundSequence == round.Sequence);
                            var weapon = SourceCombatBreakdown.NormalizeWeapon((string)e.Fields["weapon"]);
                            var paired = captured is not null && captured.AttackerMatchPlayerId == attacker.Id &&
                                captured.VictimMatchPlayerId == victim.Id && captured.Weapon == weapon;
                            openingDuels.Add(new(round.Sequence, e.Tick, attacker.Id, victim.Id, weapon,
                                paired ? captured!.KillerPosition : null, paired ? captured!.VictimPosition : null,
                                paired ? captured!.CaptureSequence : null, paired ? captured!.CaptureTick : null));
                            openingRecorded = true;
                        }
                    }
                    streak[victim.Id] = 0;
                }
            }
            if (ordered)
            {
                var alive = participation?[index].Played.ToHashSet() ?? players.Select(p => p.Id).ToHashSet();
                var candidates = new Dictionary<Guid, (int N, int Tick)>();
                void ObserveClutch(int tick)
                {
                    foreach (var side in new[] { TeamSide.Alpha, TeamSide.Bravo })
                    {
                        var own = alive.Where(id => teams[id] == side).ToArray();
                        var enemies = alive.Count(id => teams[id] != side);
                        if (own.Length == 1 && enemies > 0) candidates.TryAdd(own[0], (enemies, tick));
                    }
                }
                ObserveClutch(round.StartTick);
                foreach (var e in round.CombatEvents.Where(e => e.Name == "player_death"))
                {
                    var victim = sessions[(int)e.Fields["userid"]];
                    alive.Remove(victim.Id);
                    ObserveClutch(e.Tick);
                }
                if (participation is not null && !alive.SetEquals(participation[index].Survived))
                {
                    ordered = false;
                    clutches.Clear();
                    continue;
                }
                foreach (var id in alive) survived[id]++;
                foreach (var (id, candidate) in candidates)
                {
                    var player = players.Single(p => p.Id == id);
                    clutches.Add(new(id, player.TournamentTeamId, teams[id].ToString(), Side(id), round.Sequence,
                        candidate.Tick, candidate.N, boundary.Winner == teams[id].ToString() && alive.Contains(id) ? "Won" : "Lost"));
                }
            }
            var plantEvents = round.CombatEvents.Where(e => e.Name == "bomb_planted").ToArray();
            if (plantEvents.Length > 1) plantComplete = false;
            foreach (var e in plantEvents)
            {
                if (!e.Fields.TryGetValue("userid", out var u) || u is not int uid || !sessions.TryGetValue(uid, out var planter) || Side(planter.Id) != "T")
                { plantComplete = false; continue; }
                plants.Add(new(planter.Id, planter.TournamentTeamId, teams[planter.Id].ToString(), Side(planter.Id), round.Sequence, e.Tick));
            }
        }
        if (orderedDeaths && participation is not null && reconciledClutches is not null)
        {
            clutches = reconciledClutches.ToList();
            ordered = true;
        }
        // Native logs independently cover plant events, unlike the missing blindness stream.
        plantComplete &= combat.Plants.Count == plants.Count && combat.Plants.GroupBy(p => p.Sequence)
            .All(g => g.Count() == 1 && authoritative.Select((a,i) => (a,i)).Any(x => x.a.Sequence == g.Key &&
                plants.Any(p => p.RoundSequence == completed[x.i].Sequence && sessions.TryGetValue(g.Single().UserId, out var owner) && owner.Id == p.MatchPlayerId)));
        var he = players.ToDictionary(p => p.Id, _ => 0);
        var heKnown = damageComplete;
        if (damageComplete)
        {
            foreach (var attack in authoritative.SelectMany(score => combat.Rounds[score.Sequence].Attacks))
            {
                var attacker = sessions[attack.AttackerUserId].Id;
                var victim = sessions[attack.VictimUserId].Id;
                if (attacker != victim && teams[attacker] == teams[victim])
                    friendlyDamage[attacker] += attack.EffectiveDamage;
            }
        }
        foreach (var attack in combat.Rounds.Values.Where(r => authoritative.Any(a => a.Sequence == r.Sequence))
                     .SelectMany(r => r.Attacks).Where(a => damageComplete && SourceCombatBreakdown.NormalizeWeapon(a.Weapon) == "hegrenade"))
        {
            if (!sessions.TryGetValue(attack.AttackerUserId, out var attacker) || !sessions.TryGetValue(attack.VictimUserId, out var victim)) { heKnown = false; continue; }
            if (teams[attacker.Id] == teams[victim.Id]) continue;
            if (attack.EffectiveDamage is not int hp) { heKnown = false; continue; }
            he[attacker.Id] += hp;
        }
        var advanced = players.Select(p =>
        {
            var t = totals.Single(t => t.MatchPlayerId == p.Id);
            // A disconnect does not make everyone else's survival unknowable.
            // Keep clutch reconstruction conservative, and independently count
            // survival from opening life snapshots and reconciled life endings.
            var ownSessions = sessions.Where(s => s.Value.Id == p.Id).Select(s => s.Key).ToHashSet();
            var lifeEvents = events.Where(e => e.Fields.TryGetValue("userid", out var user) &&
                user is int uid && ownSessions.Contains(uid)).ToArray();
            var survivalKnown = orderedDeaths && completed.All(r =>
                entities.AliveAtStart.TryGetValue(r.StartTick, out var alive) && alive.Overlaps(ownSessions) &&
                !lifeEvents.Any(e => e.Tick > r.StartTick && e.Tick < r.EndTick &&
                    e.Name is "player_spawn" or "player_team"));
            int? survival = participation is not null ? participation.Count(round => round.Survived.Contains(p.Id)) :
                ordered ? survived[p.Id] : survivalKnown ? completed.Count(r =>
                    !r.CombatEvents.Any(e => e.Name == "player_death" &&
                        e.Fields.TryGetValue("userid", out var victim) && victim is int uid && ownSessions.Contains(uid)) &&
                    !lifeEvents.Any(e => e.Name == "player_disconnect" && e.Tick >= r.StartTick && e.Tick <= r.EndTick)) : null;
            return new AdvancedPlayerStatistics(p.Id, survival, orderedDeaths ? best[p.Id] : null,
                heKnown ? he[p.Id] : null, CorleonRating.Calculate(t.Kills, t.EligibleRounds, t.Assists, t.EffectiveEnemyDamage, survival), CorleonRating.Version,
                orderedDeaths ? openingKills[p.Id] : null, orderedDeaths ? openingDeaths[p.Id] : null,
                defusesComplete ? defuses[p.Id] : null, damageComplete ? friendlyDamage[p.Id] : null,
                orderedDeaths && tradeWindowTicks.HasValue ? tradeKills[p.Id] : null, activity?.FlashThrows?[p.Id],
                activity?.PurchaseSpending?[p.Id], RoundPurchases: activity?.RoundPurchases?[p.Id], Locations: activity?.Locations?[p.Id]);
        }).ToArray();
        var utility = new List<UtilityEvidence>();
        (ExtractedRound? Round, string? Side) Locate(int tick, Guid? id)
        {
            var r = official.SingleOrDefault(r => tick >= r.StartTick && (r.EndTick is null || tick <= r.EndTick));
            return (r, id is Guid player && teams.TryGetValue(player, out var team) && r?.CounterTerroristTeam != null ?
                r.CounterTerroristTeam == team.ToString() ? "CT" : "T" : null);
        }
        foreach (var f in entities.Flash)
        {
            var victim = f.UserId is int uid && sessions.TryGetValue(uid, out var p) ? p : null;
            var location = Locate(f.Tick, victim?.Id);
            utility.Add(new("FlashParameters", null, null, null, victim?.Id,
                location.Round?.Sequence, location.Round?.Eligible == true, f.Tick, f.Sequence, null, null, null,
                f.Duration, f.Alpha, "Unresolved", victim == null ? "IncompleteEvidence" : "ObservedParameters", f.Raw));
        }
        foreach (var e in events.Where(e => e.Name is "flashbang_detonate" or "smokegrenade_detonate" or "player_blind"))
        {
            var owner = e.Fields.TryGetValue("userid", out var u) && u is int uid && sessions.TryGetValue(uid, out var p) ? p : null;
            var location = Locate(e.Tick, owner?.Id);
            double? Number(string key) => e.Fields.TryGetValue(key, out var v) && v is IConvertible ? Convert.ToDouble(v) : null;
            utility.Add(new(e.Name, e.Name == "player_blind" ? null : owner?.Id, e.Name == "player_blind" ? null : owner?.TournamentTeamId, e.Name == "player_blind" ? null : location.Side,
                e.Name == "player_blind" ? owner?.Id : null, location.Round?.Sequence, location.Round?.Eligible == true,
                e.Tick, e.MessageIndex, Number("x"), Number("y"), Number("z"), null, null,
                e.Name != "player_blind" && owner != null ? "VerifiedEventIdentity" : "Unresolved", "RecordedEvent", JsonSerializer.Serialize(e.Fields)));
        }
        // Raw weapon-fire events alone do not measure eligible shots or matched hits.
        // Only reconciled official enemy deaths contribute to directional duel totals.
        var duels = orderedDeaths ? duelKills.Select(pair =>
            new DuelEvidence(pair.Key.Attacker, pair.Key.Victim, pair.Value, duelOpeningKills.GetValueOrDefault(pair.Key))).ToArray() : null;
        return new(CorleonRating.Version, ordered, plantComplete, advanced, clutches, plants, utility,
            Duels: duels, OpeningDuels: orderedDeaths ? openingDuels : null);
    }
}
