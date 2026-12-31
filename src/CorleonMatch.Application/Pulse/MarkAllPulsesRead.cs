using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Pulse.Models;
using CorleonMatch.Domain.Pulse.Entities;

namespace CorleonMatch.Application.Pulse;

public sealed record MarkAllPulsesRead;

public static class MarkAllPulsesReadHandler
{
    public static async Task<int> Handle(MarkAllPulsesRead command, IAuthenticationService authentication, IPulseQueries queries,
        IRepository<PulseUserState> states, IUnitOfWork work, CancellationToken token)
    {
        var actor = await PulseAuthorization.RequireAsync(authentication);
        var now = DateTime.UtcNow;
        const int batchSize = 100;
        var count = 0;
        while (true)
        {
            var ids = await queries.UnreadIdsAsync(actor.Id, now, count, batchSize, token);
            foreach (var id in ids)
            {
                var state = await states.FindAsync([id, actor.Id], token);
                if (state is null) { state = PulseUserState.Create(id, actor.Id); states.Add(state); }
                state.Observe(false, now);
            }
            count += ids.Count;
            if (ids.Count < batchSize) break;
        }
        // Keep all read-state changes in one transaction; subsequent publications stay unread.
        await work.SaveChangesAsync(token);
        return count;
    }
}
