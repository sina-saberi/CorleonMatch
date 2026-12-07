using System.Text.Json;
using CorleonMatch.Domain.Audit.Enums;

namespace CorleonMatch.Domain.Audit.Entities;

public sealed class AuditLog
{
    private AuditLog() { }

    public Guid Id { get; private set; }
    public string ActorUserId { get; private set; } = null!;
    public string ActorName { get; private set; } = null!;
    public AuditAction Action { get; private set; }
    public AuditResource Resource { get; private set; }
    public string TargetId { get; private set; } = null!;
    public string TargetName { get; private set; } = null!;
    public DateOnly CreatedDate { get; private set; }
    public TimeOnly CreatedTime { get; private set; }
    public string? BeforeJson { get; private set; }
    public string? AfterJson { get; private set; }

    // The caller must explicitly project safe, allowlisted fields.
    // Never pass serialized Identity entities, credentials or raw request bodies.
    public static AuditLog Record(string actorUserId, string actorName, AuditAction action,
        AuditResource resource, string targetId, string targetName,
        string? safeBeforeJson = null, string? safeAfterJson = null)
    {
        ValidateText(actorUserId, 450, nameof(actorUserId));
        ValidateText(actorName, 256, nameof(actorName));
        ValidateText(targetId, 450, nameof(targetId));
        ValidateText(targetName, 256, nameof(targetName));
        if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action));
        if (!Enum.IsDefined(resource)) throw new ArgumentOutOfRangeException(nameof(resource));
        ValidateSnapshot(safeBeforeJson);
        ValidateSnapshot(safeAfterJson);
        var now = DateTime.UtcNow;
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId, ActorName = actorName,
            Action = action, Resource = resource,
            TargetId = targetId, TargetName = targetName,
            CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now),
            BeforeJson = safeBeforeJson, AfterJson = safeAfterJson
        };
    }

    private static void ValidateText(string value, int maxLength, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
        if (value.Length > maxLength) throw new ArgumentException("Value exceeds the maximum length.", parameter);
    }

    private static void ValidateSnapshot(string? value)
    {
        if (value is null) return;
        if (value.Length > 32768) throw new ArgumentException("Audit snapshot is too large.");
        using var document = JsonDocument.Parse(value);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Audit snapshots must be JSON objects.");
    }
}
