using System.Text;
using System.Text.Json;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed record SourceGameEvent(int Tick, int MessageIndex, string Name, IReadOnlyDictionary<string, object> Fields);

public sealed class SourceEventDecoder
{
    private sealed record EventDefinition(string Name, (int Type, string Name)[] Fields);
    private readonly Dictionary<int, EventDefinition> _schema = new();
    public int DecodedCount { get; private set; }
    public int ErrorCount { get; private set; }
    public IReadOnlySet<string> AvailableEvents => _schema.Values.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);

    public SourceGameEvent? Decode(JsonElement record)
    {
        var kind = record.GetProperty("kind").GetString();
        if (kind is not ("eventSchema" or "gameEvent")) return null;
        try
        {
            var reader = new BitReader(record.GetProperty("hex").GetString()!, record.GetProperty("bitLength").GetInt32());
            if (kind == "eventSchema")
            {
                var count = record.GetProperty("eventCount").GetInt32();
                if (count is < 0 or > 512) throw new InvalidDataException("Invalid event count.");
                var definitions = new Dictionary<int, EventDefinition>();
                for (var i = 0; i < count; i++)
                {
                    var id = (int)reader.Read(9);
                    var name = reader.String();
                    var fields = new List<(int, string)>();
                    int type;
                    while ((type = (int)reader.Read(3)) != 0)
                    {
                        if (fields.Count >= 128) throw new InvalidDataException("Too many event fields.");
                        fields.Add((type, reader.String()));
                    }
                    definitions.Add(id, new(name, fields.ToArray()));
                }
                foreach (var item in definitions) _schema[item.Key] = item.Value;
                return null;
            }
            var definition = _schema[(int)reader.Read(9)];
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var field in definition.Fields)
                values.Add(field.Name, reader.Value(field.Type));
            if (reader.Remaining != 0) throw new InvalidDataException("Unconsumed event bits.");
            var result = new SourceGameEvent(record.GetProperty("tick").GetInt32(),
                record.GetProperty("messageIndex").GetInt32(), definition.Name, values);
            DecodedCount++;
            return result;
        }
        catch (Exception e) when (e is InvalidDataException or FormatException or KeyNotFoundException or ArgumentException or InvalidOperationException or OverflowException)
        {
            ErrorCount++;
            if (kind == "eventSchema") _schema.Clear();
            return null;
        }
    }

    private sealed class BitReader
    {
        private readonly byte[] _bytes;
        private readonly int _length;
        private int _position;
        public int Remaining => _length - _position;

        public BitReader(string hex, int length)
        {
            _bytes = Convert.FromHexString(hex);
            if (length < 0 || length > (long)_bytes.Length * 8) throw new InvalidDataException("Invalid bit length.");
            _length = length;
        }

        public ulong Read(int bits)
        {
            if (bits < 0 || bits > 64 || bits > Remaining) throw new InvalidDataException("Truncated event.");
            ulong result = 0;
            for (var i = 0; i < bits; i++, _position++)
                result |= (ulong)((_bytes[_position / 8] >> (_position % 8)) & 1) << i;
            return result;
        }

        public string String()
        {
            var bytes = new List<byte>();
            byte value;
            while ((value = (byte)Read(8)) != 0)
            {
                if (bytes.Count >= 4096) throw new InvalidDataException("Event string too long.");
                bytes.Add(value);
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }

        public object Value(int type) => type switch
        {
            1 => String(),
            2 => BitConverter.Int32BitsToSingle(unchecked((int)Read(32))),
            3 => unchecked((int)Read(32)),
            4 => (int)unchecked((short)Read(16)),
            5 => (int)Read(8),
            6 => Read(1) != 0,
            7 => Read(64).ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => throw new InvalidDataException("Unsupported event field.")
        };
    }
}
