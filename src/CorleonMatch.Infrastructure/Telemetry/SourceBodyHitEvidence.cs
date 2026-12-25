using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

/// <summary>Retains native hitgroups only within the existing reconciled official damage scope.</summary>
public static class SourceBodyHitEvidence
{
    /// <summary>Builds revision evidence without changing capture or deriving hits from kills.</summary>
    public static BodyHitCoverage Build(SourceServerCombatDecoder combat,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative,
        IReadOnlyList<ExtractedRound> official, IReadOnlyDictionary<int, MatchPlayer> sessions,
        IReadOnlyDictionary<Guid, TeamSide> teams, bool reconciled)
    {
        if (!reconciled || authoritative.Count == 0 || authoritative.Count != official.Count(r => r.Eligible) ||
            authoritative.Any(r => !combat.Rounds.ContainsKey(r.Sequence)))
            return new("IncompleteEvidence", "IncompleteEvidence", []);
        var hits = new List<BodyHitEvidence>();
        for (var index = 0; index < authoritative.Count; index++)
        {
            // Native score sequences and demo round sequences have different origins.
            var boundary = official.Where(r => r.Eligible).ElementAt(index);
            foreach (var attack in combat.Rounds[authoritative[index].Sequence].Attacks)
            {
                if (!sessions.TryGetValue(attack.AttackerUserId, out var attacker) ||
                    !sessions.TryGetValue(attack.VictimUserId, out var victim) ||
                    !teams.TryGetValue(attacker.Id, out var attackerTeam) || !teams.TryGetValue(victim.Id, out var victimTeam))
                    return new("IncompleteEvidence", "IncompleteEvidence", []);
                if (attacker.Id == victim.Id || attackerTeam == victimTeam) continue;
                var region = BodyRegions.Map(attack.Hitgroup);
                if (region is null || string.IsNullOrWhiteSpace(attack.Weapon))
                    return new("IncompleteEvidence", "IncompleteEvidence", []);
                hits.Add(new(attacker.Id, victim.Id, boundary.Sequence,
                    SourceCombatBreakdown.NormalizeWeapon(attack.Weapon), region, 1, attack.EffectiveDamage));
            }
        }
        var damageKnown = hits.All(h => h.EffectiveEnemyDamage is not null);
        return new("Complete", damageKnown ? "Complete" : "IncompleteEvidence",
            hits.GroupBy(h => (h.AttackerMatchPlayerId, h.VictimMatchPlayerId, h.RoundSequence, h.Weapon, h.Region))
                .Select(g => new BodyHitEvidence(g.Key.AttackerMatchPlayerId, g.Key.VictimMatchPlayerId,
                    g.Key.RoundSequence, g.Key.Weapon, g.Key.Region, g.Sum(h => h.Hits),
                    damageKnown ? g.Sum(h => h.EffectiveEnemyDamage!.Value) : null)).ToArray());
    }
}
