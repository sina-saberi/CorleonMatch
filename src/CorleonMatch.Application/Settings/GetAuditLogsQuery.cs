namespace CorleonMatch.Application.Settings;

public sealed record GetAuditLogsQuery(int Page = 0, int PageSize = 10, string? Search = null,
    string? Action = null, string? Resource = null, DateOnly? FromDate = null, TimeOnly? FromTime = null,
    DateOnly? BeforeDate = null, TimeOnly? BeforeTime = null, string Sort = "timestamp", bool Ascending = false);

public sealed record AuditLogEntry(Guid Id, string Actor, string Action, string Resource, string Target,
    DateOnly CreatedDate, TimeOnly CreatedTime, string? Before, string? After);

public sealed record AuditLogPage(IReadOnlyList<AuditLogEntry> Items, int Total);
