namespace CorleonMatch.Realtime.Contracts.Models;

public sealed record AgentTournamentSummary(Guid Id, Guid Version, string Name, string Status,
    DateOnly ScheduledDate, TimeOnly ScheduledTime, bool CanManage, bool CanJoin, string? AssignedTeam, string Kind = "Tournament");
public sealed record AgentMap(Guid Id, string Name, int Order, bool WarmupEnabled, string? WarmupMapName = null);
public sealed record AgentRosterMember(string UserId, string Team, string? GameId, string DisplayName, bool IsBot = false);
public sealed record AgentMatchSettings(int Rounds, int SwitchAfter, int RoundTime, int BuyTime,
    int FreezeTime, int BombTime, int StartMoney, bool FriendlyFire, bool RecordSourceTv, int? DeathmatchMinutes = null, bool RandomSpawns = true, bool FreeForAll = true);
public sealed record AgentWarmupSettings(bool Enabled, bool BeforeEveryMap, bool FriendlyFire,
    string Mode, bool InstantRespawn, bool UnlimitedMoney, bool RandomWeapons);
public sealed record TournamentParticipantView(string UserId, string DisplayName, bool IsBot, string Status);
public sealed record AgentTournamentDetail(AgentTournamentSummary Tournament, int Capacity,
    AgentMatchSettings Configuration, AgentWarmupSettings Warmup, IReadOnlyList<AgentMap> Maps,
    IReadOnlyList<string> WarmupWeapons, IReadOnlyList<string> RestrictedWeapons,
    IReadOnlyList<AgentRosterMember> Roster, string? ServerEndpoint, string Description, string HostUserId, bool IsArchived, int ParticipantCount, int ReadyCount,
    string MyParticipationStatus, IReadOnlyList<TournamentParticipantView> Participants, TournamentRunState? Run = null);
