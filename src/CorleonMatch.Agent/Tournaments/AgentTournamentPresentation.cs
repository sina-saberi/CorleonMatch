using System.Text.Json;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Projects tournament data into Agent presentation state.</summary>
public static class AgentTournamentPresentation
{
    public const int TournamentLimit = 4;

    public static AgentTournamentSummary[] VisibleTournaments(IEnumerable<AgentTournamentSummary> source, Guid? ownedId) =>
        source.Where(t => t.Status is "Upcoming" or "Ongoing").DistinctBy(t => t.Id)
            .OrderByDescending(t => t.Id == ownedId).ThenByDescending(t => t.Status == "Ongoing")
            .ThenBy(t => t.ScheduledDate).ThenBy(t => t.ScheduledTime).ThenBy(t => t.Id)
            .Take(TournamentLimit).ToArray();

    public static AgentPhase[] Phases(AgentTournamentDetail detail, ServerEvidence? evidence,
        string? resultsJson, IReadOnlyCollection<int> warmups, IReadOnlyCollection<int> halftimes)
    {
        var index = evidence?.MapIndex ?? detail.Run?.MapIndex;
        var phase = evidence?.Phase ?? detail.Run?.Phase;
        if (AgentWarmupFlow.IsStandalone(detail))
        {
            var done = phase is "MapComplete" or "Completed";
            var state = done ? AgentPhaseState.Completed :
                phase is "Prepared" or "Restarting" or "Live" or "Paused" ? AgentPhaseState.Current : AgentPhaseState.Pending;
            (int, int)? score = detail.Tournament.Kind == "Casual" && phase is "Live" or "Paused" or "MapComplete" or "Completed"
                ? (evidence?.Alpha ?? detail.Run?.Alpha ?? 0, evidence?.Bravo ?? detail.Run?.Bravo ?? 0)
                : null;
            return [new(detail.Maps.Single().Name, score, state),
                new("Match end", null, done ? state : AgentPhaseState.Pending)];
        }
        var alpha = evidence?.Alpha ?? detail.Run?.Alpha ?? 0;
        var bravo = evidence?.Bravo ?? detail.Run?.Bravo ?? 0;
        ArchivedScore[] scores = [];
        if (resultsJson is not null)
        {
            try { scores = (JsonSerializer.Deserialize<ArchivedScore[]>(resultsJson) ?? [])
                    .Where(s => s is not null).GroupBy(s => s.MapIndex).Where(g => g.Select(s => (s.Alpha,s.Bravo)).Distinct().Count() == 1)
                    .Select(g => g.First()).ToArray(); }
            catch (JsonException) { } // An unavailable archive never implies completion.
        }
        var list = new List<AgentPhase>();
        var maps = detail.Maps.OrderBy(m => m.Order).ToArray();
        var currentMapComplete = index is int mapIndex && mapIndex >= 0 && mapIndex < maps.Length &&
            phase is "Finalizing" or "MapComplete" or "Completed" &&
            alpha >= 0 && bravo >= 0 && (long)alpha + bravo == detail.Configuration.Rounds;
        for (var i = 0; i < maps.Length; i++)
        {
            var archived = scores.FirstOrDefault(s => s.MapIndex == i && s.Alpha >= 0 && s.Bravo >= 0 &&
                (long)s.Alpha + s.Bravo == detail.Configuration.Rounds);
            var current = i == index;
            var ended = current && currentMapComplete;
            var done = archived is not null || ended;
            var playing = current && phase is "Live" or "Paused";
            // A known interrupted attempt remains the current unfinished map.
            // A zero-score interruption alone cannot prove official play began.
            var activeMap = playing || current && (phase == "Restarting" || phase == "Interrupted" && alpha + bravo > 0);
            var started = done || activeMap;
            if (detail.Warmup.Enabled && maps[i].WarmupEnabled && (i == 0 || detail.Warmup.BeforeEveryMap))
                list.Add(new("Warmup", null, (current && phase == "Warmup") ||
                    (i == index + 1 && currentMapComplete && phase is "Finalizing" or "MapComplete") ? AgentPhaseState.Current :
                    started ? warmups.Contains(i) ? AgentPhaseState.Completed : AgentPhaseState.Unknown : AgentPhaseState.Pending));
            // A score at the half boundary does not prove that the side switch happened.
            var switched = halftimes.Contains(i) || (current && evidence?.HalftimeComplete == true);
            list.Add(new("Halftime switch", null, switched ? AgentPhaseState.Completed :
                done ? AgentPhaseState.Unknown : activeMap ? AgentPhaseState.Current : AgentPhaseState.Pending));
            list.Add(new(maps[i].Name, done ? archived is null ? (alpha, bravo) : (archived.Alpha, archived.Bravo) :
                activeMap ? (alpha, bravo) : null, done ? AgentPhaseState.Completed : activeMap && switched ? AgentPhaseState.Current : AgentPhaseState.Pending));
        }
        var allMapsDone = maps.Length > 0 && list.Count(p => p.Name != "Warmup" && p.Name != "Halftime switch" &&
            p.State == AgentPhaseState.Completed) == maps.Length;
        list.Add(new("Match end", null, phase == "Completed" && allMapsDone ? AgentPhaseState.Completed :
            currentMapComplete && index == maps.Length - 1 && phase is "Finalizing" or "MapComplete" ? AgentPhaseState.Current : AgentPhaseState.Pending));
        return list.ToArray();
    }

    public static T[] PhaseWindow<T>(IReadOnlyList<T> phases, int count, int currentIndex)
    {
        if (count <= 0) return [];
        var start = currentIndex < 0 ? 0 : Math.Clamp(currentIndex - count / 2, 0, Math.Max(0, phases.Count - count));
        return phases.Skip(start).Take(count).ToArray();
    }

    private sealed record ArchivedScore(int MapIndex, int Alpha, int Bravo);
}

public enum AgentPhaseState { Pending, Current, Completed, Unknown }
public sealed record AgentPhase(string Name, (int Alpha, int Bravo)? Score, AgentPhaseState State);
