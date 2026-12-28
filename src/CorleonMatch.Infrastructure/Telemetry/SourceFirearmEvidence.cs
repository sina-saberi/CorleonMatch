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
        public (int User, int Serial) Owner => (Number("uid"), Number("serial"));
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

    public sealed record Result(string Status, IReadOnlyDictionary<Guid, (int? Shots, int? Hits)> Players,
        IReadOnlyDictionary<Guid, IReadOnlyList<WeaponAccuracyEvidence>>? Weapons = null);

    public sealed record RoundParticipation(IReadOnlySet<Guid> Played, IReadOnlySet<Guid> Survived);

    public IReadOnlyList<ClutchEvidence>? ReadClutches(IReadOnlyList<MatchPlayer> players,
        IReadOnlyDictionary<int, MatchPlayer> sessions, IReadOnlyDictionary<Guid, TeamSide> teams,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores, IReadOnlyList<ExtractedRound> official,
        IReadOnlyList<SourceRound> demoRounds, SourceServerCombatDecoder combat, bool reconciled,
        IReadOnlyList<RoundParticipation>? participation)
    {
        var rows = VerifiedRows(scores, official, reconciled);
        if (rows is null || participation?.Count != scores.Count ||
            !SourceKillReconciliation.Ordered(demoRounds, scores, combat, sessions, teams)) return null;
        var identities = rows.Where(r => r.Kind == "identity").ToLookup(r => r.Owner);
        var ends = rows.Where(r => r.Kind == "round_end").ToArray();
        if (ends.Length != scores.Count) return null;
        var result = new List<ClutchEvidence>();
        for (var index = 0; index < scores.Count; index++)
        {
            var before = index == 0 ? 0 : ends[index - 1].Sequence;
            var window = rows.Where(r => r.Sequence > before && r.Sequence < ends[index].Sequence).ToArray();
            var start = window.LastOrDefault(r => r.Kind == "round_start" && r.Text("phase") == "Live");
            if (start is null) return null;
            var deaths = window.Where(r => r.Sequence > start.Sequence && r.Kind == "player_death").ToArray();
            var demoDeaths = demoRounds[index].CombatEvents.Where(e => e.Name == "player_death").ToArray();
            var native = combat.Rounds[scores[index].Sequence].Kills;
            if (deaths.Length != native.Count || deaths.Length != demoDeaths.Length) return null;
            for (var i = 0; i < deaths.Length; i++)
                if (deaths[i].Number("uid") != native[i].VictimUserId || deaths[i].Number("attacker") != native[i].AttackerUserId ||
                    deaths[i].Weapon != SourceCombatBreakdown.NormalizeWeapon(native[i].Weapon) ||
                    deaths[i].Number("headshot") != (native[i].Headshot ? 1 : 0)) return null;
            var lives = new Dictionary<int, (Guid Player, bool Alive, int Team)>();
            var spawned = new HashSet<Guid>();
            var candidates = new Dictionary<Guid, (int N, int Tick, int UserId)>();
            var teamTicks = demoRounds[index].CombatEvents.Where(e => e.Name == "player_team" &&
                    e.Fields.GetValueOrDefault("userid") is int && e.Fields.GetValueOrDefault("team") is int &&
                    e.Fields.GetValueOrDefault("oldteam") is int)
                .GroupBy(e => ((int)e.Fields["userid"], (int)e.Fields["team"], (int)e.Fields["oldteam"]))
                .ToDictionary(g => g.Key, g => new Queue<int>(g.Select(e => e.Tick)));
            var started = false;
            var deathIndex = 0;
            bool Resolve(Row row, out MatchPlayer player)
            {
                player = null!;
                if (!sessions.TryGetValue(row.Number("uid"), out var known)) return false;
                var identity = identities[row.Owner];
                if (row.Number("serial") <= 0 || !identity.Any(r => r.Sequence < row.Sequence) ||
                    identity.Any(r => r.Text("player") != known.UserId)) return false;
                player = known;
                return true;
            }
            HashSet<Guid>? Living()
            {
                var active = lives.Values.Where(l => l.Alive && l.Team is 2 or 3).ToArray();
                if (active.Select(l => l.Player).Distinct().Count() != active.Length || active.Any(l =>
                    !teams.TryGetValue(l.Player, out var team) || l.Team != (team.ToString() == official[index].CounterTerroristTeam ? 3 : 2))) return null;
                return active.Select(l => l.Player).ToHashSet();
            }
            bool Observe(int? tick)
            {
                var alive = Living();
                if (alive is null) return false;
                foreach (var side in new[] { TeamSide.Alpha, TeamSide.Bravo })
                {
                    var own = alive.Where(id => teams[id] == side).ToArray();
                    var enemies = alive.Count(id => teams[id] != side);
                    // A returning teammate ends an ongoing solo attempt.
                    if (own.Length > 1)
                        foreach (var id in candidates.Keys.Where(id => teams[id] == side &&
                            lives.TryGetValue(candidates[id].UserId, out var life) && life.Alive && life.Team is 2 or 3).ToArray()) candidates.Remove(id);
                    if (own.Length != 1 || enemies == 0 || candidates.ContainsKey(own[0])) continue;
                    // Never invent a SourceTV tick for an unmatched spawn/team event.
                    if (tick is null) return false;
                    candidates.Add(own[0], (enemies, tick.Value, lives.Single(l => l.Value.Player == own[0] && l.Value.Alive && l.Value.Team is 2 or 3).Key));
                }
                return true;
            }
            foreach (var row in window)
            {
                // Complete the start frame first: halftime team switches and
                // respawns share its tick. Later life changes remain ordered.
                if (!started && row.Sequence > start.Sequence && row.Tick > start.Tick)
                { started = true; if (!Observe(demoRounds[index].StartTick)) return null; }
                if (started && row.Kind is "position" or "weapon_fire" && sessions.ContainsKey(row.Number("uid")) &&
                    (!lives.TryGetValue(row.Number("uid"), out var observedLife) || !observedLife.Alive ||
                     observedLife.Team is not (2 or 3) || row.Number("team") != observedLife.Team)) return null;
                if (row.Kind is not ("player_spawn" or "player_team" or "player_disconnect" or "player_death")) continue;
                if (row.Kind == "player_death" && row.Sequence < start.Sequence) continue;
                if (row.Kind == "player_death" && row.Tick == start.Tick) return null;
                if (row.Sequence > start.Sequence && (row.Number("round") != index + 1 ||
                    row.Number("alpha") != (index == 0 ? 0 : scores[index - 1].Alpha) ||
                    row.Number("bravo") != (index == 0 ? 0 : scores[index - 1].Bravo) ||
                    row.Text("phase") is not ("Live" or "Paused"))) return null;
                int? teamTick = row.Kind == "player_team" && teamTicks.TryGetValue((row.Number("uid"), row.Number("newTeam"), row.Number("oldTeam")), out var ticks) && ticks.TryDequeue(out var observedTick) ? observedTick : null;
                var known = sessions.ContainsKey(row.Number("uid"));
                if (!known)
                {
                    if (row.Kind == "player_death" || row.Number("team") is 2 or 3 || row.Number("newTeam") is 2 or 3) return null;
                    continue; // An unadmitted spectator does not enter the playing roster.
                }
                // Team selection can precede admission and spawn. It cannot
                // establish a living player on its own.
                if (row.Kind == "player_team" && !lives.ContainsKey(row.Number("uid"))) continue;
                if (!Resolve(row, out var player)) return null;
                var uid = row.Number("uid");
                int? tick = null;
                if (row.Kind == "player_spawn")
                {
                    lives[uid] = (player.Id, true, row.Number("team"));
                    if (row.Number("team") is 2 or 3) spawned.Add(player.Id);
                    // The persisted model has one attempt per player/round;
                    // do not merge two different lives into a fabricated win.
                    if (started && candidates.ContainsKey(player.Id)) return null;
                }
                else if (row.Kind == "player_team")
                {
                    // Selecting a playing team after leaving does not prove a
                    // respawn. Only a subsequent spawn can establish life again.
                    if (lives.TryGetValue(uid, out var life)) lives[uid] = life with
                    { Team = row.Number("newTeam"), Alive = life.Alive && row.Number("newTeam") is 2 or 3 };
                    tick = teamTick;
                }
                else if (row.Kind == "player_disconnect")
                {
                    lives.Remove(uid);
                    tick = demoRounds[index].CombatEvents.FirstOrDefault(e => e.Name == "player_disconnect" &&
                        e.Fields.TryGetValue("userid", out var user) && user is int id && id == uid)?.Tick;
                }
                else
                {
                    if (!lives.TryGetValue(uid, out var life) || !life.Alive) return null;
                    lives[uid] = life with { Alive = false };
                    tick = demoDeaths[deathIndex++].Tick;
                }
                if (started && !Observe(tick)) return null;
            }
            if (!started && !Observe(demoRounds[index].StartTick)) return null;
            var survivors = Living();
            if (survivors is null || !spawned.SetEquals(participation![index].Played) ||
                !survivors.SetEquals(participation[index].Survived)) return null;
            foreach (var (id, candidate) in candidates)
            {
                var player = players.Single(p => p.Id == id);
                result.Add(new(id, player.TournamentTeamId, teams[id].ToString(),
                    teams[id].ToString() == official[index].CounterTerroristTeam ? "CT" : "T", official[index].Sequence,
                    candidate.Tick, candidate.N, official[index].Winner == teams[id].ToString() && survivors.Contains(id) &&
                    lives.TryGetValue(candidate.UserId, out var finalLife) && finalLife.Alive && finalLife.Team is 2 or 3 ? "Won" : "Lost"));
            }
        }
        return result;
    }

    public bool HasParticipation => _rows.Values.Any(row => row.Text("participation").Length != 0 || row.Kind == "participation");

    public IReadOnlyList<RoundParticipation>? ReadParticipation(IReadOnlyList<MatchPlayer> players,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores, bool startupRestart)
    {
        var rows = VerifiedCapture(scores);
        if (rows is null || rows[0].Text("participation") != "1" || rows[^1].Text("participation") != "1") return null;
        var byIdentity = players.ToDictionary(p => p.UserId, p => p.Id, StringComparer.Ordinal);
        var ends = rows.Where(r => r.Kind == "round_end").ToArray();
        if (ends.Length != scores.Count || rows.Count(r => r.Kind == "participation") != scores.Count * players.Count) return null;
        var result = new List<RoundParticipation>();
        for (var index = 0; index < scores.Count; index++)
        {
            var previousEnd = index == 0 ? 0 : ends[index - 1].Sequence;
            var alpha = index == 0 ? 0 : scores[index - 1].Alpha;
            var bravo = index == 0 ? 0 : scores[index - 1].Bravo;
            var end = ends[index];
            var starts = rows.Where(r => r.Sequence > previousEnd && r.Sequence < end.Sequence &&
                r.Kind == "round_start" && r.Text("phase") == "Live").ToArray();
            if (end.Number("round") != index + 1 || end.Number("alpha") != scores[index].Alpha || end.Number("bravo") != scores[index].Bravo ||
                starts.Length == 0 || (starts.Length != 1 && !(index == 0 && startupRestart && starts.Length == 2)) ||
                starts.Any(r => r.Number("round") != index + 1 || r.Number("alpha") != alpha || r.Number("bravo") != bravo)) return null;
            var attendance = rows.Where(r => r.Kind == "participation" && r.Sequence > starts[^1].Sequence && r.Sequence < end.Sequence).ToArray();
            var seen = new HashSet<Guid>();
            var played = new HashSet<Guid>();
            var survived = new HashSet<Guid>();
            foreach (var row in attendance)
            {
                var active = row.Number("played");
                var alive = row.Number("survived");
                if (!byIdentity.TryGetValue(row.Text("player"), out var player) || !seen.Add(player) ||
                    row.Text("phase") != "Live" || row.Number("round") != index + 1 || row.Number("alpha") != alpha || row.Number("bravo") != bravo ||
                    active is not (0 or 1) || alive is not (0 or 1) || alive > active) return null;
                if (active == 1) played.Add(player);
                if (alive == 1) survived.Add(player);
            }
            if (seen.Count != players.Count || played.Count == 0) return null;
            result.Add(new(played, survived));
        }
        return result;
    }

    private Row[]? VerifiedRows(IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores,
        IReadOnlyList<ExtractedRound> official, bool reconciled)
    {
        if (!reconciled || scores.Count != official.Count ||
            official.Any(r => !r.Eligible)) return null;
        return VerifiedCapture(scores);
    }

    private Row[]? VerifiedCapture(IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores)
    {
        if (_invalid || _rows.Count == 0 || scores.Count == 0) return null;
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

    public sealed record PlayerActivity(IReadOnlyDictionary<Guid, int>? FlashThrows, IReadOnlyDictionary<Guid, int>? PurchaseSpending,
        IReadOnlyDictionary<Guid, IReadOnlyList<RoundPurchaseEvidence>>? RoundPurchases = null,
        IReadOnlyDictionary<Guid, IReadOnlyList<SpatialEvidence>>? Locations = null,
        IReadOnlyList<CapturedDeathPosition>? DeathPositions = null);

    public sealed record CapturedDeathPosition(int RoundSequence, Guid AttackerMatchPlayerId,
        Guid VictimMatchPlayerId, string Weapon, WorldPosition KillerPosition, WorldPosition VictimPosition,
        int CaptureSequence, int CaptureTick);

    public PlayerActivity ReadPlayerActivity(IReadOnlyList<MatchPlayer> players,
        IReadOnlyDictionary<int, MatchPlayer> sessions, IReadOnlyDictionary<Guid, TeamSide> teams,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores, IReadOnlyList<ExtractedRound> official,
        IReadOnlyDictionary<int, SourceServerCombatDecoder.Round> nativeRounds, bool reconciled, bool startupRestart,
        IReadOnlyList<RoundParticipation>? participation = null)
    {
        var rows = VerifiedRows(scores, official, reconciled);
        if (rows is null) return new(null, null);
        bool Covered(string key) => rows[0].Text(key) == "1" && rows[^1].Text(key) == "1";
        var legacyFlash = rows[0].Text("flashThrows") == "" && rows[^1].Text("flashThrows") == "";
        var flashCovered = Covered("flashThrows");
        var spendingCovered = Covered("purchaseDebits");
        var categoriesCovered = Covered("purchaseItems");
        var spatialCovered = Covered("spatial");
        var throws = rows.Where(r => r.Kind == "weapon_fire" && r.Weapon == "flashbang" && r.Text("phase") == "Live").ToArray();
        var purchases = rows.Where(r => r.Kind == "purchase_debit" && r.Text("phase") == "Live").ToArray();
        var ends = rows.Where(r => r.Kind == "round_end").ToArray();
        if (ends.Length != scores.Count || (!flashCovered && !legacyFlash && !spendingCovered && !spatialCovered)) return new(null, null);
        var identityRows = rows.Where(r => r.Kind == "identity").ToLookup(r => (r.Number("uid"), r.Number("serial")));
        var flashTotals = players.ToDictionary(p => p.Id, _ => 0);
        var spendingTotals = players.ToDictionary(p => p.Id, _ => 0);
        var purchaseRounds = players.ToDictionary(p => p.Id, _ => new List<RoundPurchaseEvidence>());
        var locations = players.ToDictionary(p => p.Id, _ => new List<SpatialEvidence>());
        var deathPositions = new List<CapturedDeathPosition>();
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

            var roundSpending = players.ToDictionary(p => p.Id, _ => 0);
            var roundCategories = players.ToDictionary(p => p.Id, _ => new Dictionary<string, int>());
            var categoryKnown = players.ToDictionary(p => p.Id, _ => categoriesCovered);
            bool Resolve(Row row, string userKey, string serialKey, string teamKey, out MatchPlayer player)
            {
                player = null!;
                var user = row.Number(userKey);
                var serial = row.Number(serialKey);
                var identities = identityRows[(user, serial)];
                if (!sessions.TryGetValue(user, out var owner)) return false;
                player = owner;
                return row.Number("round") == index + 1 && row.Number("alpha") == alpha && row.Number("bravo") == bravo &&
                    teams.TryGetValue(owner.Id, out var side) &&
                    row.Number(teamKey) == (side.ToString() == official[index].CounterTerroristTeam ? 3 : 2) &&
                    serial > 0 && identities.Any(r => r.Sequence < row.Sequence) && identities.All(r => r.Text("player") == owner.UserId);
            }
            bool Accumulate(Row[] activity, Dictionary<Guid, int> totals, bool debit)
            {
                var rounds = activity.Where(r => r.Sequence > starts[^1].Sequence && r.Sequence < end.Sequence).ToArray();
                // Native Round_Start is written at freeze end. Purchases during the
                // preceding freeze are in the structured official round as well.
                var saved = (debit ? native.CaptureSequences.Concat(native.CaptureSequencesBeforeNativeStart)
                    : native.CaptureSequences).ToHashSet();
                if (!rounds.All(r => saved.Contains(r.Sequence))) return false;
                foreach (var row in rounds)
                {
                    if (!Resolve(row, "uid", "serial", "team", out var player)) return false;
                    if (participation is not null && !participation[index].Played.Contains(player.Id)) return false;
                    var amount = 1;
                    if (debit)
                    {
                        var before = row.Number("before");
                        var after = row.Number("after");
                        amount = row.Number("debit");
                        if (before < 0 || after < 0 || amount < 0 || amount != before - after ||
                            amount > int.MaxValue - totals[player.Id]) return false;
                        roundSpending[player.Id] += amount;
                        var category = PurchaseCategory(row.Text("item"));
                        if (amount > 0 && row.Text("item").Length == 0) categoryKnown[player.Id] = false;
                        roundCategories[player.Id][category] = roundCategories[player.Id].GetValueOrDefault(category) + amount;
                    }
                    totals[player.Id] += amount;
                }
                return true;
            }
            if ((flashCovered || legacyFlash) && !Accumulate(throws, flashTotals, false))
                flashCovered = legacyFlash = false;
            if (spendingCovered && !Accumulate(purchases, spendingTotals, true))
                spendingCovered = false;
            if (spendingCovered)
                foreach (var player in players.Where(p => participation is null || participation[index].Played.Contains(p.Id)))
                    purchaseRounds[player.Id].Add(new(official[index].Sequence,
                        teams[player.Id].ToString() == official[index].CounterTerroristTeam ? "ct" : "t", roundSpending[player.Id],
                        teams[player.Id].ToString() == official[index].Winner,
                        categoryKnown[player.Id] || roundSpending[player.Id] == 0 ? roundCategories[player.Id].Where(c => c.Value > 0)
                            .Select(c => new PurchaseCategoryEvidence(c.Key, c.Value)).ToArray() : null));

            if (spatialCovered)
            {
                var spatialRows = rows.Where(r => r.Sequence > starts[^1].Sequence && r.Sequence < end.Sequence &&
                    r.Text("phase") == "Live" && r.Kind is "position" or "player_death").ToArray();
                var nativeSequences = native.CaptureSequences.ToHashSet();
                var freezeSequences = native.CaptureSequencesBeforeNativeStart.ToHashSet();
                bool AddLocation(Row row, MatchPlayer player, string kind, string prefix)
                {
                    if (!TryCell(row.Text(prefix + "x"), out var x) || !TryCell(row.Text(prefix + "y"), out var y) ||
                        !TryCell(row.Text(prefix + "z"), out var z)) return false;
                    locations[player.Id].Add(new(kind, official[index].Sequence,
                        teams[player.Id].ToString() == official[index].CounterTerroristTeam ? "ct" : "t", x, y, z, 1));
                    return true;
                }
                foreach (var row in spatialRows)
                {
                    if (!nativeSequences.Contains(row.Sequence) && !(row.Kind == "position" && freezeSequences.Contains(row.Sequence)))
                    { spatialCovered = false; break; }
                    if (row.Kind == "position")
                    {
                        if (!Resolve(row, "uid", "serial", "team", out var player) || !AddLocation(row, player, "movement", ""))
                        { spatialCovered = false; break; }
                    }
                    else if (row.Number("attackerTeam") is 2 or 3 && row.Number("team") is 2 or 3 && row.Number("attackerTeam") != row.Number("team"))
                    {
                        if (!Resolve(row, "uid", "serial", "team", out var victim) ||
                            !Resolve(row, "attacker", "attackerSerial", "attackerTeam", out var attacker) ||
                            !AddLocation(row, victim, "deathLocations", "d") || !AddLocation(row, attacker, "killLocations", "k"))
                        { spatialCovered = false; break; }
                        if (!TryPosition(row, "k", out var killerPosition) || !TryPosition(row, "d", out var victimPosition))
                        { spatialCovered = false; break; }
                        deathPositions.Add(new(official[index].Sequence, attacker.Id, victim.Id, row.Weapon,
                            killerPosition, victimPosition, row.Sequence, row.Tick));
                    }
                }
                var enemyKills = native.Kills.Where(k => k.AttackerTeam != k.VictimTeam && k.AttackerUserId != k.VictimUserId)
                    .Select(k => (k.AttackerUserId, k.VictimUserId, Weapon: SourceCombatBreakdown.NormalizeWeapon(k.Weapon)));
                var observedKills = spatialRows.Where(r => r.Kind == "player_death" && r.Number("attackerTeam") is 2 or 3 &&
                    r.Number("team") is 2 or 3 && r.Number("attackerTeam") != r.Number("team"))
                    .Select(r => (r.Number("attacker"), r.Number("uid"), Weapon: r.Weapon));
                if (!enemyKills.SequenceEqual(observedKills)) spatialCovered = false;
            }
        }
        return new(flashCovered || (legacyFlash && flashTotals.Values.Any(count => count > 0)) ? flashTotals : null,
            spendingCovered ? spendingTotals : null,
            spendingCovered ? purchaseRounds.ToDictionary(p => p.Key, p => (IReadOnlyList<RoundPurchaseEvidence>)p.Value.ToArray()) : null,
            spatialCovered ? locations.ToDictionary(p => p.Key, p => (IReadOnlyList<SpatialEvidence>)p.Value
                .GroupBy(l => l).Select(g => g.Key with { Count = g.Count() }).ToArray()) : null,
            spatialCovered ? deathPositions.ToArray() : null);
    }

    private static bool TryPosition(Row row, string prefix, out WorldPosition position)
    {
        position = null!;
        bool Number(string key, out double value) => double.TryParse(row.Text(prefix + key),
            NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && Math.Abs(value) <= 32768;
        if (!Number("x", out var x) || !Number("y", out var y) || !Number("z", out var z)) return false;
        position = new(x, y, z);
        return true;
    }

    private static bool TryCell(string value, out int cell)
    {
        cell = 0;
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var coordinate) ||
            !double.IsFinite(coordinate) || Math.Abs(coordinate) > 32768) return false;
        cell = (int)Math.Floor(coordinate / 128);
        return true;
    }

    private static string PurchaseCategory(string item)
    {
        var weapon = SourceCombatBreakdown.NormalizeWeapon(item);
        if (weapon is "glock" or "usp" or "p228" or "deagle" or "elite" or "elites" or "fiveseven" or "fn57") return "secondary";
        if (Firearms.Contains(weapon)) return "primary";
        return weapon switch
        {
            "hegrenade" or "flashbang" or "smokegrenade" => "grenades",
            "vest" or "vesthelm" or "kevlar" or "assaultsuit" => "armor",
            "defuser" or "nvgs" or "primammo" or "secammo" => "equipment",
            _ => "other"
        };
    }

    private static bool CanReachBurstTick(Row shot, int tick, double tickInterval)
    {
        // The second and third burst projectiles are emitted separately by CS:S.
        // Allow three ticks for frame quantization and delayed event delivery.
        var burstDuration = shot.Weapon switch { "glock" => 0.10, "famas" => 0.15, _ => 0 };
        return burstDuration > 0 && double.IsFinite(tickInterval) && tickInterval > 0 && tick > shot.Tick &&
            tick - shot.Tick <= Math.Ceiling(burstDuration / tickInterval) + 3;
    }

    private static Dictionary<(int User, int Serial, int Tick), Row>? MatchDelayedBurstImpacts(
        Row[] fires, Row[] impacts, ILookup<(int User, int Serial, int Tick), Row> byShooter, double tickInterval)
    {
        var sameTickImpacts = impacts.Select(impact => impact.Shooter).Where(byShooter.Contains).ToHashSet();
        var firesByOwner = fires.ToLookup(fire => fire.Owner);
        var matched = new Dictionary<(int User, int Serial, int Tick), Row>();
        foreach (var impact in impacts)
        {
            if (byShooter.Contains(impact.Shooter)) continue;
            var prior = firesByOwner[impact.Owner].TakeWhile(fire => fire.Sequence < impact.Sequence).ToArray();
            var latest = prior.LastOrDefault();
            if (latest is null || !sameTickImpacts.Contains(latest.Shooter) || !CanReachBurstTick(latest, impact.Tick, tickInterval) ||
                byShooter[latest.Shooter].Skip(1).Any() ||
                prior.Count(fire => CanReachBurstTick(fire, impact.Tick, tickInterval)) != 1)
                return null;
            matched[impact.Shooter] = latest;
        }

        return matched.Values.GroupBy(shot => shot.Sequence).Any(group => group.Count() > 2) ? null : matched;
    }

    public Result Calculate(IReadOnlyList<MatchPlayer> players, IReadOnlyDictionary<int, MatchPlayer> sessions,
        IReadOnlyDictionary<Guid, TeamSide> teams, IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores,
        IReadOnlyList<ExtractedRound> official, IReadOnlyDictionary<int, SourceServerCombatDecoder.Round> nativeRounds,
        bool reconciled, bool startupRestart, double tickInterval, IReadOnlyList<RoundParticipation>? participation = null)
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
        var weaponCounts = players.ToDictionary(p => p.Id, _ => new Dictionary<(string Weapon, string Side), (int Shots, int Hits)>());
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
            var byShooter = shots.ToLookup(r => r.Shooter);
            var impacts = relevant.Where(r => r.Kind == "bullet_impact").ToArray();
            var impactsByShooter = impacts.ToLookup(r => r.Shooter);
            foreach (var group in byShooter.Where(group => group.Skip(1).Any()))
            {
                // A server frame can contain several discharges. Each needs its own
                // impact between its fire event and the next fire event.
                var sameTickImpacts = impactsByShooter[group.Key];
                if (sameTickImpacts.Any(impact => impact.Sequence < group.First().Sequence)) return unavailable;
                var nextFireSequence = int.MaxValue;
                foreach (var shot in group.Reverse())
                {
                    if (!sameTickImpacts.Any(impact => shot.Sequence < impact.Sequence && impact.Sequence < nextFireSequence))
                        return unavailable;
                    nextFireSequence = shot.Sequence;
                }
            }
            var shotOwners = new Dictionary<int, MatchPlayer>();
            foreach (var shot in shots)
            {
                if (!Resolve(shot.Number("uid"), shot.Number("serial"), shot.Number("team"), official[index].CounterTerroristTeam, out var owner)) return unavailable;
                if (participation is not null && !participation[index].Played.Contains(owner.Id)) return unavailable;
                shotOwners.Add(shot.Sequence, owner);
            }
            var delayedBursts = MatchDelayedBurstImpacts(fires, impacts, byShooter, tickInterval);
            if (delayedBursts is null) return unavailable;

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
                var shooter = (attacker, attackerSerial, hurt.Tick);
                var sameTickShots = byShooter[shooter];
                // The capture's damage candidate identifies the most recent fire event.
                // With several discharges in a tick it cannot independently identify the hit.
                if (sameTickShots.Skip(1).Any()) return unavailable;
                if (teams[owner.Id] == teams[victim.Id]) continue;
                var candidate = hurt.Number("candidate");
                var shot = sameTickShots.FirstOrDefault();
                if (shot is not null)
                {
                    if (shot.Sequence != candidate) return unavailable;
                }
                else if (candidate != 0 || !delayedBursts.TryGetValue(shooter, out shot)) return unavailable;
                if (shot.Weapon != hurt.Weapon || shot.Sequence >= hurt.Sequence) return unavailable;
                if (hurt.Number("damage") > 0 || hurt.Number("armorDamage") > 0) hit.Add(shot.Sequence);
            }
            foreach (var shot in shots)
            {
                var owner = shotOwners[shot.Sequence].Id;
                var enemyHit = hit.Contains(shot.Sequence);
                discharges[owner].Add(new($"{begin.Text("run")}:{begin.Text("map")}:{session}:{shot.Sequence}", true, enemyHit));
                var key = (shot.Weapon, teams[owner].ToString() == official[index].CounterTerroristTeam ? "ct" : "t");
                var counts = weaponCounts[owner].GetValueOrDefault(key);
                weaponCounts[owner][key] = (counts.Shots + 1, counts.Hits + (enemyHit ? 1 : 0));
            }
        }

        var totals = discharges.ToDictionary(p => p.Key, p => FirearmAccuracy.Calculate(p.Value, true, true));
        return new(totals.Values.Any(p => p.Shots > 0) ? "Complete" : "NoShots",
            totals.ToDictionary(p => p.Key, p => (p.Value.Shots, p.Value.Hits)),
            weaponCounts.ToDictionary(p => p.Key, p => (IReadOnlyList<WeaponAccuracyEvidence>)p.Value
                .OrderBy(w => w.Key).Select(w => new WeaponAccuracyEvidence(w.Key.Weapon, w.Key.Side, w.Value.Shots, w.Value.Hits)).ToArray()));
    }
}
