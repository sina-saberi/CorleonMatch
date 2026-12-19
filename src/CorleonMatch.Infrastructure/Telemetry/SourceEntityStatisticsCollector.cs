using System.Buffers.Binary;
using System.Text.Json;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class SourceEntityStatisticsCollector
{
    private readonly Dictionary<int, int> _users = [];
    private readonly Dictionary<int, int> _life = [];
    private readonly Dictionary<int, int> _serials = [];
    private int? _startingRound;
    public Dictionary<int, HashSet<int>> AliveAtStart { get; } = [];
    public List<(int Tick, int Sequence, int? UserId, double? Duration, double? Alpha, string Raw)> Flash { get; } = [];
    private int _sequence;

    public void Observe(JsonElement record, SourceGameEvent? gameEvent)
    {
        var sequence = _sequence++;
        var kind = record.GetProperty("kind").GetString();
        if (kind == "identitySnapshot" && record.GetProperty("hasUserData").GetBoolean())
        {
            var bytes = Convert.FromHexString(record.GetProperty("hex").GetString()!);
            var slot = record.GetProperty("slot").GetInt32() + 1;
            // Fixture-verified protocol-3/network-24 layout, never guess another layout.
            if (bytes.Length == 132)
            {
                var user = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(32, 4));
                if (_users.TryGetValue(slot, out var previousUser) && previousUser != user) _life.Remove(slot);
                _users[slot] = user;
            }
            else _users.Remove(slot);
        }
        if (kind == "entityDelete") _life.Remove(record.GetProperty("entity").GetInt32());
        if (kind == "entityUpdate" && record.GetProperty("class").GetString() == "DT_CSPlayerResource")
        {
            var aliveFlags = new Dictionary<int, int>();
            foreach (var p in record.GetProperty("properties").EnumerateArray())
            {
                var name = p.GetProperty("name").GetString() ?? "";
                var value = p.GetProperty("value");
                if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var n)) continue;
                var separator = name.LastIndexOf('.');
                if (separator < 0 || !int.TryParse(name.AsSpan(separator + 1), out var entity)) continue;
                if (name.StartsWith("m_iHealth.", StringComparison.Ordinal)) _life[entity] = n > 0 ? 0 : 1;
                if (name.StartsWith("m_bAlive.", StringComparison.Ordinal)) aliveFlags[entity] = n == 1 ? 0 : 1;
                if (name.StartsWith("m_bConnected.", StringComparison.Ordinal) && n == 0) _life.Remove(entity);
            }
            foreach (var (entity, life) in aliveFlags) _life[entity] = life;
        }
        if (kind == "entityUpdate" && record.GetProperty("class").GetString() == "DT_CSPlayer")
        {
            var entity = record.GetProperty("entity").GetInt32();
            if (record.GetProperty("updateType").GetInt32() == 2)
            {
                var serial = record.GetProperty("handle").GetInt32();
                if (_serials.TryGetValue(entity, out var previous) && previous != serial) _life.Remove(entity);
                _serials[entity] = serial;
            }
            double? duration = null, alpha = null;
            int? observedLife = null, observedHealth = null;
            foreach (var p in record.GetProperty("properties").EnumerateArray())
            {
                var name = p.GetProperty("name").GetString();
                var value = p.GetProperty("value");
                if (value.ValueKind != JsonValueKind.Number) continue;
                if (name == "DT_BasePlayer.m_lifeState" && value.TryGetInt32(out var life)) observedLife = life;
                if (name == "DT_BasePlayer.m_iHealth" && value.TryGetInt32(out var health)) observedHealth = health;
                if (name == "DT_CSPlayer.m_flFlashDuration" && value.TryGetDouble(out var d)) duration = d;
                if (name == "DT_CSPlayer.m_flFlashMaxAlpha" && value.TryGetDouble(out var a)) alpha = a;
            }
            // Some creation snapshots omit the default lifeState. Positive health
            // independently establishes alive state; its known magnitude discrepancy
            // is irrelevant here. An explicit lifeState takes precedence.
            if (observedLife is int lifeState) _life[entity] = lifeState;
            else if (observedHealth is int hp) _life[entity] = hp > 0 ? 0 : 1;
            if (duration is not null || alpha is not null)
                Flash.Add((record.GetProperty("tick").GetInt32(), sequence, _users.TryGetValue(entity, out var u) ? u : null,
                    duration, alpha, record.GetRawText()));
        }
        if (gameEvent?.Name == "round_start")
        {
            _startingRound = gameEvent.Tick;
            AliveAtStart[gameEvent.Tick] = [];
        }
        else if (gameEvent?.Name is "round_end" or "player_death" or "player_hurt" or "weapon_fire")
            _startingRound = null;

        // SourceTV can send respawn entity updates after the round-start event.
        // Establish the opening roster from observations before combat begins.
        if (_startingRound is int tick)
            AliveAtStart[tick].UnionWith(_life.Where(x => x.Value == 0 && _users.ContainsKey(x.Key)).Select(x => _users[x.Key]));
    }
}
