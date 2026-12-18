using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceKillReconciliation
{
    public static bool Ordered(IReadOnlyList<SourceRound> rounds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative, SourceServerCombatDecoder combat,
        IReadOnlyDictionary<int, MatchPlayer> sessions, IReadOnlyDictionary<Guid, TeamSide> teams)
    {
        if (!TryReconcile(rounds, authoritative, combat, sessions, teams)) return false;
        static string Key(int a, int v, string w, bool h) => $"{a}:{v}:{SourceCombatBreakdown.NormalizeWeapon(w)}:{h}";
        for (var i = 0; i < rounds.Count; i++)
        {
            var deaths = rounds[i].CombatEvents.Where(e => e.Name == "player_death").ToArray();
            var previous = rounds[i].StartTick;
            foreach (var e in deaths)
            {
                if (e.Tick < previous || e.Tick > rounds[i].EndTick) return false;
                previous = e.Tick;
            }
            if (!deaths.Select(e => Key((int)e.Fields["attacker"], (int)e.Fields["userid"],
                    (string)e.Fields["weapon"], (bool)e.Fields["headshot"]))
                .SequenceEqual(combat.Rounds[authoritative[i].Sequence].Kills.Select(k => Key(k.AttackerUserId, k.VictimUserId, k.Weapon, k.Headshot)))) return false;
            if (combat.Rounds[authoritative[i].Sequence].Events.Any(e => e is SourceServerCombatDecoder.SessionEvent)) return false;
        }
        return true;
    }
    // Compare every death, including friendly and self deaths. Missing world-death
    // evidence fails closed rather than certifying an incomplete death count.
    public static bool TryReconcile(IReadOnlyList<SourceRound> demoRounds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative,
        SourceServerCombatDecoder combat, IReadOnlyDictionary<int, MatchPlayer> sessions,
        IReadOnlyDictionary<Guid, TeamSide> teams)
    {
        if (demoRounds.Count != authoritative.Count) return false;
        bool Known(int id) => sessions.TryGetValue(id, out var player) && teams.ContainsKey(player.Id);
        static string Key(int attacker, int victim, string weapon, bool headshot) =>
            $"{attacker}:{victim}:{SourceCombatBreakdown.NormalizeWeapon(weapon)}:{headshot}";
        for (var i = 0; i < demoRounds.Count; i++)
        {
            if (!combat.Rounds.TryGetValue(authoritative[i].Sequence, out var server)) return false;
            var observed = new List<string>();
            var dead = new HashSet<Guid>();
            foreach (var e in demoRounds[i].CombatEvents.Where(x => x.Name == "player_death"))
            {
                if (!e.Fields.TryGetValue("attacker", out var a) || a is not int attacker ||
                    !e.Fields.TryGetValue("userid", out var v) || v is not int victim || !Known(victim) ||
                    (attacker != 0 && !Known(attacker)) ||
                    !e.Fields.TryGetValue("weapon", out var w) || w is not string weapon ||
                    !dead.Add(sessions[victim].Id)) return false;
                if (!e.Fields.TryGetValue("headshot", out var hs) || hs is not bool headshot) return false;
                observed.Add(Key(attacker, victim, weapon, headshot));
            }
            var trusted = new List<string>();
            foreach (var kill in server.Kills)
            {
                if (!Known(kill.VictimUserId) || (kill.AttackerUserId != 0 && !Known(kill.AttackerUserId))) return false;
                if (kill.AttackerUserId != 0 &&
                    (kill.AttackerTeam is not ("CT" or "TERRORIST") || kill.VictimTeam is not ("CT" or "TERRORIST") ||
                     (teams[sessions[kill.AttackerUserId].Id] == teams[sessions[kill.VictimUserId].Id]) !=
                     (kill.AttackerTeam == kill.VictimTeam))) return false;
                trusted.Add(Key(kill.AttackerUserId, kill.VictimUserId, kill.Weapon, kill.Headshot));
            }
            if (!observed.Order(StringComparer.Ordinal).SequenceEqual(trusted.Order(StringComparer.Ordinal))) return false;
        }
        return true;
    }
}
