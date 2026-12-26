using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.CasualMatches;

public sealed record GetCasualMatchesQuery;
public sealed record CasualMatchItem(Guid Id, string Name, SessionKind Kind, string Map, string Status);
