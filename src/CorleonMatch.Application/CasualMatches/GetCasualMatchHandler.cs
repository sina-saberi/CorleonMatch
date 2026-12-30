using System.Text.Json;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.CasualMatches;

public static class GetCasualMatchHandler
{
    public static async Task<CasualMatchDetail> Handle(GetCasualMatchQuery query, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRepository<TournamentRun> runs, IRepository<MatchPlayer> snapshots,
        IAgentPlayerNames playerNames, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var match = await tournaments.FindAsync([query.Id], token) ?? throw new KeyNotFoundException();
        if (match.IsArchived || match.Kind == SessionKind.Tournament) throw new KeyNotFoundException();
        var participant = match.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn);
        if (!user.CanViewTournament(match.HostUserId) && !(participant && user.CanViewOwnTournaments()))
            throw new UnauthorizedAccessException();
        var canManage = user.CanManageAgentTournament(match.HostUserId);
        var run = (await runs.ListAsync(r => r.TournamentId == match.Id, r => r,
            q => q.OrderByDescending(r => r.ActiveSlot != null).ThenByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime),
            0, 1, token)).FirstOrDefault();
        var score = run is null ? null : JsonSerializer.Deserialize<OperationalMapScore[]>(run.ResultsJson)?.SingleOrDefault();
        var roster = (from p in match.Participants
                      join m in match.TeamMembers on p.Id equals m.ParticipantId
                      join team in match.Teams on m.TeamId equals team.Id
                      select new { p.UserId, Team = team.Side.ToString() }).ToArray();
        var frozen = await snapshots.ListAsync(p => p.TournamentId == match.Id, p => p,
            q => q.OrderBy(p => p.Id), 0, 32, token);
        var names = frozen.Count == 0 ? await playerNames.GetAsync(roster.Select(p => p.UserId).ToArray(), token) : [];
        var players = roster.Select(p =>
        {
            var snapshot = frozen.SingleOrDefault(x => x.UserId == p.UserId);
            var name = names.SingleOrDefault(x => x.UserId == p.UserId);
            var stats = score?.Players?.SingleOrDefault(x => x.UserId == p.UserId);
            return new CasualMatchPlayer(p.UserId, snapshot?.DisplayName ?? name?.DisplayName ?? p.UserId,
                snapshot?.IsBot ?? name?.IsBot ?? false, p.Team, stats?.Kills, stats?.Deaths);
        }).ToArray();
        var upcomingDeathmatch = match.Kind == SessionKind.Deathmatch && match.Status == TournamentStatus.Upcoming;
        return new(match.Id, match.Version, match.Name, match.Kind, match.Maps.Single().MapName,
            match.Status.ToString(), run?.Phase, canManage, canManage || participant ? run?.Endpoint : null,
            match.Kind == SessionKind.Casual ? score?.Alpha ?? run?.Alpha : null,
            match.Kind == SessionKind.Casual ? score?.Bravo ?? run?.Bravo : null, players,
            match.Capacity, match.RestrictedWeapons, match.Description,
            match.Kind == SessionKind.Deathmatch ? match.DeathmatchMinutes ?? 5 : null,
            new(match.Configuration.Rounds, match.Configuration.SwitchAfter, match.Configuration.RoundTime,
                match.Configuration.BuyTime, match.Configuration.FreezeTime, match.Configuration.BombTime,
                match.Configuration.StartMoney, match.Configuration.FriendlyFire, match.Configuration.RecordSourceTv,
                match.DeathmatchMinutes, upcomingDeathmatch || match.RandomSpawns, upcomingDeathmatch || match.FreeForAll), match.IsArchived,
            canManage && !match.IsArchived && match.Status == TournamentStatus.Upcoming && run is null);
    }
}
