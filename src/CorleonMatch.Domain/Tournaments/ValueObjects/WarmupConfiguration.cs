using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Domain.Tournaments.ValueObjects;

public sealed record WarmupConfiguration
{
    private WarmupConfiguration() { }

    public WarmupConfiguration(bool enabled = true, bool beforeEveryMap = true, bool friendlyFire = false)
    {
        Enabled = enabled; BeforeEveryMap = beforeEveryMap; FriendlyFire = friendlyFire;
    }

    public bool Enabled { get; private init; }
    public bool BeforeEveryMap { get; private init; }
    public bool FriendlyFire { get; private init; }
    public WarmupMode Mode => WarmupMode.Deathmatch;
    public bool InstantRespawn => true;
    public bool UnlimitedMoney => true;
    public bool RandomWeapons => true;
}
