namespace CorleonMatch.Application.Agent.Models;

public sealed record AgentGameIdentity(string? GameId);
public sealed record AgentGameIdentityResult(string Outcome, string? GameId);
