namespace CorleonMatch.Realtime.Contracts.Commands;

public sealed record AgentOperation(Guid TournamentId, Guid ExpectedVersion, string Action);
public sealed record AgentOperationReceipt(bool Succeeded, string Code);
