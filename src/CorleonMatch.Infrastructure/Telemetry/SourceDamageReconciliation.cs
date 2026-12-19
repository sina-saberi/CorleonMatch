using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceDamageReconciliation
{
    // Exact agreement is deliberately conservative: absent fields never mean zero damage.
    public static bool TryReconcile(IReadOnlyList<SourceRound> rounds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative,
        SourceServerCombatDecoder combat, IReadOnlyDictionary<int, MatchPlayer> sessions, IReadOnlyDictionary<Guid, TeamSide> teams, bool demoHasDamageEvents)
    {
        if (rounds.Count != authoritative.Count || rounds.Count == 0 || combat.UnparsedAttacks != 0 ||
            combat.UnparsedDeaths != 0 || combat.InvalidRoundMarkers != 0) return false;
        bool Known(int id) => sessions.TryGetValue(id, out var player) && teams.ContainsKey(player.Id);
        static string Key(int attacker, int victim, string weapon, int raw, int health, int armor) =>
            $"{attacker}:{victim}:{weapon.Trim().ToLowerInvariant()}:{raw}:{health}:{armor}";
        for (var i = 0; i < rounds.Count; i++)
        {
            if (!combat.Rounds.TryGetValue(authoritative[i].Sequence, out var server)) return false;
            if (server.Events.OfType<SourceServerCombatDecoder.WorldDamageEvent>().Any(e => !Known(e.VictimUserId))) return false;
            foreach (var attack in server.Attacks)
            {
                if (!Known(attack.AttackerUserId) || !Known(attack.VictimUserId) ||
                    attack.AttackerTeam is not ("CT" or "TERRORIST") || attack.VictimTeam is not ("CT" or "TERRORIST") ||
                    (teams[sessions[attack.AttackerUserId].Id] == teams[sessions[attack.VictimUserId].Id]) !=
                    (attack.AttackerTeam == attack.VictimTeam)) return false;
            }
            if (!demoHasDamageEvents)
            {
                if (rounds[i].CombatEvents.Any(x => x.Name == "player_hurt") || server.Events.Any(x => x is SourceServerCombatDecoder.SessionEvent)) return false;
                // Every enemy death must have a matching lethal attack in the ordered native ledger.
                var lethal = new Dictionary<int, SourceServerCombatDecoder.Attack>();
                foreach (var item in server.Events)
                {
                    if (item is SourceServerCombatDecoder.DamageEvent d && d.Value.HealthAfter == 0)
                        lethal[d.Value.VictimUserId] = d.Value;
                    if (item is SourceServerCombatDecoder.KillEvent k && k.Value.AttackerUserId != k.Value.VictimUserId && k.Value.AttackerUserId != 0)
                    {
                        if (!lethal.Remove(k.Value.VictimUserId, out var hit) || hit.AttackerUserId != k.Value.AttackerUserId ||
                            !string.Equals(hit.Weapon, k.Value.Weapon, StringComparison.OrdinalIgnoreCase) || hit.EffectiveDamage is null) return false;
                    }
                }
                continue;
            }
            var demo = new List<string>();
            foreach (var e in rounds[i].CombatEvents.Where(x => x.Name == "player_hurt"))
            {
                int? Number(string key) => e.Fields.TryGetValue(key, out var value) && value is int n ? n : null;
                var attacker = Number("attacker"); var victim = Number("userid");
                var damage = Number("dmg_health"); var health = Number("health"); var armor = Number("armor");
                if (attacker is null || victim is null || damage is null || health is null || armor is null ||
                    damage < 0 || health < 0 || armor < 0 || !sessions.ContainsKey(victim.Value) ||
                    (attacker != 0 && !sessions.ContainsKey(attacker.Value)) ||
                    !e.Fields.TryGetValue("weapon", out var w) || w is not string weapon) return false;
                demo.Add(Key(attacker.Value, victim.Value, weapon, damage.Value, health.Value, armor.Value));
            }
            var trusted = server.Attacks.Select(x => Key(x.AttackerUserId, x.VictimUserId, x.Weapon,
                x.RawDamage, x.HealthAfter, x.ArmorAfter)).Order(StringComparer.Ordinal);
            if (!demo.Order(StringComparer.Ordinal).SequenceEqual(trusted)) return false;
        }
        return true;
    }
}
