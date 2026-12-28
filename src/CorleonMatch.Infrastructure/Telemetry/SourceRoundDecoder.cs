using System.Text.Json;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed record SourceRound(int Sequence, int Segment, int StartTick, int? EndTick,
    int? Winner, int? Reason, string Status, IReadOnlyList<SourceGameEvent> CombatEvents);

public sealed class SourceRoundDecoder
{
    private readonly List<SourceRound> _rounds = [];
    private readonly List<SourceGameEvent> _combat = [];
    private int? _start;
    private int _segment;
    private bool _started;
    private readonly List<SourceGameEvent> _leadingEnds = [];
    public IReadOnlyList<SourceRound> Rounds => _rounds;
    public IReadOnlyList<SourceGameEvent> LeadingEnds => _leadingEnds;
    public int UnmatchedEnds { get; private set; }

    public void Observe(SourceGameEvent e)
    {
        switch (e.Name)
        {
            case "round_start":
                _started = true;
                if (_start.HasValue) Close(e.Tick, null, null, "Superseded");
                _start = e.Tick;
                break;
            case "round_end":
                var reason = Number(e, "reason");
                var winner = Number(e, "winner");
                if (reason == 15)
                {
                    if (_start.HasValue) Close(e.Tick, winner, reason, "Restart");
                    _segment++;
                }
                else if (_start.HasValue)
                    Close(e.Tick, winner, reason, reason == 9 ? "Draw" : winner is 2 or 3 ? "Completed" : "Unknown");
                else
                {
                    UnmatchedEnds++;
                    if (!_started) _leadingEnds.Add(e);
                }
                break;
            case "player_death":
            case "player_hurt":
            case "weapon_fire":
            case "bullet_impact":
            case "bomb_planted":
            case "bomb_defused":
                // The terminal objective can be dispatched immediately after round_end.
                if (_start is null && e.Name == "bomb_defused" && _rounds.Count > 0 &&
                    _rounds[^1] is { Reason: 6 } completed && completed.EndTick == e.Tick)
                    _rounds[^1] = completed with { CombatEvents = [.. completed.CombatEvents, e] };
                else if (_start.HasValue) _combat.Add(e);
                break;
            case "player_blind":
            case "flashbang_detonate":
            case "smokegrenade_detonate":
            case "player_disconnect":
            case "player_team":
            case "player_spawn":
                if (_start.HasValue) _combat.Add(e);
                break;
        }
    }

    public void Complete()
    {
        if (_start.HasValue) Close(null, null, null, "Incomplete");
    }

    private void Close(int? end, int? winner, int? reason, string status)
    {
        _rounds.Add(new(_rounds.Count + 1, _segment, _start!.Value, end, winner, reason, status, _combat.ToArray()));
        _start = null;
        _combat.Clear();
    }

    private static int? Number(SourceGameEvent e, string field) =>
        e.Fields.TryGetValue(field, out var value) && value is int n ? n : null;
}
