using CorleonMatch.Domain.Matches.Entities;

namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceDamageReconciliation
{
    // Exact agreement is deliberately conservative: absent fields never mean zero damage.
    public static bool TryReconcile(IReadOnlyList<SourceRound> rounds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative,
        SourceServerCombatDecoder combat, IReadOnlyDictionary<int, MatchPlayer> sessions)
    {
        if (rounds.Count != authoritative.Count) return false;
        static string Key(int attacker, int victim, string weapon, int raw, int health, int armor) =>
            $"{attacker}:{victim}:{weapon.Trim().ToLowerInvariant()}:{raw}:{health}:{armor}";
        for (var i = 0; i < rounds.Count; i++)
        {
            if (!combat.Rounds.TryGetValue(authoritative[i].Sequence, out var server)) return false;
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
