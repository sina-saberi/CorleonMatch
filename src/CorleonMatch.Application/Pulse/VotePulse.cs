using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Pulse.Entities;

namespace CorleonMatch.Application.Pulse;

public sealed record VotePulse(Guid Id, Guid OptionId);
public static class VotePulseHandler
{
    public static async Task<Guid> Handle(VotePulse command, IAuthenticationService authentication, IRepository<PulsePost> posts,
        IRepository<PulseVote> votes, IUnitOfWork work, CancellationToken token) =>
        await ApplyAsync(command, await PulseAuthorization.RequireAsync(authentication), "website", posts, votes, work, token);

    public static async Task<Guid> ApplyAsync(VotePulse command, AuthenticatedUser actor, string channel, IRepository<PulsePost> posts,
        IRepository<PulseVote> votes, IUnitOfWork work, CancellationToken token)
    {
        if (actor.MustChangePassword) throw new UnauthorizedAccessException();
        var post = await posts.FindAsync([command.Id], token) ?? throw new KeyNotFoundException();
        if (!(channel == "website" ? post.Website : channel == "telegram" && post.Telegram) || !post.CanVote(DateTime.UtcNow)) throw new InvalidOperationException("Poll is not accepting votes.");
        if (!post.Options.Any(option => option.Id == command.OptionId)) throw new ArgumentException("Unknown answer.");
        var vote = await votes.FindAsync([post.Id, actor.Id], token);
        if (vote?.OptionId == command.OptionId) return post.Id;
        if (vote is not null && !post.AllowVoteChanges) throw new InvalidOperationException("Vote changes are disabled.");
        if (vote is null) votes.Add(PulseVote.Create(post.Id, actor.Id, command.OptionId, channel, DateTime.UtcNow));
        else vote.Change(command.OptionId);
        // Closing/editing a poll races against this same optimistic concurrency token.
        post.SerializeVote();
        await work.SaveChangesAsync(token); return post.Id;
    }
}
