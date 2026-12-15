namespace CorleonMatch.Application.Tournaments;

public sealed record RegisterTournamentBotsCommand(Guid Id, Guid ExpectedVersion, string[] BotIds);
