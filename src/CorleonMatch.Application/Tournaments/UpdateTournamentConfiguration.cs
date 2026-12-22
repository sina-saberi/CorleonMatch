namespace CorleonMatch.Application.Tournaments;
public sealed record UpdateTournamentConfiguration(string HostUserId, string Name, string Description,
    DateOnly ScheduledDate, TimeOnly ScheduledTime, string[] Maps, int Capacity,
    int Rounds, int SwitchAfter, int RoundTime, int BuyTime, int FreezeTime, int BombTime, int StartMoney,
    bool FriendlyFire, bool WarmupEnabled, bool BeforeEveryMap, bool WarmupFriendlyFire,
    string[] WarmupMaps, string[] WarmupWeapons, string[] RestrictedWeapons, string[] Alpha, string[] Bravo);
