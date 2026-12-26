using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.CasualMatches;

public static class SetCasualMatchRosterHandler
{
    public static async Task<Guid> Handle(SetCasualMatchRosterCommand command, IAuthenticationService authentication,
        IRepository<Player> players, IRepository<Tournament> tournaments, IRepository<AuditLog> audit,
        IUnitOfWork work, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var match = await tournaments.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        if (match.Kind == SessionKind.Tournament || match.IsArchived) throw new KeyNotFoundException();
        if (!user.CanManageAgentTournament(match.HostUserId)) throw new UnauthorizedAccessException();
        if (match.Status != TournamentStatus.Upcoming || match.Version != command.ExpectedVersion)
            throw new InvalidOperationException("Match changed or already started.");

        ArgumentNullException.ThrowIfNull(command.Alpha);
        ArgumentNullException.ThrowIfNull(command.Bravo);
        if (command.Alpha.Length < 1 || command.Bravo.Length < 1 ||
            Math.Max(command.Alpha.Length, command.Bravo.Length) > match.Capacity / 2)
            throw new ArgumentException("Select players within each team's capacity.");
        var ids = command.Alpha.Concat(command.Bravo).ToArray();
        if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length ||
            await players.CountAsync(p => ids.Contains(p.Id), token) != ids.Length)
            throw new ArgumentException("Select distinct registered players or bots.");

        var before = TournamentAudit.Snapshot(match);
        foreach (var participant in match.Participants.Where(p => p.Status != ParticipantStatus.Withdrawn && !ids.Contains(p.UserId)))
            match.Withdraw(participant.UserId);
        foreach (var id in ids)
        {
            match.Join(id);
            match.SetReady(id, true);
        }
        match.AssignTeams(user.Id, user.CanManageAllAgentTournaments(), command.Alpha, command.Bravo);
        audit.Add(TournamentAudit.Record(user, match, AuditAction.Updated, before));
        await work.SaveChangesAsync(token);
        return match.Id;
    }
}
