namespace CorleonMatch.Application.Tournaments;

public sealed record RegisterTournamentPlayersCommand(Guid Id, Guid ExpectedVersion, string[] PlayerIds);
