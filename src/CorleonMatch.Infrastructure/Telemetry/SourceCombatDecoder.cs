namespace CorleonMatch.Infrastructure.Telemetry;

public sealed record SourcePlayerCombat(int UserId, int Kills, int Deaths, int Assists, int Headshots,
    int Damage, int Shots, int Hits);

public sealed class SourceCombatDecoder
{
    private sealed class Totals
    {
        public int Kills, Deaths, Assists, Headshots, Damage, Shots, Hits;
    }
    private readonly Dictionary<int, Totals> _players = [];
    private Totals For(int id)
    {
        if (id <= 0) throw new InvalidDataException("Invalid Source user id.");
        if (!_players.TryGetValue(id, out var value)) _players[id] = value = new();
        return value;
    }
    private static int Int(SourceGameEvent e, string key) =>
        e.Fields.TryGetValue(key, out var value) && value is int n ? n : 0;
    private static bool Bool(SourceGameEvent e, string key) =>
        e.Fields.TryGetValue(key, out var value) && value is bool b && b;

    public void Observe(SourceGameEvent e)
    {
        switch (e.Name)
        {
            case "player_death":
            {
                var victim = Int(e, "userid");
                var attacker = Int(e, "attacker");
                var assister = Int(e, "assister");
                For(victim).Deaths++;
                if (attacker > 0 && attacker != victim)
                {
                    For(attacker).Kills++;
                    if (Bool(e, "headshot")) For(attacker).Headshots++;
                }
                if (assister > 0 && assister != victim && assister != attacker) For(assister).Assists++;
                break;
            }
            case "player_hurt":
            {
                var attacker = Int(e, "attacker");
                var victim = Int(e, "userid");
                var damage = Math.Max(0, Int(e, "dmg_health"));
                if (attacker > 0 && victim > 0 && attacker != victim)
                {
                    For(attacker).Damage = checked(For(attacker).Damage + damage);
                    For(attacker).Hits++;
                }
                break;
            }
            case "weapon_fire":
            {
                var user = Int(e, "userid");
                if (user > 0) For(user).Shots++;
                break;
            }
        }
    }

    public IReadOnlyList<SourcePlayerCombat> Snapshot() => _players.OrderBy(x => x.Key)
        .Select(x => new SourcePlayerCombat(x.Key, x.Value.Kills, x.Value.Deaths, x.Value.Assists,
            x.Value.Headshots, x.Value.Damage, x.Value.Shots, x.Value.Hits)).ToArray();
}
