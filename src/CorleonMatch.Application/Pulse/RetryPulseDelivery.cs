using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Pulse.Entities;

namespace CorleonMatch.Application.Pulse;

public sealed record RetryPulseDelivery(Guid Id, bool ConfirmUncertain);
public static class RetryPulseDeliveryHandler
{
    public static async Task<Guid> Handle(RetryPulseDelivery command, IAuthenticationService authentication, IRepository<PulsePost> posts,
        IRepository<PulseDelivery> deliveries, IRepository<AuditLog> audit, IUnitOfWork work, CancellationToken token)
    {
        var actor = await PulseAuthorization.RequireAsync(authentication, true);
        var post = await posts.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        if (!post.Telegram || post.Status is not ("live" or "closed")) throw new InvalidOperationException("Content is not published to Telegram.");
        var ids = await deliveries.ListAsync(d => d.PulseId == post.Id && (d.Status == "failed" || d.Status == "uncertain"), d => d.Id, q => q.OrderBy(d => d.Id), 0, 100, token);
        if (ids.Count == 0) throw new InvalidOperationException("No retryable Telegram deliveries remain.");
        var now = DateTime.UtcNow;
        foreach (var id in ids)
        {
            var delivery = (await deliveries.FindAsync([id], token))!;
            if (!delivery.MessageId.HasValue && post.TelegramDeliveryExpired(now))
                throw new InvalidOperationException("The 24-hour Telegram publication window has expired.");
            delivery.Retry(command.ConfirmUncertain, now);
        }
        audit.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Updated, AuditResource.Pulse, post.Id.ToString(), post.Title));
        await work.SaveChangesAsync(token); return post.Id;
    }
}
