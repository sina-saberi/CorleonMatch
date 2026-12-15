namespace CorleonMatch.Application.Tournaments;

public sealed record ChangeMyParticipationCommand(Guid Id, Guid ExpectedVersion, string Action);
