using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Application.CasualMatches;

public sealed record GetCasualMatchQuery(Guid Id);
public sealed record CasualMatchDetail(Guid Id, Guid Version, string Name, SessionKind Kind, string Map,
    string Status, string? Phase, bool CanManage, string? Endpoint, int? Alpha, int? Bravo,
    IReadOnlyList<CasualMatchPlayer> Players, int Capacity, IReadOnlyList<string> RestrictedWeapons, string Description, int? DeathmatchMinutes,
    AgentMatchSettings Configuration, bool Archived, bool CanEditConfiguration);
public sealed record CasualMatchPlayer(string UserId, string Name, bool IsBot, string Team, int? Kills, int? Deaths);
