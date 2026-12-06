namespace CorleonMatch.Application.Authentication;

public sealed record AuthenticatedUser(string Id, string Name, IReadOnlyList<string> Roles);
