using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

public static class RegisterTournamentPlayersHandler
{
    public static async Task<Guid> Handle(RegisterTournamentPlayersCommand request, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([request.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (tournament.Version != request.ExpectedVersion || tournament.IsArchived || tournament.Status != TournamentStatus.Upcoming)
            throw new InvalidOperationException("Tournament changed or is not editable.");

        var ids = request.PlayerIds;
        if (ids is null || ids.Length == 0 || ids.Length > tournament.Capacity ||
            ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length ||
            await players.CountAsync(p => !p.IsBot && ids.Contains(p.Id), token) != ids.Length)
            throw new ArgumentException("Select distinct human players.");

        var activeIds = tournament.Participants.Where(p => p.Status != ParticipantStatus.Withdrawn)
            .Select(p => p.UserId).ToHashSet(StringComparer.Ordinal);
        if (activeIds.Count + ids.Count(id => !activeIds.Contains(id)) > tournament.Capacity)
            throw new InvalidOperationException("Not enough slots for the selected players.");

        var before = TournamentAudit.Snapshot(tournament);
        foreach (var id in ids)
        {
            tournament.Join(id);
            tournament.ConfirmParticipation(id);
        }

        if (tournament.Version != request.ExpectedVersion)
            audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Updated, before));
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
