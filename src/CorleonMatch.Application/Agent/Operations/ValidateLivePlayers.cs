using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.Policies;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Application.Agent.Operations;

public sealed record ValidateLivePlayers(TournamentLivePlayerSnapshot Snapshot);

public static class ValidateLivePlayersHandler
{
    /// <summary>Validates transient evidence against the current owned run without database writes.</summary>
    public static async Task<bool> Handle(ValidateLivePlayers query, IAuthenticationService auth,
        IRepository<Tournament> tournaments, IRepository<TournamentRun> runs, CancellationToken token)
    {
        var s = query.Snapshot;
        var user = await auth.CurrentUserAsync();
        if (user is null || s.Players is null || s.Players.Count > 32 || s.RoundSerial < 0 || s.SnapshotTick < 0) return false;
        var run = await runs.FindAsync([s.RunId], token);
        if (run is null || run.OwnerUserId != user.Id || run.TournamentId != s.TournamentId ||
            run.ActiveSlot is null || run.MapIndex != s.MapIndex || run.Phase is not ("Live" or "Paused")) return false;
        var t = await tournaments.FindAsync([s.TournamentId], token);
        if (t is null || t.Status != TournamentStatus.Ongoing || !user.CanManageAgentTournament(t.HostUserId)) return false;
        return s.Players.All(p => p is not null && t.Participants.Any(x => x.UserId == p.PlayerId && x.Status != ParticipantStatus.Withdrawn)) &&
            s.Players.Select(p => p.PlayerId).Distinct().Count() == s.Players.Count;
    }
}