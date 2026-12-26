namespace CorleonMatch.Application.CasualMatches;

public sealed record SetCasualMatchRosterCommand(Guid Id, Guid ExpectedVersion, string[] Alpha, string[] Bravo);
