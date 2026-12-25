namespace CorleonMatch.Application.Matches.Processing;

/// <summary>Recorded enemy damage events, grouped without inferring bullets or shot accuracy.</summary>
public sealed record BodyHitEvidence(Guid AttackerMatchPlayerId, Guid VictimMatchPlayerId,
    int RoundSequence, string Weapon, string Region, int Hits, int? EffectiveEnemyDamage);

/// <summary>Revision-scoped body evidence. Null on older revisions means not recorded.</summary>
public sealed record BodyHitCoverage(string HitStatus, string DamageStatus, IReadOnlyList<BodyHitEvidence> Hits);

/// <summary>Stable body-region identifiers, including observations outside the silhouette.</summary>
public static class BodyRegions
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
        { "Head", "Chest", "Stomach", "LeftArm", "RightArm", "LeftLeg", "RightLeg", "Generic", "Unknown", "Unsupported" });

    /// <summary>Maps native labels and engine IDs; absent fields remain absent evidence.</summary>
    public static string? Map(string? hitgroup) => hitgroup?.Trim().ToLowerInvariant() switch
    {
        null or "" => null,
        "1" or "head" => "Head", "2" or "chest" => "Chest", "3" or "stomach" => "Stomach",
        "4" or "left arm" => "LeftArm", "5" or "right arm" => "RightArm",
        "6" or "left leg" => "LeftLeg", "7" or "right leg" => "RightLeg",
        "0" or "generic" => "Generic", "-1" or "unknown" => "Unknown", _ => "Unsupported"
    };
}
