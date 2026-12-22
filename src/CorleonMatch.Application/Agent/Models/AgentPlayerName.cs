namespace CorleonMatch.Application.Agent.Models;

public sealed record AgentPlayerName(string UserId, string DisplayName, bool IsBot = false, string? UserName = null);
