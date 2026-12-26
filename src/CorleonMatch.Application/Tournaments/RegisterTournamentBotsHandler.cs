using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

public static class RegisterTournamentBotsHandler
{
    public static async Task<Guid> Handle(RegisterTournamentBotsCommand request, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([request.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (tournament.Version != request.ExpectedVersion || tournament.IsArchived || tournament.Status != TournamentStatus.Upcoming)
            throw new InvalidOperationException("Tournament changed or is not editable.");
        var before = TournamentAudit.Snapshot(tournament);
        var ids = request.BotIds;
        if (ids is null || ids.Length > tournament.Capacity ||
            ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length ||
            await players.CountAsync(p => p.IsBot && ids.Contains(p.Id), token) != ids.Length)
            throw new ArgumentException("Only distinct seeded bots may be selected.");

        // The selection is the desired complete bot roster, including an empty selection.
        var activeIds = tournament.Participants.Where(p => p.Status != ParticipantStatus.Withdrawn)
            .Select(p => p.UserId).ToArray();
        var currentBots = await players.ListAsync(p => p.IsBot && activeIds.Contains(p.Id),
            p => p.Id, q => q.OrderBy(p => p.Id), 0, Math.Max(1, activeIds.Length), token);
        if (activeIds.Length - currentBots.Count + ids.Length > tournament.Capacity)
            throw new InvalidOperationException("Not enough slots for the selected bots.");
        foreach (var botId in currentBots.Where(id => !ids.Contains(id)))
            tournament.Withdraw(botId);

        var assignments = (from member in tournament.TeamMembers
                           join participant in tournament.Participants on member.ParticipantId equals participant.Id
                           join team in tournament.Teams on member.TeamId equals team.Id
                           select new { participant.UserId, team.Side }).ToArray();
        var alpha = assignments.Where(x => x.Side == TeamSide.Alpha).Select(x => x.UserId).ToList();
        var bravo = assignments.Where(x => x.Side == TeamSide.Bravo).Select(x => x.UserId).ToList();
        foreach (var id in ids)
        {
            tournament.Join(id);
            tournament.SetReady(id, true);
            if (alpha.Contains(id) || bravo.Contains(id)) continue;
            var target = alpha.Count <= bravo.Count ? alpha : bravo;
            if (target.Count >= tournament.Capacity / 2) throw new InvalidOperationException("No team slot available.");
            target.Add(id);
        }
        tournament.AssignTeams(user.Id, true, alpha, bravo);
        audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Updated, before));
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
