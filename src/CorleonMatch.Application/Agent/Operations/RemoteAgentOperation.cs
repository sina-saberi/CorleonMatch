using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.Policies;
using CorleonMatch.Realtime.Contracts.Commands;

namespace CorleonMatch.Application.Agent.Operations;

public interface IRemoteAgentOperations
{
    int Connections(string userId);
    Task<AgentOperationReceipt> ExecuteAsync(string userId, AgentOperation operation, CancellationToken token);
    Task<AgentOperationControls?> ReadControlsAsync(string userId, Guid tournamentId, CancellationToken token);
}

public sealed record GetRemoteAgentStatus(Guid TournamentId);
public sealed record RemoteAgentStatus(bool Available, string Code, AgentOperationControls? Controls = null);
public sealed record ExecuteRemoteAgentOperation(Guid TournamentId, Guid ExpectedVersion, string Action);

public static class RemoteAgentOperationHandler
{
    public static async Task<RemoteAgentStatus> Handle(GetRemoteAgentStatus query, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRemoteAgentOperations agents, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!user.HasPermission(Permissions.Tournaments.ManageOwn)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([query.TournamentId], token) ?? throw new KeyNotFoundException();
        if (!TournamentAccess.CanManage(user.Id, tournament.HostUserId, user.Roles.Contains(SystemRoles.Administrator)))
            throw new UnauthorizedAccessException();
        var count = agents.Connections(user.Id);
        var controls = count == 1 ? await agents.ReadControlsAsync(user.Id, tournament.Id, token) : null;
        return new(count == 1 && controls is not null,
            count switch { 0 => "AgentOffline", 1 => controls is null ? "AgentNotReady" : "Ready", _ => "MultipleAgents" }, controls);
    }

    public static async Task<AgentOperationReceipt> Handle(ExecuteRemoteAgentOperation command,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IRemoteAgentOperations agents, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!user.HasPermission(Permissions.Tournaments.ManageOwn)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([command.TournamentId], token) ?? throw new KeyNotFoundException();
        if (!TournamentAccess.CanManage(user.Id, tournament.HostUserId, user.Roles.Contains(SystemRoles.Administrator)))
            throw new UnauthorizedAccessException();
        if (command.Action is not ("start" or "warmup" or "pause" or "resume" or "stop" or "recover" or "join" or "reset"))
            throw new ArgumentException("Unknown operation.");
        if (tournament.IsArchived || tournament.Version != command.ExpectedVersion ||
            tournament.Status is not (TournamentStatus.Upcoming or TournamentStatus.Ongoing))
            throw new InvalidOperationException("Tournament changed or has ended.");
        var active = (await runs.ListAsync(x => x.ActiveSlot == 1, x => x,
            q => q.OrderBy(x => x.Id), 0, 1, token)).SingleOrDefault();
        if (active is not null && (active.TournamentId != tournament.Id || active.OwnerUserId != user.Id))
            throw new InvalidOperationException("Another operator owns the active run.");
        if (active is null && command.Action is not ("start" or "warmup"))
            throw new InvalidOperationException("No active run exists.");
        if (active is not null && (command.Action switch
            {
                "start" => active.Phase is not ("Prepared" or "Warmup"),
                "warmup" => active.Phase != "Prepared",
                "pause" => active.Phase != "Live",
                "resume" => active.Phase != "Paused",
                "reset" => active.Phase is not ("Warmup" or "Live" or "Paused"),
                "recover" => active.Phase != "Interrupted",
                _ => false
            }))
            throw new InvalidOperationException("Operation is unavailable in the current phase.");
        return await agents.ExecuteAsync(user.Id, new(tournament.Id, tournament.Version, command.Action), token);
    }
}
