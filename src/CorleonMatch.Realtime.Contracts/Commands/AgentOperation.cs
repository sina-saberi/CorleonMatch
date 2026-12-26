namespace CorleonMatch.Realtime.Contracts.Commands;

public sealed record AgentOperation(Guid TournamentId, Guid ExpectedVersion, string Action, string? PlayerId = null);
public sealed record AgentOperationReceipt(bool Succeeded, string Code, string? Message = null);

public sealed record AgentOperationControls(string? StartAction, bool CanStart, bool CanPause,
    bool CanResume, bool CanJoin, bool CanRecover, bool CanReset = false, bool CanFinish = false);
