namespace CorleonMatch.Domain.Tournaments.ValueObjects;

public sealed record MatchConfiguration
{
    private MatchConfiguration() { }

    public MatchConfiguration(int rounds = 16, int switchAfter = 8, int roundTime = 180,
        int buyTime = 30, int freezeTime = 5, int bombTime = 35, int startMoney = 800,
        bool friendlyFire = true)
    {
        if (rounds is < 2 or > 60 || rounds % 2 != 0) throw new ArgumentOutOfRangeException(nameof(rounds));
        if (switchAfter < 1 || switchAfter >= rounds) throw new ArgumentOutOfRangeException(nameof(switchAfter));
        if (roundTime is < 60 or > 540) throw new ArgumentOutOfRangeException(nameof(roundTime));
        if (buyTime < 0 || buyTime > roundTime) throw new ArgumentOutOfRangeException(nameof(buyTime));
        if (freezeTime is < 0 or > 60) throw new ArgumentOutOfRangeException(nameof(freezeTime));
        if (bombTime is < 10 or > 90) throw new ArgumentOutOfRangeException(nameof(bombTime));
        if (startMoney is < 800 or > 16000) throw new ArgumentOutOfRangeException(nameof(startMoney));
        Rounds = rounds; SwitchAfter = switchAfter; RoundTime = roundTime;
        BuyTime = buyTime; FreezeTime = freezeTime; BombTime = bombTime;
        StartMoney = startMoney; FriendlyFire = friendlyFire;
    }

    public int Rounds { get; private init; }
    public int SwitchAfter { get; private init; }
    public int RoundTime { get; private init; }
    public int BuyTime { get; private init; }
    public int FreezeTime { get; private init; }
    public int BombTime { get; private init; }
    public int StartMoney { get; private init; }
    public bool FriendlyFire { get; private init; }
    public bool RecordSourceTv => true;
}
