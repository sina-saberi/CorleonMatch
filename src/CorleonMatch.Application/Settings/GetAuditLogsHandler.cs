using System.Linq.Expressions;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Settings;

// Kept as a subquery so filtering applies to both the count and the requested page.
public interface IArchivedSessionIds
{
    IQueryable<string> Query { get; }
}

public static class GetAuditLogsHandler
{
    public static async Task<AuditLogPage> Handle(GetAuditLogsQuery query, IAuthenticationService authentication,
        IRepository<AuditLog> logs, IArchivedSessionIds archive, CancellationToken token)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!actor.HasPermission(Permissions.Administration.ViewAuditLogs)) throw new UnauthorizedAccessException();
        if (query.Page < 0 || query.Page > 100_000 || query.PageSize is < 1 or > 100 ||
            query.Search?.Length > 256 || query.Sort is not ("timestamp" or "actor" or "action" or "resource") ||
            (query.FromDate is null && query.FromTime is not null) || (query.BeforeDate is null && query.BeforeTime is not null))
            throw new ArgumentException("Invalid audit filters.");
        var action = Parse<AuditAction>(query.Action);
        var resource = Parse<AuditResource>(query.Resource);
        var search = query.Search?.Trim().ToLowerInvariant() ?? "";
        var fromTime = query.FromTime ?? TimeOnly.MinValue;
        var beforeTime = query.BeforeTime ?? TimeOnly.MinValue;
        var administrator = actor.Roles.Contains(SystemRoles.Administrator);
        var archivedIds = archive.Query;
        Expression<Func<AuditLog, bool>> filter = row =>
            (administrator || row.Resource != AuditResource.Tournament || !archivedIds.Contains(row.TargetId)) &&
            (action == null || row.Action == action) && (resource == null || row.Resource == resource) &&
            (search == "" || row.ActorName.ToLower().Contains(search) || row.TargetName.ToLower().Contains(search)) &&
            (query.FromDate == null || row.CreatedDate > query.FromDate || (row.CreatedDate == query.FromDate && row.CreatedTime >= fromTime)) &&
            (query.BeforeDate == null || row.CreatedDate < query.BeforeDate || (row.CreatedDate == query.BeforeDate && row.CreatedTime < beforeTime));
        IOrderedQueryable<AuditLog> Order(IQueryable<AuditLog> rows) => (query.Sort, query.Ascending) switch
        {
            ("actor", true) => rows.OrderBy(x => x.ActorName).ThenBy(x => x.Id),
            ("actor", false) => rows.OrderByDescending(x => x.ActorName).ThenBy(x => x.Id),
            ("action", true) => rows.OrderBy(x => x.Action).ThenBy(x => x.Id),
            ("action", false) => rows.OrderByDescending(x => x.Action).ThenBy(x => x.Id),
            ("resource", true) => rows.OrderBy(x => x.Resource).ThenBy(x => x.TargetName).ThenBy(x => x.Id),
            ("resource", false) => rows.OrderByDescending(x => x.Resource).ThenByDescending(x => x.TargetName).ThenBy(x => x.Id),
            (_, true) => rows.OrderBy(x => x.CreatedDate).ThenBy(x => x.CreatedTime).ThenBy(x => x.Id),
            _ => rows.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenByDescending(x => x.Id)
        };
        var total = await logs.CountAsync(filter, token);
        var entries = await logs.ListAsync(filter, row => row, Order, query.Page * query.PageSize, query.PageSize, token);
        return new(entries.Select(row => new AuditLogEntry(row.Id, row.ActorName, row.Action.ToString().ToLowerInvariant(),
            row.Resource.ToString().ToLowerInvariant(), row.TargetName, row.CreatedDate, row.CreatedTime,
            row.BeforeJson, row.AfterJson)).ToArray(), total);
    }

    private static T? Parse<T>(string? value) where T : struct, Enum =>
        string.IsNullOrEmpty(value) ? null : Enum.TryParse<T>(value, true, out var item) && Enum.IsDefined(item)
            ? item : throw new ArgumentException("Invalid audit filter.");
}
