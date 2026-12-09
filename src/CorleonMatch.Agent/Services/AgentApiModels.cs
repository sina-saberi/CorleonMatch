namespace CorleonMatch.Agent.Services;

public sealed record AgentGameIdentity(string? GameId);
public sealed record AgentTournamentSummary(Guid Id, Guid Version, string Name, string Status,
    DateOnly ScheduledDate, TimeOnly ScheduledTime, bool CanManage, bool CanJoin, string? AssignedTeam);
public sealed record AgentMap(Guid Id, string Name, int Order, bool WarmupEnabled);
public sealed record AgentRosterMember(string UserId, string Team, string? GameId, string DisplayName, bool ConnectionObserved = false, int? ObservedSide = null, int? ExpectedSide = null);
public sealed record AgentMatchSettings(int Rounds, int SwitchAfter, int RoundTime, int BuyTime,
    int FreezeTime, int BombTime, int StartMoney, bool FriendlyFire, bool RecordSourceTv);
public sealed record AgentWarmupSettings(bool Enabled, bool BeforeEveryMap, bool FriendlyFire,
    string Mode, bool InstantRespawn, bool UnlimitedMoney, bool RandomWeapons);
public sealed record AgentTournamentDetail(AgentTournamentSummary Tournament, int Capacity,
    AgentMatchSettings Configuration, AgentWarmupSettings Warmup, IReadOnlyList<AgentMap> Maps,
    IReadOnlyList<string> WarmupWeapons, IReadOnlyList<string> RestrictedWeapons,
    IReadOnlyList<AgentRosterMember> Roster, string? ServerEndpoint, bool ServerRegistered = false);
