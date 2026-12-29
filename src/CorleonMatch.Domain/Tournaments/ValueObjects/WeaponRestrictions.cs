namespace CorleonMatch.Domain.Tournaments.ValueObjects;

public sealed class WeaponRestrictions
{
    private static readonly HashSet<string> KnownWeapons = new(StringComparer.Ordinal)
    {
        "glock", "usp", "p228", "deagle", "elite", "fiveseven", "ak47", "m4a1", "galil",
        "famas", "aug", "sg552", "awp", "scout", "g3sg1", "sg550", "mac10", "tmp",
        "mp5navy", "ump45", "p90", "m3", "xm1014", "m249"
    };

    public static IReadOnlyList<string> DefaultWarmupWeapons { get; } =
        Array.AsReadOnly(new[] { "glock", "usp", "p228", "deagle", "elite", "fiveseven" });
    public static IReadOnlyList<string> DefaultRestrictedWeapons { get; } =
        Array.AsReadOnly(new[] { "g3sg1", "sg550" });

    public static string[] Validate(IEnumerable<string> weapons)
    {
        ArgumentNullException.ThrowIfNull(weapons);
        var values = weapons.ToArray();
        if (values.Any(x => !KnownWeapons.Contains(x)) || values.Distinct(StringComparer.Ordinal).Count() != values.Length)
            throw new ArgumentException("Weapon identifiers must be valid and unique.", nameof(weapons));
        return values;
    }
}
