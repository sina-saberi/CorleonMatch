namespace CorleonMatch.Realtime.Contracts.Commands;

public sealed record AgentOperation(Guid TournamentId, Guid ExpectedVersion, string Action);
public sealed record AgentOperationReceipt(bool Succeeded, string Code);

public sealed record AgentOperationControls(string? StartAction, bool CanStart, bool CanPause,
    bool CanResume, bool CanJoin, bool CanRecover, bool CanReset = false);
