using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.CasualMatches;

public sealed record CreateCasualMatchCommand(string Name, string Map, SessionKind Kind,
    string Description, int Capacity, string[] RestrictedWeapons, bool FriendlyFire,
    int Rounds = 16, int SwitchAfter = 8, int RoundTime = 180, int BuyTime = 30,
    int FreezeTime = 5, int BombTime = 35, int StartMoney = 800, int DeathmatchMinutes = 5, bool RandomSpawns = true, bool FreeForAll = true);
