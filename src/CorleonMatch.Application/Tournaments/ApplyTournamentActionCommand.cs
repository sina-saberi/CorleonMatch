namespace CorleonMatch.Application.Tournaments;
public sealed record ApplyTournamentActionCommand(Guid Id, Guid ExpectedVersion, string Action);
