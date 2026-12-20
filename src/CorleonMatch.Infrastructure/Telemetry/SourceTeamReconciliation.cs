using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceTeamReconciliation
{
    public static bool TryResolve(IReadOnlyCollection<MatchPlayer> roster,
        IReadOnlyDictionary<int, MatchPlayer> sessions,
        IReadOnlyCollection<SourceServerEvidenceDecoder.SideObservation> observations,
        int switchAfter, int rounds, out Guid alphaTeamId, out Dictionary<Guid, TeamSide> teamByPlayer,
        IReadOnlySet<Guid>? verifiedAbsent = null)
    {
        alphaTeamId = Guid.Empty;
        teamByPlayer = [];
        if (switchAfter <= 0 || switchAfter >= rounds || sessions.Count == 0 ||
            roster.Select(x => x.TournamentTeamId).Distinct().Count() != 2 ||
            roster.Any(x => x.TournamentTeamId == Guid.Empty) ||
            roster.Select(x => x.Id).Distinct().Count() != roster.Count)
            return false;

        var byTeam = new Dictionary<Guid, TeamSide>();
        var observedPlayers = new HashSet<Guid>();
        var observedSessions = new HashSet<int>();
        foreach (var observation in observations)
        {
            if (!sessions.TryGetValue(observation.UserId, out var player) ||
                observation.GameTeam is not (2 or 3) ||
                observation.CompletedRounds < 0 || observation.CompletedRounds > rounds)
                return false;

            var firstHalf = observation.CompletedRounds < switchAfter;
            var side = (observation.GameTeam == 3) == firstHalf ? TeamSide.Alpha : TeamSide.Bravo;
            if (byTeam.TryGetValue(player.TournamentTeamId, out var previous) && previous != side)
                return false;
            byTeam[player.TournamentTeamId] = side;
            observedPlayers.Add(player.Id);
            observedSessions.Add(observation.UserId);
        }

        if (byTeam.Count != 2 || byTeam.Values.Distinct().Count() != 2 ||
            sessions.Keys.Any(id => !observedSessions.Contains(id)) ||
            roster.Any(p => (!observedPlayers.Contains(p.Id) && verifiedAbsent?.Contains(p.Id) != true) || !byTeam.ContainsKey(p.TournamentTeamId)))
            return false;

        alphaTeamId = byTeam.Single(x => x.Value == TeamSide.Alpha).Key;
        teamByPlayer = roster.ToDictionary(x => x.Id, x => byTeam[x.TournamentTeamId]);
        return true;
    }
}
