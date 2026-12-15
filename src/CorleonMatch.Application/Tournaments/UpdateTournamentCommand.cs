namespace CorleonMatch.Application.Tournaments;
public sealed record UpdateTournamentCommand(Guid Id, Guid ExpectedVersion, CreateTournamentCommand Configuration);
