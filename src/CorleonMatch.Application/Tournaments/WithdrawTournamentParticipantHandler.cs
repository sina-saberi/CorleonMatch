using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

public static class WithdrawTournamentParticipantHandler
{
    public static async Task<Guid> Handle(WithdrawTournamentParticipantCommand command,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IRemoteAgentOperations agents, IRepository<AuditLog> audit, IUnitOfWork work, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        if (tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (tournament.Version != command.ExpectedVersion || tournament.IsArchived)
            throw new InvalidOperationException("Tournament changed.");
        ArgumentException.ThrowIfNullOrWhiteSpace(command.UserId);
        var participant = tournament.Participants.SingleOrDefault(p => p.UserId == command.UserId && p.Status != ParticipantStatus.Withdrawn)
            ?? throw new KeyNotFoundException();
        var before = TournamentAudit.Snapshot(tournament);
        if (tournament.Status == TournamentStatus.Upcoming)
            tournament.Withdraw(participant.UserId);
        else
        {
            var run = (await runs.ListAsync(r => r.TournamentId == tournament.Id && r.ActiveSlot != null,
                r => r, q => q.OrderBy(r => r.Id), 0, 1, token)).SingleOrDefault();
            if (tournament.Status != TournamentStatus.Ongoing || run?.Phase != "Warmup")
                throw new InvalidOperationException("Permanent removal is available during warmup.");
            var assigned = tournament.TeamMembers.Any(m => m.ParticipantId == participant.Id);
            tournament.WithdrawDuringWarmup(user.Id, true, participant.UserId);
            if (assigned)
            {
                var receipt = await agents.ExecuteAsync(run.OwnerUserId,
                    new(tournament.Id, command.ExpectedVersion, "withdraw", participant.UserId), token);
                if (!receipt.Succeeded)
                    throw new InvalidOperationException("The owning game server did not confirm the withdrawal.");
            }
        }
        audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Updated, before));
        await work.SaveChangesAsync(token);
        return tournament.Id;
    }
}
