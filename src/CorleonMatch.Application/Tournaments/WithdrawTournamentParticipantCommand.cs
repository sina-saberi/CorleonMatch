namespace CorleonMatch.Application.Tournaments;

public sealed record WithdrawTournamentParticipantCommand(Guid Id, Guid ExpectedVersion, string UserId);
