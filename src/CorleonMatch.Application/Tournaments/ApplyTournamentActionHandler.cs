using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
namespace CorleonMatch.Application.Tournaments;
public static class ApplyTournamentActionHandler
{
    public static async Task<Guid> Handle(ApplyTournamentActionCommand command, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRepository<AuditLog> audit, IRepository<TournamentRun> runs, IUnitOfWork unitOfWork, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        var canManage = tournament.Kind == SessionKind.Tournament
            ? user.HasPermission(Permissions.Tournaments.ManageAll)
            : user.CanManageAgentTournament(tournament.HostUserId);
        if (!canManage || ((tournament.IsArchived || command.Action == "restore") && !user.Roles.Contains(SystemRoles.Administrator)))
            throw new UnauthorizedAccessException();
        if (command.Action == "restore" && !tournament.IsArchived)
            throw new InvalidOperationException("The session is not archived.");
        if (tournament.Version != command.ExpectedVersion) throw new InvalidOperationException("Tournament changed.");
        var before = TournamentAudit.Snapshot(tournament);
        switch(command.Action)
        {
            case "archive": tournament.Archive(user.Id, true); break;
            case "restore": tournament.Restore(user.Id, true); break;
            case "cancel": tournament.Cancel(user.Id, true); break;
            case "abort":
                tournament.Abort(user.Id, true);
                await TournamentRunReservations.ReleaseForAbortAsync(tournament.Id, runs, token);
                break;
            default: throw new ArgumentException("Unknown tournament action.");
        }
        var action = command.Action switch
        { "archive" => AuditAction.Archived, "restore" => AuditAction.Restored, "cancel" => AuditAction.Cancelled, _ => AuditAction.Aborted };
        if (tournament.Version != command.ExpectedVersion) audit.Add(TournamentAudit.Record(user, tournament, action, before));
        await unitOfWork.SaveChangesAsync(token);
        return tournament.Id;
    }
}
