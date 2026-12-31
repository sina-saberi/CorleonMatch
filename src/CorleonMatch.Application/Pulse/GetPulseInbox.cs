using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Pulse.Models;

namespace CorleonMatch.Application.Pulse;

public sealed record GetPulseInbox;
public static class GetPulseInboxHandler
{
    public static async Task<PulseInbox> Handle(GetPulseInbox query, IAuthenticationService authentication, IPulseQueries queries, CancellationToken token) =>
        await queries.InboxAsync((await PulseAuthorization.RequireAsync(authentication)).Id, token);
}
