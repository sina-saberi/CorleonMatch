using System.Globalization;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Handlers;

public static class LinkGameIdentityHandler
{
    public static async Task<AgentGameIdentityResult> Handle(LinkGameIdentityCommand command, IAuthenticationService authentication,
        IRepository<ConnectedAccount> accounts, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return new("Unauthorized", null);
        const ulong basis = 76561197960265728;
        var id = command.GameId;
        if (id is null || id.Length != 17 || !ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value <= basis || value > basis + uint.MaxValue || id != value.ToString(CultureInfo.InvariantCulture))
            return new("Invalid", null);
        var existing = (await accounts.ListAsync(a => a.UserId == user.Id && a.Provider == ConnectedAccountProvider.LanGame,
            a => a, q => q.OrderBy(a => a.Id), 0, 1, cancellationToken)).SingleOrDefault();
        if (existing?.ExternalId == id) return new("Linked", id);
        if (existing?.ExternalId != command.ExpectedGameId) return new("Changed", existing?.ExternalId);
        if (await accounts.CountAsync(a => a.Provider == ConnectedAccountProvider.LanGame && a.ExternalId == id && a.UserId != user.Id, cancellationToken) > 0)
            return new("Conflict", null);
        var interrupted = (await runs.ListAsync(
            r => r.ActiveSlot == 1 && r.Phase == "Interrupted" && r.Endpoint == "" &&
                r.MapIndex == 0 && r.Alpha == 0 && r.Bravo == 0,
            r => r.TournamentId, q => q.OrderBy(r => r.Id), 0, 1, cancellationToken)).SingleOrDefault();
        if (await tournaments.CountAsync(t => t.Status == TournamentStatus.Ongoing && t.Id != interrupted &&
            t.Participants.Any(p => p.UserId == user.Id && p.Status == ParticipantStatus.Ready), cancellationToken) > 0)
            return new("ActiveTournament", existing?.ExternalId);
        var now = DateTime.UtcNow;
        var date = DateOnly.FromDateTime(now);
        var time = TimeOnly.FromDateTime(now);
        if (existing is null) accounts.Add(ConnectedAccount.LinkLanGame(user.Id, id, date, time));
        else
        {
            existing.RelinkLanGame(id, date, time);
            accounts.Update(existing);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new("Linked", id);
    }
}
