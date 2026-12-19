using System.Globalization;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Statistics;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class SourceFirearmEvidence
{
    private static readonly HashSet<string> Firearms = new(StringComparer.Ordinal)
    {
        "glock", "usp", "p228", "deagle", "elite", "fiveseven", "ak47", "m4a1", "galil", "famas",
        "aug", "sg552", "awp", "scout", "g3sg1", "sg550", "mac10", "tmp", "mp5navy", "ump45", "p90",
        "m3", "xm1014", "m249"
    };
    private static readonly HashSet<string> NonFirearms = new(StringComparer.Ordinal)
    { "knife", "hegrenade", "flashbang", "smokegrenade", "c4", "world", "" };

    private sealed record Row(string Raw, Dictionary<string, string> Fields)
    {
        public string Text(string key) => Fields.GetValueOrDefault(key, "");
        public int Number(string key) => int.TryParse(Text(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : -1;
        public int Sequence => Number("seq");
        public int Tick => Number("tick");
        public string Kind => Text("kind");
        public string Weapon => SourceCombatBreakdown.NormalizeWeapon(Text("weapon"));
        public (int User, int Serial, int Tick) Shooter => (Number("uid"), Number("serial"), Tick);
    }

    private readonly SortedDictionary<int, Row> _rows = [];
    private bool _invalid;

    public void Invalidate() => _invalid = true;

    // Native logs may overlap across files. The capture sequence, rather than the
    // file or wall-clock time, identifies observations and detects missing events.
    public int? Observe(string line, Guid runId, int mapIndex)
    {
        var offset = line.IndexOf("CMCAP ", StringComparison.Ordinal);
        if (offset < 0) return null;
        var raw = line[(offset + 6)..].Trim();
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var valid = true;
        foreach (var token in raw.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = token.Split('=', 2);
            if (pair.Length != 2 || !fields.TryAdd(pair[0], pair[1])) valid = false;
        }
        var row = new Row(raw, fields);
        if (!Guid.TryParse(row.Text("run"), out var run) || run != runId || row.Number("map") != mapIndex) return null;
        if (!valid || row.Text("v") != "1" || row.Sequence <= 0 || row.Tick < 0 || row.Number("round") < 0 ||
            row.Number("alpha") < 0 || row.Number("bravo") < 0 || row.Text("session").Length == 0 || row.Kind.Length == 0)
        { _invalid = true; return null; }
        if (_rows.TryGetValue(row.Sequence, out var prior))
        {
            if (prior.Raw != row.Raw) _invalid = true;
        }
        else _rows.Add(row.Sequence, row);
        return row.Sequence;
    }

    public sealed record Result(string Status, IReadOnlyDictionary<Guid, (int? Shots, int? Hits)> Players);

    private Row[]? VerifiedRows(IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores,
        IReadOnlyList<ExtractedRound> official, bool reconciled)
    {
        if (!reconciled || _invalid || _rows.Count == 0 || scores.Count == 0 || scores.Count != official.Count ||
            official.Any(r => !r.Eligible)) return null;

        var rows = _rows.Values.ToArray();
        var begin = rows[0];
        var end = rows[^1];
        var session = begin.Text("session");
        if (begin.Kind != "begin" || end.Kind != "end" || end.Text("outcome") != "complete" || end.Number("events") != rows.Length ||
            rows.Count(r => r.Kind == "begin") != 1 || rows.Count(r => r.Kind == "end") != 1 ||
            end.Number("alpha") != scores[^1].Alpha || end.Number("bravo") != scores[^1].Bravo ||
            rows.Where((r, i) => r.Sequence != i + 1 || r.Text("session") != session || (i > 0 && r.Tick < rows[i - 1].Tick)).Any())
            return null;

        return rows;
    }

    public sealed record PlayerActivity(IReadOnlyDictionary<Guid, int>? FlashThrows, IReadOnlyDictionary<Guid, int>? PurchaseSpending);

    public PlayerActivity ReadPlayerActivity(IReadOnlyList<MatchPlayer> players,
        IReadOnlyDictionary<int, MatchPlayer> sessions, IReadOnlyDictionary<Guid, TeamSide> teams,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores, IReadOnlyList<ExtractedRound> official,
        IReadOnlyDictionary<int, SourceServerCombatDecoder.Round> nativeRounds, bool reconciled, bool startupRestart)
    {
        var rows = VerifiedRows(scores, official, reconciled);
        if (rows is null) return new(null, null);
        bool Covered(string key) => rows[0].Text(key) == "1" && rows[^1].Text(key) == "1";
        var legacyFlash = rows[0].Text("flashThrows") == "" && rows[^1].Text("flashThrows") == "";
        var flashCovered = Covered("flashThrows");
        var spendingCovered = Covered("purchaseDebits");
        var throws = rows.Where(r => r.Kind == "weapon_fire" && r.Weapon == "flashbang" && r.Text("phase") == "Live").ToArray();
        var purchases = rows.Where(r => r.Kind == "purchase_debit" && r.Text("phase") == "Live").ToArray();
        var ends = rows.Where(r => r.Kind == "round_end").ToArray();
        if (ends.Length != scores.Count || (!flashCovered && !legacyFlash && !spendingCovered)) return new(null, null);
        var identityRows = rows.Where(r => r.Kind == "identity").ToLookup(r => (r.Number("uid"), r.Number("serial")));
        var flashTotals = players.ToDictionary(p => p.Id, _ => 0);
        var spendingTotals = players.ToDictionary(p => p.Id, _ => 0);
        for (var index = 0; index < scores.Count; index++)
        {
            var score = scores[index];
            var previousEnd = index == 0 ? 0 : ends[index - 1].Sequence;
            var end = ends[index];
            var alpha = index == 0 ? 0 : scores[index - 1].Alpha;
            var bravo = index == 0 ? 0 : scores[index - 1].Bravo;
            var starts = rows.Where(r => r.Sequence > previousEnd && r.Sequence < end.Sequence &&
                r.Kind == "round_start" && r.Text("phase") == "Live").ToArray();
            if (end.Number("round") != index + 1 || end.Number("alpha") != score.Alpha || end.Number("bravo") != score.Bravo ||
                starts.Length == 0 || (starts.Length != 1 && !(index == 0 && startupRestart && starts.Length == 2)) ||
                starts.Any(r => r.Number("round") != index + 1 || r.Number("alpha") != alpha || r.Number("bravo") != bravo) ||
                !nativeRounds.TryGetValue(score.Sequence, out var native)) return new(null, null);

            bool Accumulate(Row[] activity, Dictionary<Guid, int> totals, bool debit)
            {
                var rounds = activity.Where(r => r.Sequence > starts[^1].Sequence && r.Sequence < end.Sequence).ToArray();
                var saved = native.CaptureSequences.ToHashSet();
                if (!rounds.All(r => saved.Contains(r.Sequence))) return false;
                foreach (var row in rounds)
                {
                    var user = row.Number("uid");
                    var serial = row.Number("serial");
                    var identities = identityRows[(user, serial)];
                    if (row.Number("round") != index + 1 || row.Number("alpha") != alpha || row.Number("bravo") != bravo ||
                        !sessions.TryGetValue(user, out var player) || !teams.TryGetValue(player.Id, out var side) ||
                        row.Number("team") != (side.ToString() == official[index].CounterTerroristTeam ? 3 : 2) ||
                        serial <= 0 || !identities.Any(r => r.Sequence < row.Sequence) ||
                        identities.Any(r => r.Text("player") != player.UserId)) return false;
                    var amount = 1;
                    if (debit)
                    {
                        var before = row.Number("before");
                        var after = row.Number("after");
                        amount = row.Number("debit");
                        if (before < 0 || after < 0 || amount < 0 || amount != before - after ||
                            amount > int.MaxValue - totals[player.Id]) return false;
                    }
                    totals[player.Id] += amount;
                }
                return true;
            }
            if ((flashCovered || legacyFlash) && !Accumulate(throws, flashTotals, false))
                flashCovered = legacyFlash = false;
            if (spendingCovered && !Accumulate(purchases, spendingTotals, true))
                spendingCovered = false;
        }
        return new(flashCovered || (legacyFlash && flashTotals.Values.Any(count => count > 0)) ? flashTotals : null,
            spendingCovered ? spendingTotals : null);
    }

    public Result Calculate(IReadOnlyList<MatchPlayer> players, IReadOnlyDictionary<int, MatchPlayer> sessions,
        IReadOnlyDictionary<Guid, TeamSide> teams, IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores,
        IReadOnlyList<ExtractedRound> official, IReadOnlyDictionary<int, SourceServerCombatDecoder.Round> nativeRounds,
        bool reconciled, bool startupRestart)
    {
        var unavailable = new Result("IncompleteEvidence", new Dictionary<Guid, (int?, int?)>());
        if (_rows.Count == 0) return new("NotRecorded", unavailable.Players);
        var rows = VerifiedRows(scores, official, reconciled);
        if (rows is null) return unavailable;
        var begin = rows[0];
        var session = begin.Text("session");
        var identities = new Dictionary<(int User, int Serial), string>();
        foreach (var row in rows.Where(r => r.Kind == "identity"))
        {
            var key = (row.Number("uid"), row.Number("serial"));
            var player = row.Text("player");
            if (key.Item1 <= 0 || key.Item2 <= 0 || player.Length == 0 ||
                (identities.TryGetValue(key, out var previous) && previous != player)) return unavailable;
            identities[key] = player;
        }

        bool Resolve(int uid, int serial, int side, string? ctTeam, out MatchPlayer player)
        {
            player = null!;
            if (!sessions.TryGetValue(uid, out var mapped) || !teams.TryGetValue(mapped.Id, out var team) ||
                identities.GetValueOrDefault((uid, serial)) != mapped.UserId || side != (team.ToString() == ctTeam ? 3 : 2)) return false;
            player = mapped;
            return true;
        }

        var ends = rows.Where(r => r.Kind == "round_end").ToArray();
        if (ends.Length != scores.Count) return unavailable;
        var discharges = players.ToDictionary(p => p.Id, _ => new List<FirearmDischarge>());
        for (var index = 0; index < scores.Count; index++)
        {
            var score = scores[index];
            var roundEnd = ends[index];
            var previousEnd = index == 0 ? 0 : ends[index - 1].Sequence;
            var previousAlpha = index == 0 ? 0 : scores[index - 1].Alpha;
            var previousBravo = index == 0 ? 0 : scores[index - 1].Bravo;
            var starts = rows.Where(r => r.Sequence > previousEnd && r.Sequence < roundEnd.Sequence && r.Kind == "round_start" && r.Text("phase") == "Live").ToArray();
            if (roundEnd.Number("round") != index + 1 || roundEnd.Number("alpha") != score.Alpha || roundEnd.Number("bravo") != score.Bravo ||
                starts.Length == 0 || (starts.Length != 1 && !(index == 0 && startupRestart && starts.Length == 2)) ||
                starts.Any(r => r.Number("round") != index + 1 || r.Number("alpha") != previousAlpha || r.Number("bravo") != previousBravo) ||
                !nativeRounds.TryGetValue(score.Sequence, out var native)) return unavailable;

            var relevant = rows.Where(r => r.Sequence > starts[^1].Sequence && r.Sequence < roundEnd.Sequence &&
                r.Text("phase") == "Live" && r.Kind is "weapon_fire" or "bullet_impact" or "player_hurt").ToArray();
            if (native.CaptureSequences.Any(sequence => !_rows.ContainsKey(sequence))) return unavailable;
            var nativeSequences = native.CaptureSequences.Select(sequence => _rows[sequence])
                .Where(r => r.Text("phase") == "Live" && r.Kind is "weapon_fire" or "bullet_impact" or "player_hurt")
                .Select(r => r.Sequence).ToHashSet();
            if (!nativeSequences.SetEquals(relevant.Select(r => r.Sequence)) ||
                relevant.Any(r => r.Number("round") != index + 1 || r.Number("alpha") != previousAlpha || r.Number("bravo") != previousBravo))
                return unavailable;

            var fires = relevant.Where(r => r.Kind == "weapon_fire").ToArray();
            if (fires.Any(r => !Firearms.Contains(r.Weapon) && !NonFirearms.Contains(r.Weapon))) return unavailable;
            var shots = fires.Where(r => Firearms.Contains(r.Weapon)).ToArray();
            if (shots.GroupBy(r => r.Shooter).Any(g => g.Count() != 1)) return unavailable;
            var byShooter = shots.ToDictionary(r => r.Shooter);
            var shotOwners = new Dictionary<int, MatchPlayer>();
            foreach (var shot in shots)
            {
                if (!Resolve(shot.Number("uid"), shot.Number("serial"), shot.Number("team"), official[index].CounterTerroristTeam, out var owner)) return unavailable;
                shotOwners.Add(shot.Sequence, owner);
            }
            // Impacts independently corroborate the observed discharges. Several
            // impacts in one tick may belong to one shell or a penetrating shot.
            if (relevant.Where(r => r.Kind == "bullet_impact").Any(r => !byShooter.ContainsKey(r.Shooter))) return unavailable;

            var hurts = relevant.Where(r => r.Kind == "player_hurt" && Firearms.Contains(r.Weapon)).ToArray();
            if (native.Attacks.Any(a => !Firearms.Contains(SourceCombatBreakdown.NormalizeWeapon(a.Weapon)) &&
                !NonFirearms.Contains(SourceCombatBreakdown.NormalizeWeapon(a.Weapon)))) return unavailable;
            static string AttackKey(int attacker, int victim, string weapon, int damage, int health, int armor) =>
                $"{attacker}:{victim}:{weapon}:{damage}:{health}:{armor}";
            var expected = native.Attacks.Where(a => Firearms.Contains(SourceCombatBreakdown.NormalizeWeapon(a.Weapon)))
                .Select(a => AttackKey(a.AttackerUserId, a.VictimUserId, SourceCombatBreakdown.NormalizeWeapon(a.Weapon), a.RawDamage, a.HealthAfter, a.ArmorAfter));
            var observed = hurts.Select(r => AttackKey(r.Number("attacker"), r.Number("uid"), r.Weapon, r.Number("damage"), r.Number("health"), r.Number("armor")));
            if (!expected.Order(StringComparer.Ordinal).SequenceEqual(observed.Order(StringComparer.Ordinal))) return unavailable;

            var hit = new HashSet<int>();
            foreach (var hurt in hurts)
            {
                var attacker = hurt.Number("attacker");
                var attackerSerial = hurt.Number("attackerSerial");
                if (!Resolve(attacker, attackerSerial, hurt.Number("attackerTeam"), official[index].CounterTerroristTeam, out var owner) ||
                    !Resolve(hurt.Number("uid"), hurt.Number("serial"), hurt.Number("team"), official[index].CounterTerroristTeam, out var victim)) return unavailable;
                if (teams[owner.Id] == teams[victim.Id]) continue;
                if (!byShooter.TryGetValue((attacker, attackerSerial, hurt.Tick), out var shot) || shot.Weapon != hurt.Weapon ||
                    shot.Sequence != hurt.Number("candidate") || shot.Sequence >= hurt.Sequence) return unavailable;
                if (hurt.Number("damage") > 0 || hurt.Number("armorDamage") > 0) hit.Add(shot.Sequence);
            }
            foreach (var shot in shots)
                discharges[shotOwners[shot.Sequence].Id].Add(new($"{begin.Text("run")}:{begin.Text("map")}:{session}:{shot.Sequence}", true, hit.Contains(shot.Sequence)));
        }

        var totals = discharges.ToDictionary(p => p.Key, p => FirearmAccuracy.Calculate(p.Value, true, true));
        return new(totals.Values.Any(p => p.Shots > 0) ? "Complete" : "NoShots",
            totals.ToDictionary(p => p.Key, p => (p.Value.Shots, p.Value.Hits)));
    }
}
