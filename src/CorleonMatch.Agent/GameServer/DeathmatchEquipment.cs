namespace CorleonMatch.Agent.GameServer;

internal static class DeathmatchEquipment
{
    private static readonly string[] Secondary = ["glock", "usp", "p228", "deagle", "elite", "fiveseven"];
    private static readonly string[] Primary =
    [
        "ak47", "m4a1", "galil", "famas", "aug", "sg552", "awp", "scout", "g3sg1", "sg550",
        "mac10", "tmp", "mp5navy", "ump45", "p90", "m3", "xm1014", "m249"
    ];

    internal static string[] AllowedFirearms(IReadOnlyCollection<string>? allowed, IReadOnlyCollection<string> restricted)
    {
        var catalog = Primary.Concat(Secondary);
        return (allowed is null ? catalog : catalog.Intersect(allowed)).Except(restricted).ToArray();
    }
}
