namespace CorleonMatch.Realtime.Contracts.Commands;

public sealed record LinkGameIdentityCommand(string GameId, string? ExpectedGameId);
