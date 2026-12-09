namespace CorleonMatch.Application.Agent.Models;

public sealed record AgentServerSnapshot(AgentServerConnection Connection, IReadOnlyList<string> ObservedGameIds, IReadOnlyDictionary<string, int>? ObservedSides);