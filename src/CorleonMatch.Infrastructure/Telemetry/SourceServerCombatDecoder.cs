using System.Text.RegularExpressions;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class SourceServerCombatDecoder
{
    private static readonly Regex Phase = new(
        """CORLEON\s+run=(?<run>\S+)\s+map=(?<map>\d+)\s+seq=\d+\s+phase=(?<phase>\S+)""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex AttackLine = new(
        """\x22(?<attacker>[^\x22<]+)<(?<aid>\d+)><[^>]*><(?<at>[^>]*)>\x22\s+attacked\s+\x22(?<victim>[^\x22<]+)<(?<vid>\d+)><[^>]*><(?<vt>[^>]*)>\x22\s+with\s+\x22(?<weapon>[^\x22]+)\x22\s+\(damage\s+\x22(?<damage>\d+)\x22\)\s+\(damage_armor\s+\x22(?<armorDamage>\d+)\x22\)\s+\(health\s+\x22(?<health>\d+)\x22\)\s+\(armor\s+\x22(?<armor>\d+)\x22\)""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex KillLine = new(
        """\x22(?<attacker>[^\x22<]+)<(?<aid>\d+)><[^>]*><(?<at>[^>]*)>\x22\s+killed\s+\x22(?<victim>[^\x22<]+)<(?<vid>\d+)><[^>]*><(?<vt>[^>]*)>\x22\s+with\s+\x22(?<weapon>[^\x22]+)\x22""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex SuicideLine = new(
        "\\x22[^\\x22<]+<(?<id>\\d+)><[^>]*><(?<team>[^>]*)>\\x22\\s+committed suicide with\\s+\\x22(?<weapon>[^\\x22]+)\\x22",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex SessionChange = new(
        """\x22[^\x22<]+<(?<id>\d+)><[^>]*><[^>]*>\x22\s+(?<change>connected|disconnected|joined team)""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex RoundMarker = new(
        """CORLEON_ROUND\s+run=(?<run>\S+)\s+map=(?<map>\d+)\s+seq=(?<seq>\d+)\s+alpha=\d+\s+bravo=\d+""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex WorldDamageLine = new(
        @"\bCMCAP v=1 run=(?<run>\S+) map=(?<map>\d+) session=\d+ seq=\d+ tick=\d+ kind=player_hurt round=\d+ phase=Live alpha=\d+ bravo=\d+ uid=(?<victim>\d+) serial=\d+ team=[23] attacker=0 attackerSerial=0 attackerTeam=0 weapon=\S* damage=(?<damage>\d+) armorDamage=\d+ health=(?<health>\d+) armor=\d+ hitgroup=\d+ candidate=0\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public sealed record Attack(int AttackerUserId, int VictimUserId, string AttackerTeam,
        string VictimTeam, string Weapon, int RawDamage, int HealthAfter, int ArmorAfter, int? EffectiveDamage,
        string? Hitgroup = null);
    private static readonly Regex HitgroupField = new(
        """\(hitgroup\s+\x22(?<value>[^\x22]+)\x22\)""",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PlantLine = new("\\x22[^\\x22<]+<(?<id>\\d+)><[^>]*><[^>]*>\\x22\\s+triggered \\x22Planted_The_Bomb\\x22", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex DefuseLine = new("\\x22[^\\x22<]+<(?<id>\\d+)><[^>]*><CT>\\x22\\s+triggered \\x22Defused_The_Bomb\\x22", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    public sealed record Plant(int Sequence, int UserId);
    public List<Plant> Plants { get; } = [];
    public int UnparsedPlants { get; private set; }
    public sealed record Kill(int AttackerUserId, int VictimUserId, string AttackerTeam, string VictimTeam, string Weapon, bool Headshot = false);
    public abstract record CombatLogEvent;
    public sealed record DamageEvent(Attack Value) : CombatLogEvent;
    public sealed record WorldDamageEvent(int VictimUserId, int RawDamage, int HealthAfter, int? EffectiveDamage) : CombatLogEvent;
    public sealed record KillEvent(Kill Value) : CombatLogEvent;
    public sealed record SessionEvent(int UserId, bool Disconnected = false) : CombatLogEvent;
    public sealed record Round(int Sequence, IReadOnlyList<CombatLogEvent> Events)
    {
        public IReadOnlyList<int> CaptureSequences { get; init; } = [];
        public IReadOnlyList<int> CaptureSequencesBeforeNativeStart { get; init; } = [];
        public IReadOnlyList<int> Defusers { get; init; } = [];
        public IReadOnlyList<Attack> Attacks => Events.OfType<DamageEvent>().Select(x => x.Value).ToArray();
        public IReadOnlyList<Kill> Kills => Events.OfType<KillEvent>().Select(x => x.Value).ToArray();

        public bool HasCombatAfterDisconnect()
        {
            // Earlier combat from a departing player still counts. Events attributed
            // to the disconnected user ID after it leaves contradict the native ledger.
            var disconnected = new HashSet<int>();
            foreach (var item in Events)
            {
                if (item is SessionEvent { Disconnected: true } session) disconnected.Add(session.UserId);
                if (item switch
                {
                    DamageEvent damage => disconnected.Contains(damage.Value.AttackerUserId) || disconnected.Contains(damage.Value.VictimUserId),
                    WorldDamageEvent world => disconnected.Contains(world.VictimUserId),
                    KillEvent kill => disconnected.Contains(kill.Value.AttackerUserId) || disconnected.Contains(kill.Value.VictimUserId),
                    _ => false
                }) return true;
            }
            return false;
        }
    }

    private sealed class OpenRound
    {
        public bool Live { get; set; }
        public bool Ended { get; set; }
        public HashSet<int> UncertainHealth { get; } = [];
        public Dictionary<int, int> Health { get; } = [];
        public List<CombatLogEvent> Events { get; } = [];
        public List<int> Plants { get; } = [];
        public List<int> Defusers { get; } = [];
        public List<int> CaptureSequences { get; } = [];
        public List<int> CaptureSequencesBeforeNativeStart { get; } = [];

        public int? ObserveDamage(int victim, int raw, int health)
        {
            var before = Health.GetValueOrDefault(victim, 100);
            int? effective = !UncertainHealth.Contains(victim) && before > 0 &&
                health == Math.Max(0, before - raw) ? before - health : null;
            Health[victim] = health;
            return effective;
        }
    }

    private OpenRound? _current;
    private bool _live;
    private readonly List<int> _beforeNativeStart = [];
    public Dictionary<int, Round> Rounds { get; } = [];
    public SourceFirearmEvidence FirearmEvidence { get; } = new();
    public int UnparsedAttacks { get; private set; }
    public int UnparsedDeaths { get; private set; }
    public int UnparsedDefuses { get; private set; }
    public bool AssistCoverageComplete => Rounds.Values.All(round =>
        !round.HasCombatAfterDisconnect() && round.Events.All(x =>
            (x is not DamageEvent damage || damage.Value.EffectiveDamage is not null) &&
            (x is not WorldDamageEvent world || world.EffectiveDamage is not null)));
    public int InvalidRoundMarkers { get; private set; }
    // Continuous Deathmatch has no round-end marker; expose its uncommitted live window.
    public IReadOnlyList<CombatLogEvent> CurrentSessionEvents => _current?.Events.ToArray() ?? [];
    public int AssistThreshold { get; init; } = 40;

    public void Read(string text, Guid runId, int mapIndex)
    {
        foreach (var line in text.Split('\n'))
        {
            var captureSequence = FirearmEvidence.Observe(line, runId, mapIndex);
            if (captureSequence is int capture)
            {
                if (_current is { Live: true, Ended: false }) _current.CaptureSequences.Add(capture);
                else if (_live && _current is null) _beforeNativeStart.Add(capture);
            }
            var phase = Phase.Match(line);
            if (phase.Success)
            {
                if (!Guid.TryParse(phase.Groups["run"].Value, out var phaseRun) || phaseRun != runId ||
                    !int.TryParse(phase.Groups["map"].Value, out var phaseMap) || phaseMap != mapIndex) continue;
                _live = phase.Groups["phase"].Value == "Live";
                // A completed warmup round has no official score marker to release it.
                // Detach it before collecting the new official round's freeze events;
                // otherwise they fall between an ended round and native Round_Start.
                if (_live && _current is { Live: false, Ended: true }) _current = null;
                if (!_live) _beforeNativeStart.Clear();
                if (_current is not null && _live) _current.Live = true;
                if (!_live && _current is not null && _current.Ended) _current = null;
                continue;
            }

            if (line.Contains("World triggered \"Round_Start\"", StringComparison.Ordinal))
            {
                var previous = _current;
                _current = new OpenRound { Live = _live };
                // The startup restart can replace a preliminary native round before
                // its score marker exists. Retain its observations for the validated
                // structured freeze window, without adding them to native combat.
                if (previous is { Live: true })
                {
                    _current.CaptureSequencesBeforeNativeStart.AddRange(previous.CaptureSequencesBeforeNativeStart);
                    _current.CaptureSequencesBeforeNativeStart.AddRange(previous.CaptureSequences);
                }
                _current.CaptureSequencesBeforeNativeStart.AddRange(_beforeNativeStart);
                _beforeNativeStart.Clear();
                continue;
            }
            if (line.Contains("World triggered \"Round_End\"", StringComparison.Ordinal))
            {
                if (_current is not null) _current.Ended = true;
                continue;
            }

            var marker = RoundMarker.Match(line);
            if (marker.Success)
            {
                if (!Guid.TryParse(marker.Groups["run"].Value, out var markerRun) || markerRun != runId ||
                    !int.TryParse(marker.Groups["map"].Value, out var markerMap) || markerMap != mapIndex) continue;
                if (!int.TryParse(marker.Groups["seq"].Value, out var sequence) || _current is not { Live: true, Ended: true })
                { InvalidRoundMarkers++; _current = null; continue; }
                var round = new Round(sequence, _current.Events.ToArray())
                {
                    CaptureSequences = _current.CaptureSequences.ToArray(),
                    CaptureSequencesBeforeNativeStart = _current.CaptureSequencesBeforeNativeStart.ToArray(),
                    Defusers = _current.Defusers.ToArray()
                };
                if (Rounds.TryGetValue(sequence, out var existing))
                {
                    if (!existing.Events.SequenceEqual(round.Events)) InvalidRoundMarkers++;
                    if (!existing.Defusers.SequenceEqual(round.Defusers)) UnparsedDefuses++;
                    if (!existing.CaptureSequences.SequenceEqual(round.CaptureSequences)) FirearmEvidence.Invalidate();
                    Rounds[sequence] = existing with { CaptureSequencesBeforeNativeStart = existing.CaptureSequencesBeforeNativeStart
                        .Concat(round.CaptureSequencesBeforeNativeStart).Distinct().ToArray() };
                }
                else
                {
                    Rounds.Add(sequence, round);
                    Plants.AddRange(_current.Plants.Select(id => new Plant(sequence, id)));
                }
                _current = null;
                continue;
            }

            if (_current is null || !_current.Live || _current.Ended) continue;
            if (line.Contains("Defused_The_Bomb", StringComparison.Ordinal))
            {
                var defuse = DefuseLine.Match(line);
                if (defuse.Success && int.TryParse(defuse.Groups["id"].Value, out var defuser)) _current.Defusers.Add(defuser);
                else UnparsedDefuses++;
                continue;
            }
            var world = WorldDamageLine.Match(line);
            if (world.Success)
            {
                if (!Guid.TryParse(world.Groups["run"].Value, out var worldRun) || worldRun != runId ||
                    !int.TryParse(world.Groups["map"].Value, out var worldMap) || worldMap != mapIndex) continue;
                var victim = int.Parse(world.Groups["victim"].Value);
                var raw = int.Parse(world.Groups["damage"].Value);
                var health = int.Parse(world.Groups["health"].Value);
                var effective = _current.ObserveDamage(victim, raw, health);
                _current.Events.Add(new WorldDamageEvent(victim, raw, health, effective));
                continue;
            }
            if (line.Contains("Planted_The_Bomb", StringComparison.Ordinal))
            {
                var plant = PlantLine.Match(line);
                if (plant.Success) _current.Plants.Add(int.Parse(plant.Groups["id"].Value));
                else UnparsedPlants++;
                continue;
            }
            var session = SessionChange.Match(line);
            if (session.Success && int.TryParse(session.Groups["id"].Value, out var changed))
            {
                _current.Events.Add(new SessionEvent(changed, session.Groups["change"].Value == "disconnected"));
                _current.Health.Remove(changed);
                _current.UncertainHealth.Add(changed);
                continue;
            }

            if (line.Contains(" attacked ", StringComparison.Ordinal))
            {
                var match = AttackLine.Match(line);
                if (!match.Success) { UnparsedAttacks++; continue; }
                var attacker = int.Parse(match.Groups["aid"].Value);
                var victim = int.Parse(match.Groups["vid"].Value);
                var raw = int.Parse(match.Groups["damage"].Value);
                var health = int.Parse(match.Groups["health"].Value);
                var armor = int.Parse(match.Groups["armor"].Value);
                var effective = _current.ObserveDamage(victim, raw, health);
                var hitgroup = HitgroupField.Match(line);
                _current.Events.Add(new DamageEvent(new Attack(attacker, victim,
                    match.Groups["at"].Value, match.Groups["vt"].Value, match.Groups["weapon"].Value,
                    raw, health, armor, effective, hitgroup.Success ? hitgroup.Groups["value"].Value : null)));
                continue;
            }

            var suicide = SuicideLine.Match(line);
            if (suicide.Success)
            {
                var id = int.Parse(suicide.Groups["id"].Value);
                var team = suicide.Groups["team"].Value;
                _current.Events.Add(new KillEvent(new Kill(id, id, team, team, suicide.Groups["weapon"].Value)));
                _current.Health[id] = 0;
                continue;
            }
            var kill = KillLine.Match(line);
            if (kill.Success)
            {
                _current.Events.Add(new KillEvent(new Kill(int.Parse(kill.Groups["aid"].Value),
                    int.Parse(kill.Groups["vid"].Value), kill.Groups["at"].Value,
                    kill.Groups["vt"].Value, kill.Groups["weapon"].Value, line.Contains("(headshot)", StringComparison.Ordinal))));
                _current.Health[int.Parse(kill.Groups["vid"].Value)] = 0;
            }
            else if (line.Contains(" killed ", StringComparison.Ordinal) ||
                     line.Contains("committed suicide", StringComparison.Ordinal)) UnparsedDeaths++;
        }
    }

    public IReadOnlyDictionary<int, int> CalculateAssists(IReadOnlyDictionary<int, int>? sessionAliases = null)
    {
        int Identity(int userId) => sessionAliases?.GetValueOrDefault(userId, userId) ?? userId;
        var counts = new Dictionary<int, int>();
        foreach (var round in Rounds.Values)
        {
            var ledger = new Dictionary<int, Dictionary<int, int>>();
            var invalid = new HashSet<int>();
            var dead = new HashSet<int>();
            foreach (var item in round.Events)
            {
                if (item is SessionEvent session)
                {
                    // A departing victim's life ends, but damage they already
                    // dealt to other victims still earns assists. Reconnects
                    // have distinct user IDs and are merged at the player boundary.
                    ledger.Remove(session.UserId);
                    continue;
                }
                if (item is DamageEvent damage)
                {
                    var attack = damage.Value;
                    if (!IsEnemy(attack.AttackerUserId, attack.VictimUserId, attack.AttackerTeam, attack.VictimTeam)) continue;
                    if (attack.EffectiveDamage is null || invalid.Contains(attack.AttackerUserId) || dead.Contains(attack.VictimUserId))
                    { invalid.Add(attack.VictimUserId); continue; }
                    if (!ledger.TryGetValue(attack.VictimUserId, out var contributions))
                        ledger[attack.VictimUserId] = contributions = [];
                    var contributor = Identity(attack.AttackerUserId);
                    contributions[contributor] = contributions.GetValueOrDefault(contributor) + attack.EffectiveDamage.Value;
                    continue;
                }
                if (item is KillEvent kill)
                {
                    var value = kill.Value;
                    if (IsEnemy(value.AttackerUserId, value.VictimUserId, value.AttackerTeam, value.VictimTeam) &&
                        !invalid.Contains(value.VictimUserId) && !invalid.Contains(value.AttackerUserId) &&
                        !dead.Contains(value.VictimUserId) && ledger.TryGetValue(value.VictimUserId, out var contributions))
                    {
                        foreach (var contribution in contributions)
                            if (contribution.Key != Identity(value.AttackerUserId) && !invalid.Contains(contribution.Key) &&
                                contribution.Value >= AssistThreshold)
                                counts[contribution.Key] = counts.GetValueOrDefault(contribution.Key) + 1;
                    }
                    ledger.Remove(value.VictimUserId);
                    dead.Add(value.VictimUserId);
                }
            }
        }
        return counts;
    }

    public (IReadOnlyDictionary<int, int> Damage, IReadOnlySet<int> UnknownPlayers) CalculateEnemyDamage()
    {
        var damage = new Dictionary<int, int>();
        var unknown = new HashSet<int>();
        foreach (var attack in Rounds.Values.SelectMany(x => x.Attacks))
        {
            if (!IsEnemy(attack.AttackerUserId, attack.VictimUserId, attack.AttackerTeam, attack.VictimTeam)) continue;
            if (attack.EffectiveDamage is null) unknown.Add(attack.AttackerUserId);
            else damage[attack.AttackerUserId] = damage.GetValueOrDefault(attack.AttackerUserId) + attack.EffectiveDamage.Value;
        }
        return (damage, unknown);
    }

    private static bool IsEnemy(int attacker, int victim, string attackerTeam, string victimTeam) =>
        attacker != victim && attackerTeam is "CT" or "TERRORIST" &&
        victimTeam is "CT" or "TERRORIST" && attackerTeam != victimTeam;
}
