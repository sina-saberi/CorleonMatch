using System.Text.Json;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Services;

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
        for (var i = 0; i < maps.Length; i++)
        {
            var archived = scores.FirstOrDefault(s => s.MapIndex == i && s.Alpha >= 0 && s.Bravo >= 0 &&
                (long)s.Alpha + s.Bravo == detail.Configuration.Rounds);
            var current = i == index;
            var ended = current && phase is "Finalizing" or "MapComplete" or "Completed" &&
                alpha >= 0 && bravo >= 0 && (long)alpha + bravo == detail.Configuration.Rounds;
            var done = archived is not null || ended;
            var playing = current && phase is "Live" or "Paused";
            var started = done || playing || (current && phase is "Restarting" or "Interrupted" && alpha + bravo > 0);
            if (detail.Warmup.Enabled && maps[i].WarmupEnabled && (i == 0 || detail.Warmup.BeforeEveryMap))
                list.Add(new("Warmup", null, current && phase == "Warmup" ? AgentPhaseState.Current :
                    started ? warmups.Contains(i) ? AgentPhaseState.Completed : AgentPhaseState.Unknown : AgentPhaseState.Pending));
            list.Add(new(maps[i].Name, done ? archived is null ? (alpha, bravo) : (archived.Alpha, archived.Bravo) :
                playing ? (alpha, bravo) : null, done ? AgentPhaseState.Completed : playing ? AgentPhaseState.Current : AgentPhaseState.Pending));
            // A score at the half boundary does not prove that the side switch happened.
            list.Add(new("Halftime switch", null, halftimes.Contains(i) || (current && evidence?.HalftimeComplete == true)
                ? AgentPhaseState.Completed : done ? AgentPhaseState.Unknown : AgentPhaseState.Pending));
        }
        var allMapsDone = maps.Length > 0 && list.Count(p => p.Name != "Warmup" && p.Name != "Halftime switch" &&
            p.State == AgentPhaseState.Completed) == maps.Length;
        list.Add(new("Match end", null, phase == "Completed" && allMapsDone ? AgentPhaseState.Completed :
            index == maps.Length - 1 && phase is "Finalizing" or "MapComplete" ? AgentPhaseState.Current : AgentPhaseState.Pending));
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
