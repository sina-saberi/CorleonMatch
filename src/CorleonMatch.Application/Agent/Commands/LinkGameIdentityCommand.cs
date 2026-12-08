namespace CorleonMatch.Application.Agent.Commands;

public sealed record LinkGameIdentityCommand(string GameId, string? ExpectedGameId);
