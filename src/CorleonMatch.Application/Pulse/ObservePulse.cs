using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Pulse.Entities;

namespace CorleonMatch.Application.Pulse;

public sealed record ObservePulse(Guid Id, bool Dismiss);
public static class ObservePulseHandler
{
    public static async Task<Guid> Handle(ObservePulse command, IAuthenticationService authentication, IRepository<PulsePost> posts,
        IRepository<PulseUserState> states, IUnitOfWork work, CancellationToken token)
    {
        var actor = await PulseAuthorization.RequireAsync(authentication);
        var post = await posts.FindAsync([command.Id], token);
        if (post?.IsVisible(DateTime.UtcNow) != true) throw new KeyNotFoundException();
        var state = await states.FindAsync([post.Id, actor.Id], token);
        if (state is null) { state = PulseUserState.Create(post.Id, actor.Id); states.Add(state); }
        state.Observe(command.Dismiss, DateTime.UtcNow);
        await work.SaveChangesAsync(token); return post.Id;
    }
}
