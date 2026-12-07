namespace CorleonMatch.Application.Authentication.Models;

public sealed record AuthenticatedUser(string Id, string Name, IReadOnlyList<string> Roles);
