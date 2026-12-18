using System.Text;

namespace CorleonMatch.Realtime.Contracts.Models;

public sealed record EvidenceCapability(string Status, string Reason);
public sealed record CaptureCertification(string Version, string Status, IReadOnlyList<string> Problems,
    IReadOnlyDictionary<string, EvidenceCapability> Capabilities, int OfficialRounds, int RawEvents);

// Shared, deterministic capture checks. No statistics or trust in a manifest's own claims.
public static class CaptureIntegrityValidator
{
    public static bool HasCompleteDemoFraming(Stream stream)
    {
        if (!stream.CanSeek || stream.Length is < 1073 or > 512L * 1024 * 1024) return false;
        try
        {
            stream.Position = 0;
            using var reader = new BinaryReader(stream, Encoding.UTF8, true);
            if (!reader.ReadBytes(8).SequenceEqual("HL2DEMO\0"u8.ToArray()) || reader.ReadInt32() != 3 || reader.ReadInt32() != 24) return false;
            stream.Position = 1072;
            while (stream.Position < stream.Length)
            {
                var command = reader.ReadByte();
                if (command == 7) return true; // Stop payload is engine-owned; not a byte search.
                _ = reader.ReadInt32();
                if (command is 1 or 2) stream.Position += 76 + 8;
                else if (command == 3) continue;
                else if (command == 5) stream.Position += 4;
                else if (command is not (4 or 6 or 8)) return false;
                var length = reader.ReadInt32();
                if (length < 0 || length > stream.Length - stream.Position) return false;
                stream.Position += length;
            }
        }
        catch (EndOfStreamException) { }
        return false;
    }

    public static CaptureCertification Validate(Guid run, int map, int expectedRounds, bool demoComplete, IEnumerable<string> lines)
    {
        var problems = new List<string>();
        var records = new SortedDictionary<int, Dictionary<string, string>>();
        string? session = null;
        if (!demoComplete) problems.Add("Demo framing is incomplete or unsupported.");
        foreach (var line in lines)
        {
            var offset = line.IndexOf("CMCAP ", StringComparison.Ordinal);
            if (offset < 0) continue;
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            var valid = true;
            foreach (var item in line[(offset + 6)..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = item.Split('=', 2);
                if (parts.Length != 2 || !fields.TryAdd(parts[0], parts[1])) valid = false;
            }
            if (!fields.TryGetValue("run", out var runValue) || !Guid.TryParse(runValue, out var actualRun) || actualRun != run ||
                !fields.TryGetValue("map", out var mapValue) || !int.TryParse(mapValue, out var actualMap) || actualMap != map) continue;
            if (!valid || !fields.TryGetValue("v", out var version) || version != "1" ||
                !fields.TryGetValue("session", out var currentSession) ||
                !fields.TryGetValue("seq", out var sequence) || !int.TryParse(sequence, out var seq) || seq <= 0 ||
                !fields.ContainsKey("kind")) { problems.Add("Malformed telemetry record."); continue; }
            session ??= currentSession;
            if (session != currentSession) { problems.Add("Multiple capture sessions for one map."); continue; }
            if (records.TryGetValue(seq, out var prior))
            {
                if (prior.Count != fields.Count || prior.Any(p => !fields.TryGetValue(p.Key, out var v) || p.Value != v))
                    problems.Add("Conflicting telemetry sequence.");
                continue; // Identical log overlap is idempotent.
            }
            records.Add(seq, fields);
        }
        int Number(Dictionary<string, string> row, string key) => row.TryGetValue(key, out var value) && int.TryParse(value, out var n) ? n : -1;
        if (records.Count == 0) problems.Add("Versioned telemetry is missing.");
        var next = 1;
        var lastTick = -1;
        var rounds = 0;
        var roundOpen = false;
        foreach (var (sequence, row) in records)
        {
            if (sequence != next++) problems.Add("Telemetry sequence gap.");
            var tick = Number(row, "tick");
            if (tick < lastTick || tick < 0) problems.Add("Telemetry tick order conflict.");
            lastTick = tick;
            if (row["kind"] == "round_start" && row.GetValueOrDefault("phase") == "Live")
            {
                if (roundOpen) problems.Add("Official round restarted without an outcome.");
                roundOpen = true;
                if (Number(row, "round") != rounds + 1) problems.Add("Official round identity conflict.");
            }
            if (row["kind"] == "round_end")
            {
                if (!roundOpen || Number(row, "round") != rounds + 1) problems.Add("Unmatched round outcome.");
                rounds++;
                roundOpen = false;
                if (Number(row, "alpha") + Number(row, "bravo") != rounds) problems.Add("Round score conflict.");
            }
            if (row["kind"] == "round_start" && row.GetValueOrDefault("phase") is "Finalizing" or "MapComplete")
                problems.Add("Extra round actually started after the final outcome.");
        }
        if (roundOpen || rounds != expectedRounds) problems.Add("Official round coverage is incomplete.");
        if (records.Count > 0 && (records.First().Value["kind"] != "begin" || records.Last().Value["kind"] != "end" ||
            records.Last().Value.GetValueOrDefault("outcome") != "complete" || Number(records.Last().Value, "events") != records.Count))
            problems.Add("Clean capture start/end markers are missing or conflicting.");
        var capabilities = new Dictionary<string, EvidenceCapability>
        {
            ["demoFraming"] = new(demoComplete ? "Verified" : "Incomplete", "Framing and stop only; not semantic completeness."),
            ["telemetryContinuity"] = new(problems.Count == 0 ? "Verified" : records.Count == 0 ? "Missing" : "Incomplete", "Session, sequence, tick, footer and official round checks."),
            ["firearmAccuracy"] = new("Unsupported", "Discharge scope and hit association are not independently validated."),
        };
        foreach (var feature in new[] { "killsDeaths", "damageAssists", "firearmEvents", "he", "flashBlindness", "smokeCoordinates", "bombObjectives", "participationSurvival" })
            capabilities[feature] = new(records.Count == 0 ? "Missing" : "Incomplete", "Raw events preserved when emitted; independent capability reconciliation pending.");
        return new("capture-integrity-v1", "Incomplete", problems.Distinct().ToArray(), capabilities, rounds, records.Count);
    }
}
