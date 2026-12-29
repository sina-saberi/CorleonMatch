using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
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

public sealed class TournamentOperationRejectedException(string code, string message) : InvalidOperationException(message)
{
    public string Code { get; } = code;
}

public static class RemoteAgentOperationHandler
{
    public static async Task<RemoteAgentStatus> Handle(GetRemoteAgentStatus query, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRemoteAgentOperations agents, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([query.TournamentId], token) ?? throw new KeyNotFoundException();
        if (!user.CanManageAgentTournament(tournament.HostUserId))
            throw new UnauthorizedAccessException();
        var count = agents.Connections(user.Id);
        var controls = count == 1 ? await agents.ReadControlsAsync(user.Id, tournament.Id, token) : null;
        return new(count == 1 && controls is not null,
            count switch { 0 => "AgentOffline", 1 => controls is null ? "AgentNotReady" : "Ready", _ => "MultipleAgents" }, controls);
    }

    public static async Task<AgentOperationReceipt> Handle(ExecuteRemoteAgentOperation command,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IRemoteAgentOperations agents, IRepository<AuditLog> audit, IUnitOfWork work, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([command.TournamentId], token) ?? throw new KeyNotFoundException();
        if (!user.CanManageAgentTournament(tournament.HostUserId))
            throw new UnauthorizedAccessException();
        if (command.Action is not ("start" or "warmup" or "pause" or "resume" or "stop" or "abort" or "recover" or "join" or "reset" or "finish"))
            throw new ArgumentException("Unknown operation.");
        if (tournament.Kind != SessionKind.Tournament && command.Action is "warmup" or "reset" ||
            command.Action == "finish" && tournament.Kind != SessionKind.Deathmatch ||
            command.Action == "abort" && tournament.Kind == SessionKind.Tournament)
            throw new ArgumentException("Operation is unavailable for this match type.");
        if (tournament.IsArchived || tournament.Version != command.ExpectedVersion ||
            tournament.Status is not (TournamentStatus.Upcoming or TournamentStatus.Ongoing))
            throw new TournamentOperationRejectedException("TournamentChanged", "Tournament changed or has ended.");
        if (tournament.Kind != SessionKind.Tournament && command.Action == "start" && tournament.TeamMembers.Count == 0)
            throw new TournamentOperationRejectedException("RosterNotReady", "Save the match teams before starting.");
        var active = (await runs.ListAsync(x => x.ActiveSlot == 1, x => x,
            q => q.OrderBy(x => x.Id), 0, 1, token)).SingleOrDefault();
        if (command.Action == "abort")
        {
            if (tournament.Status != TournamentStatus.Ongoing)
                throw new TournamentOperationRejectedException("TournamentChanged", "The match is no longer ongoing.");
            var before = TournamentAudit.Snapshot(tournament);
            tournament.Abort(user.Id, user.CanManageAllAgentTournaments());
            if (active?.TournamentId == tournament.Id &&
                await runs.FindAsync([active.Id], token) is { ActiveSlot: 1 } matchRun)
                matchRun.Stop();
            audit.Add(TournamentAudit.Record(user, tournament, AuditAction.Aborted, before));
            await work.SaveChangesAsync(token);
            return new(true, "OperationFinished");
        }
        if (active is not null && active.TournamentId != tournament.Id)
            throw new TournamentOperationRejectedException("AnotherTournamentActive", "Another tournament is active. Complete or stop it first.");
        if (active is not null && active.OwnerUserId != user.Id)
            throw new TournamentOperationRejectedException("NotOwned", "Another operator owns the active run.");
        if (active is null && command.Action is not ("start" or "warmup"))
            throw new TournamentOperationRejectedException("NoActiveRun", "No active run exists.");
        if (active is not null && (command.Action switch
            {
                "start" => active.Phase is not ("Prepared" or "Warmup"),
                "warmup" => active.Phase != "Prepared",
                "pause" => active.Phase != "Live",
                "finish" => active.Phase is not ("Live" or "Paused"),
                "resume" => active.Phase != "Paused",
                "reset" => active.Phase is not ("Warmup" or "Live" or "Paused"),
                "recover" => active.Phase != "Interrupted",
                _ => false
            }))
            throw new TournamentOperationRejectedException("OperationUnavailableInPhase", "Operation is unavailable in the current phase.");
        return await agents.ExecuteAsync(user.Id, new(tournament.Id, tournament.Version, command.Action), token);
    }
}
