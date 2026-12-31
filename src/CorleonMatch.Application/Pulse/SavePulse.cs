using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Pulse.Models;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Pulse.Entities;

namespace CorleonMatch.Application.Pulse;

public sealed record SavePulse(Guid? Id, PulseEditor Editor);
public static class SavePulseHandler
{
    public static async Task<Guid> Handle(SavePulse command, IAuthenticationService authentication, IRepository<PulsePost> posts,
        IRepository<AuditLog> audit, IUnitOfWork work, CancellationToken token)
    {
        var actor = await PulseAuthorization.RequireAsync(authentication, true);
        var input = command.Editor;
        var content = PulseContent.Parse(input.SummaryJson);
        var now = DateTime.UtcNow;
        PulsePost post;
        if (command.Id is Guid id)
        {
            post = await posts.FindAsync([id], token) ?? throw new KeyNotFoundException();
            post.RequireVersion(input.Version ?? Guid.Empty);
            post.Edit(input.Type, input.Title, content.Json, content.Text, input.Website, input.Telegram, input.AutoOpen,
                input.AllowVoteChanges, input.Answers, input.ClosingDate, input.ClosingTime, now);
        }
        else
        {
            post = PulsePost.Draft(actor.Id, input.Type, input.Title, content.Json, content.Text, input.Website, input.Telegram,
                input.AutoOpen, input.AllowVoteChanges, input.Answers, input.ClosingDate, input.ClosingTime, now);
            posts.Add(post);
        }
        audit.Add(AuditLog.Record(actor.Id, actor.Name, command.Id.HasValue ? AuditAction.Updated : AuditAction.Created,
            AuditResource.Pulse, post.Id.ToString(), post.Title));
        await work.SaveChangesAsync(token);
        return post.Id;
    }
}
