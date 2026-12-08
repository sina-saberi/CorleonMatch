namespace CorleonMatch.Contracts.Agent;

public sealed record LinkGameIdentityRequest(string GameId, string? ExpectedGameId);
