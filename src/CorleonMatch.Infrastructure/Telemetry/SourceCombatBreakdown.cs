using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceCombatBreakdown
{
    // Called only after complete round/death/identity reconciliation. Side means engine
    // side in this round; frozen Alpha/Bravo membership never changes at halftime.
    public static PlayerCombatBreakdown Build(Guid playerId, IReadOnlyList<SourceRound> rounds,
        IReadOnlyList<ExtractedRound> official, IReadOnlyDictionary<int, MatchPlayer> sessions,
        IReadOnlyDictionary<Guid, TeamSide> teams,
        IReadOnlyList<SourceFirearmEvidence.RoundParticipation>? participation = null)
    {
        var sides = new List<PlayerSideResult>();
        foreach (var side in new[] { "ct", "t" })
        {
            var kills = 0;
            var deaths = 0;
            var headshots = 0;
            var played = 0;
            var weapons = new Dictionary<string, (int Kills, int Headshots)>(StringComparer.Ordinal);
            foreach (var (round, index) in rounds.Where(r => r.Status == "Completed").Select((round, index) => (round, index)))
            {
                var evidence = official.Single(r => r.Sequence == round.Sequence && r.Eligible);
                var ct = evidence.CounterTerroristTeam == teams[playerId].ToString();
                if ((side == "ct") != ct || participation is not null && !participation[index].Played.Contains(playerId)) continue;
                played++;
                foreach (var e in round.CombatEvents.Where(e => e.Name == "player_death"))
                {
                    var victim = sessions[(int)e.Fields["userid"]!];
                    if (victim.Id == playerId) deaths++;
                    var attackerId = (int)e.Fields["attacker"]!;
                    if (!sessions.TryGetValue(attackerId, out var attacker) || attacker.Id != playerId ||
                        teams[attacker.Id] == teams[victim.Id]) continue;
                    var weapon = NormalizeWeapon((string)e.Fields["weapon"]!);
                    var hs = e.Fields["headshot"] is true ? 1 : 0;
                    kills++;
                    headshots += hs;
                    var count = weapons.GetValueOrDefault(weapon);
                    weapons[weapon] = (count.Kills + 1, count.Headshots + hs);
                }
            }
            sides.Add(new(side, played, kills, deaths, headshots,
                weapons.OrderBy(w => w.Key).Select(w => new PlayerWeaponResult(w.Key, w.Value.Kills, w.Value.Headshots)).ToArray()));
        }
        var total = sides.SelectMany(s => s.Weapons).GroupBy(w => w.Weapon)
            .OrderBy(g => g.Key).Select(g => new PlayerWeaponResult(g.Key, g.Sum(w => w.Kills), g.Sum(w => w.Headshots))).ToArray();
        return new(total, sides);
    }

    public static string NormalizeWeapon(string weapon)
    {
        var normalized = weapon.Trim().ToLowerInvariant();
        normalized = normalized.StartsWith("weapon_", StringComparison.Ordinal) ? normalized[7..] : normalized;
        return normalized switch { "mp5" => "mp5navy", "galilar" => "galil", "sg553" => "sg552", "hkp2000" => "p2000", _ => normalized };
    }
}
