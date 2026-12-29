using System.Globalization;
using System.Text.Json;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;

namespace CorleonMatch.Infrastructure.Telemetry;

/// <summary>Reconciles a continuous respawn session without inventing rounds or team ratings.</summary>
public static class SourceDeathmatchAnalysis
{
    private sealed record Row(Dictionary<string, string> Fields)
    {
        public string Text(string name) => Fields.GetValueOrDefault(name, "");
        public int N(string name) => int.TryParse(Text(name), CultureInfo.InvariantCulture, out var n) ? n : -1;
        public int Sequence => N("seq");
        public string Kind => Text("kind");
        public string Weapon => SourceCombatBreakdown.NormalizeWeapon(Text("weapon"));
    }

    private static readonly HashSet<string> Firearms = new(StringComparer.Ordinal)
    {
        "glock", "usp", "p228", "deagle", "elite", "fiveseven", "ak47", "m4a1", "galil", "famas",
        "aug", "sg552", "awp", "scout", "g3sg1", "sg550", "mac10", "tmp", "mp5navy", "ump45", "p90",
        "m3", "xm1014", "m249"
    };

    public static ExtractionResult Build(Guid run, int mapIndex, IReadOnlyList<MatchPlayer> players,
        string logText, IReadOnlyList<SourceGameEvent> demo, bool freeForAll, bool demoComplete)
    {
        if (!demoComplete || players.Count == 0) throw new InvalidDataException("Deathmatch requires complete demo evidence.");
        var rows = new SortedDictionary<int, Row>();
        foreach (var line in logText.Split('\n'))
        {
            var offset = line.IndexOf("CMCAP ", StringComparison.Ordinal);
            if (offset < 0) continue;
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var token in line[(offset + 6)..].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var pair = token.Split('=', 2);
                if (pair.Length != 2 || !fields.TryAdd(pair[0], pair[1]))
                    throw new InvalidDataException("Malformed Deathmatch capture row.");
            }
            var row = new Row(fields);
            if (!Guid.TryParse(row.Text("run"), out var id) || id != run || row.N("map") != mapIndex) continue;
            if (row.Text("v") != "1" || row.Sequence < 1 || row.N("tick") < 0 ||
                rows.TryGetValue(row.Sequence, out var prior) && !prior.Fields.OrderBy(p => p.Key).SequenceEqual(fields.OrderBy(p => p.Key)))
                throw new InvalidDataException("Conflicting Deathmatch capture rows.");
            rows[row.Sequence] = row;
        }
        var all = rows.Values.ToArray();
        if (all.Length < 3 || all[0].Kind != "begin" || all[^1].Kind != "end" ||
            all[^1].Text("outcome") != "complete" || all[^1].N("events") != all.Length ||
            all.Select((r, i) => r.Sequence != i + 1 || r.Text("session") != all[0].Text("session") ||
                i > 0 && r.N("tick") < all[i - 1].N("tick")).Any(b => b) ||
            all.Count(r => r.Kind == "begin") != 1 || all.Count(r => r.Kind == "end") != 1 ||
            all.Count(r => r.Kind == "session_end" && r.Text("phase") is "Live" or "Paused") != 1)
            throw new InvalidDataException("Incomplete Deathmatch capture.");

        var live = all.Where(r => r.Text("phase") == "Live").ToArray();
        // Compare ordered payloads with independently decoded SourceTV events.
        // A mismatch fails the revision rather than publishing plausible partial totals.
        var capturedCombat = live.Where(r => r.Kind is "weapon_fire" or "player_hurt" or "player_death").ToArray();
        var firearmGroups = capturedCombat.Where(r => r.Kind == "weapon_fire" && Firearms.Contains(r.Weapon))
            .ToLookup(r => (r.N("uid"), r.N("serial"), r.N("tick")));
        var demoCombat = demo.Where(e => e.Name is "weapon_fire" or "player_hurt" or "player_death").ToArray();
        static int Number(SourceGameEvent e, string key) => e.Fields.TryGetValue(key, out var value)
            ? Convert.ToInt32(value, CultureInfo.InvariantCulture) : -1;
        foreach (var kind in new[] { "player_death", "player_hurt", "weapon_fire" })
        {
            var recorded = demoCombat.Where(e => e.Name == kind).ToArray();
            // CS:S does not normally broadcast damage/fire events to SourceTV.
            // Deaths must reconcile; damage is also checked against native engine logs below.
            if (kind != "player_death" && recorded.Length == 0) continue;
            var captured = capturedCombat.Where(r => r.Kind == kind).ToArray();
            if (captured.Length != recorded.Length || captured.Where((r, i) =>
                r.N("uid") != Number(recorded[i], "userid") ||
                r.Weapon != SourceCombatBreakdown.NormalizeWeapon(recorded[i].Fields.GetValueOrDefault("weapon")?.ToString() ?? "") ||
                kind != "weapon_fire" && r.N("attacker") != Number(recorded[i], "attacker") ||
                kind == "player_death" && r.N("headshot") != Number(recorded[i], "headshot") ||
                kind == "player_hurt" && (r.N("damage") != Number(recorded[i], "dmg_health") ||
                    r.N("health") != Number(recorded[i], "health") || r.N("hitgroup") != Number(recorded[i], "hitgroup"))).Any())
                throw new InvalidDataException("Deathmatch combat does not match SourceTV.");
        }
        var native = new SourceServerCombatDecoder();
        native.Read(logText, run, mapIndex);
        var attacks = native.CurrentSessionEvents.OfType<SourceServerCombatDecoder.DamageEvent>().Select(e => e.Value).ToArray();
        var hurtRows = live.Where(r => r.Kind == "player_hurt" && r.N("attacker") > 0).ToArray();
        if (native.UnparsedAttacks != 0 || native.UnparsedDeaths != 0 || attacks.Length != hurtRows.Length ||
            hurtRows.Where((r, i) => r.N("uid") != attacks[i].VictimUserId || r.N("attacker") != attacks[i].AttackerUserId ||
                r.Weapon != SourceCombatBreakdown.NormalizeWeapon(attacks[i].Weapon) || r.N("damage") != attacks[i].RawDamage ||
                r.N("health") != attacks[i].HealthAfter || r.N("armor") >= 0 && r.N("armor") != attacks[i].ArmorAfter).Any())
            throw new InvalidDataException("Deathmatch damage does not match native engine logs.");

        var roster = players.ToDictionary(p => p.UserId);
        var identities = new Dictionary<(int Uid, int Serial), MatchPlayer>();
        var kills = players.ToDictionary(p => p.Id, _ => 0);
        var deaths = players.ToDictionary(p => p.Id, _ => 0);
        var headshots = players.ToDictionary(p => p.Id, _ => 0);
        var damage = players.ToDictionary(p => p.Id, _ => 0);
        var streak = players.ToDictionary(p => p.Id, _ => 0);
        var longest = players.ToDictionary(p => p.Id, _ => 0);
        var health = new Dictionary<(int, int), int>();
        var weapons = new List<(Guid Player, string Weapon, bool Headshot)>();
        var pairs = new List<(Guid Attacker, Guid Victim)>();
        var body = new List<BodyHitEvidence>();
        var locations = players.ToDictionary(p => p.Id, _ => new List<SpatialEvidence>());
        var shots = new Dictionary<int, (Guid Player, Row Row)>();
        var hits = new HashSet<int>();
        var accuracyComplete = true;
        MatchPlayer Resolve(Row row, bool attacker = false)
        {
            var key = attacker ? (row.N("attacker"), row.N("attackerSerial")) : (row.N("uid"), row.N("serial"));
            return identities.GetValueOrDefault(key) ?? throw new InvalidDataException("Unresolved Deathmatch identity.");
        }
        bool Opponents(Row r, MatchPlayer a, MatchPlayer v) => a.Id != v.Id &&
            r.N("team") is 2 or 3 && r.N("attackerTeam") is 2 or 3 && (freeForAll || a.TournamentTeamId != v.TournamentTeamId);
        void Location(Row row, string prefix, string kind, Guid player, int side)
        {
            int Cell(string axis)
            {
                if (!double.TryParse(row.Text(prefix + axis), CultureInfo.InvariantCulture, out var n) ||
                    !double.IsFinite(n) || Math.Abs(n) > 32768) throw new InvalidDataException("Invalid Deathmatch position.");
                return (int)Math.Floor(n / 128);
            }
            locations[player].Add(new(kind, 0, side == 3 ? "ct" : "t", Cell("x"), Cell("y"), Cell("z"), 1));
        }
        foreach (var row in all)
        {
            if (row.Kind == "identity")
            {
                if (!roster.TryGetValue(row.Text("player"), out var player) || row.N("uid") <= 0 || row.N("serial") <= 0)
                    throw new InvalidDataException("Invalid Deathmatch roster identity.");
                var key = (row.N("uid"), row.N("serial"));
                if (identities.TryGetValue(key, out var previous) && previous.Id != player.Id)
                    throw new InvalidDataException("Conflicting Deathmatch identity.");
                identities[key] = player;
                continue;
            }
            if (row.Text("phase") != "Live") continue;
            if (row.Kind == "player_spawn") { health[(row.N("uid"), row.N("serial"))] = 100; streak[Resolve(row).Id] = 0; continue; }
            if (row.Kind == "player_disconnect") { streak[Resolve(row).Id] = 0; continue; }
            if (row.Kind == "weapon_fire" && Firearms.Contains(row.Weapon))
            {
                var shooter = Resolve(row);
                shots.Add(row.Sequence, (shooter.Id, row));
            }
            if (row.Kind is not ("player_death" or "player_hurt")) continue;
            var victim = Resolve(row);
            if (row.Kind == "player_death") { deaths[victim.Id]++; streak[victim.Id] = 0; }
            var before = health.GetValueOrDefault((row.N("uid"), row.N("serial")), 100);
            if (row.Kind == "player_hurt") health[(row.N("uid"), row.N("serial"))] = Math.Max(0, row.N("health"));
            if (row.N("attacker") <= 0) continue; // World damage and suicides do not award kills.
            var owner = Resolve(row, true);
            if (!Opponents(row, owner, victim)) continue;
            if (row.Kind == "player_death")
            {
                kills[owner.Id]++;
                var hs = row.N("headshot") == 1;
                if (hs) headshots[owner.Id]++;
                longest[owner.Id] = Math.Max(longest[owner.Id], ++streak[owner.Id]);
                weapons.Add((owner.Id, row.Weapon, hs));
                pairs.Add((owner.Id, victim.Id));
                Location(row, "k", "killLocations", owner.Id, row.N("attackerTeam"));
                Location(row, "d", "deathLocations", victim.Id, row.N("team"));
            }
            else
            {
                if (row.N("damage") < 0 || row.N("health") < 0) throw new InvalidDataException("Invalid damage.");
                var effective = Math.Min(before, row.N("damage"));
                damage[owner.Id] += effective;
                body.Add(new(owner.Id, victim.Id, 0, row.Weapon, BodyRegions.Map(row.Text("hitgroup")) ?? "Unknown", 1, effective));
                if (Firearms.Contains(row.Weapon))
                {
                    var matching = firearmGroups[(row.N("attacker"), row.N("attackerSerial"), row.N("tick"))].ToArray();
                    if (matching.Length != 1 || matching[0].Sequence != row.N("candidate") || matching[0].Weapon != row.Weapon ||
                        !shots.ContainsKey(matching[0].Sequence))
                        accuracyComplete = false;
                    else if (row.N("damage") > 0 || row.N("armorDamage") > 0) hits.Add(matching[0].Sequence);
                }
            }
        }
        var results = players.Select(p => new ExtractedPlayerResult(p.Id, null, kills[p.Id], deaths[p.Id], null,
            headshots[p.Id], damage[p.Id], accuracyComplete ? shots.Values.Count(s => s.Player == p.Id) : null,
            accuracyComplete ? shots.Count(s => s.Value.Player == p.Id && hits.Contains(s.Key)) : null,
            "{\"source\":\"SourceTV+CMCAP\",\"mode\":\"Deathmatch\"}",
            new(weapons.Where(w => w.Player == p.Id).GroupBy(w => w.Weapon)
                .Select(g => new PlayerWeaponResult(g.Key, g.Count(), g.Count(w => w.Headshot))).ToArray(), []))).ToArray();
        var advanced = players.Select(p => new AdvancedPlayerStatistics(p.Id, null, longest[p.Id], null, null,
            DeathmatchAnalysisPolicy.Version, Locations: locations[p.Id].GroupBy(l => (l.Kind, l.Side, l.X, l.Y, l.Z))
                .Select(g => g.First() with { Count = g.Count() }).ToArray())).ToArray();
        var stats = new ExtractedStatistics(DeathmatchAnalysisPolicy.Version, false, false, advanced, [], [], [],
            accuracyComplete ? shots.Count > 0 ? "Complete" : "NoShots" : "IncompleteEvidence",
            pairs.GroupBy(p => p).Select(g => new DuelEvidence(g.Key.Attacker, g.Key.Victim, g.Count(), 0)).ToArray(),
            new("Complete", "Complete", body.GroupBy(h => (h.AttackerMatchPlayerId, h.VictimMatchPlayerId, h.Weapon, h.Region))
                .Select(g => g.First() with { Hits = g.Count(), EffectiveEnemyDamage = g.Sum(h => h.EffectiveEnemyDamage) }).ToArray()));
        return new("pending-storage", JsonSerializer.Serialize(new { mode = "Deathmatch", freeForAll, combatReconciled = true,
            captureRows = all.Length, demoEvents = demoCombat.Length }), [], results, stats);
    }
}
