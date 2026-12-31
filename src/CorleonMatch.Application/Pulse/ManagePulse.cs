using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Pulse.Entities;

namespace CorleonMatch.Application.Pulse;

public sealed record ManagePulse(Guid Id, Guid Version, string Action, DateOnly? Date = null, TimeOnly? Time = null);
public static class ManagePulseHandler
{
    public static async Task<Guid> Handle(ManagePulse command, IAuthenticationService authentication, IRepository<PulsePost> posts,
        IRepository<AuditLog> audit, IRepository<PulseVote> votes, IUnitOfWork work, CancellationToken token)
    {
        var actor = await PulseAuthorization.RequireAsync(authentication, true);
        var post = await posts.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        post.RequireVersion(command.Version);
        if (command.Action is "delete" or "restore" && await votes.CountAsync(v => v.PulseId == post.Id, token) > 0)
            throw new InvalidOperationException("A poll with votes cannot return to an editable draft or be deleted.");
        if (command.Action == "delete")
        {
            if (post.Status != "draft" || post.SourceKey is not null) throw new InvalidOperationException("Only manual drafts may be deleted.");
            posts.Remove(post);
        }
        else if (command.Action == "publish") post.Publish(command.Date, command.Time, DateTime.UtcNow);
        else post.Transition(command.Action, DateTime.UtcNow);
        audit.Add(AuditLog.Record(actor.Id, actor.Name, command.Action switch { "delete" => AuditAction.Deleted, "archive" => AuditAction.Archived, "restore" => AuditAction.Restored, _ => AuditAction.Updated },
            AuditResource.Pulse, post.Id.ToString(), post.Title, safeAfterJson: System.Text.Json.JsonSerializer.Serialize(new { action = command.Action, status = post.Status })));
        await work.SaveChangesAsync(token); return post.Id;
    }
}
