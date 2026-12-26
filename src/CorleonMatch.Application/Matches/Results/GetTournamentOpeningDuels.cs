using CorleonMatch.Application.Matches.Processing;
using Wolverine;

namespace CorleonMatch.Application.Matches.Results;

/// <summary>Player/team/side filters address the selected participant (killer by default).
/// Role=Victim selects opening deaths, preserving the same opening event.</summary>
public sealed record GetTournamentOpeningDuels(Guid TournamentId, Guid? MapId = null,
    string? Team = null, string? Player = null, string? Side = null, string Role = "Killer");

public sealed record OpeningDuelParticipant(string UserId, string Name, string Team, string Side);
public sealed record OpeningDuelEvent(Guid TournamentMapId, string Map, int RoundSequence, int RoundNumber,
    int Tick, string Weapon, OpeningDuelParticipant Killer, OpeningDuelParticipant Victim,
    string? RoundWinner, bool? KillerWonRound, WorldPosition? KillerPosition, WorldPosition? VictimPosition,
    string PositionStatus, int? CaptureSequence, int? CaptureTick);
public sealed record OpeningDuelReport(string EventStatus, string PositionStatus,
    int? MatchingEvents, int? MissingPositions, IReadOnlyList<OpeningDuelEvent> Events);

public static class GetTournamentOpeningDuelsHandler
{
    public static async Task<OpeningDuelReport> Handle(GetTournamentOpeningDuels query, IMessageBus bus, CancellationToken token)
    {
        if (query.Team is not (null or "Alpha" or "Bravo") || query.Side is not (null or "CT" or "T") ||
            query.Role is not ("Killer" or "Victim") || query.Player is { Length: 0 or > 450 })
            throw new ArgumentException("Invalid opening duel filter.");
        // The established handler owns tournament authorization and latest successful revision selection.
        var result = await bus.InvokeAsync<TournamentResults>(new GetTournamentResults(query.TournamentId), token);
        if (query.MapId is not null && !result.Maps.Any(m => m.TournamentMapId == query.MapId) ||
            query.Player is not null && !result.Maps.SelectMany(m => m.Players).Any(p => p.UserId == query.Player))
            throw new ArgumentException("Unknown opening duel filter.");
        return OpeningDuelReportCalculator.Build(result.Maps, query);
    }
}

public static class OpeningDuelReportCalculator
{
    public static OpeningDuelReport Build(IReadOnlyList<TournamentMapResult> source, GetTournamentOpeningDuels query)
    {
        var maps = source.Where(m => query.MapId is null || m.TournamentMapId == query.MapId).ToArray();
        var status = maps.Length == 0 ? "NotRecorded" : maps.Any(m => !m.Completed ||
            m.AnalysisStatus is "Pending" or "Processing" or "AwaitingUpload" or "NotCaptured") ? "PendingAnalysis" :
            maps.Any(m => m.Statistics?.OpeningDuels is null) ? "NotRecorded" : "Complete";
        // Do not publish a partial subset as a verified empty/complete result.
        if (status != "Complete") return new(status, "NotRecorded", null, null, []);
        var events = new List<OpeningDuelEvent>();
        foreach (var map in maps)
        {
            var rounds = map.Rounds.Where(r => r.Eligible).OrderBy(r => r.Sequence).ToArray();
            foreach (var e in map.Statistics!.OpeningDuels!)
            {
                var index = Array.FindIndex(rounds, r => r.Sequence == e.RoundSequence);
                var killer = map.Players.SingleOrDefault(p => p.MatchPlayerId == e.AttackerMatchPlayerId);
                var victim = map.Players.SingleOrDefault(p => p.MatchPlayerId == e.VictimMatchPlayerId);
                if (index < 0 || killer is null || victim is null || killer.Team == victim.Team || rounds[index].CounterTerroristTeam is null)
                    return new("IncompleteEvidence", "NotRecorded", null, null, []);
                var round = rounds[index];
                OpeningDuelParticipant Participant(TournamentPlayerResult p) => new(p.UserId, p.Name, p.Team,
                    p.Team == round.CounterTerroristTeam ? "CT" : "T");
                var k = Participant(killer);
                var v = Participant(victim);
                var subject = query.Role == "Victim" ? v : k;
                if (query.Team is not null && subject.Team != query.Team || query.Player is not null && subject.UserId != query.Player ||
                    query.Side is not null && subject.Side != query.Side) continue;
                var positions = e.KillerPosition is not null && e.VictimPosition is not null;
                events.Add(new(map.TournamentMapId, map.Name, e.RoundSequence, index + 1, e.Tick, e.Weapon, k, v,
                    round.Winner, round.Winner is null ? null : round.Winner == killer.Team,
                    positions ? e.KillerPosition : null, positions ? e.VictimPosition : null,
                    positions ? "Complete" : "NotRecorded", e.CaptureSequence, e.CaptureTick));
            }
        }
        var missing = events.Count(e => e.PositionStatus != "Complete");
        return new("Complete", missing == 0 ? "Complete" : missing == events.Count ? "NotRecorded" : "Partial",
            events.Count, missing, events);
    }
}
