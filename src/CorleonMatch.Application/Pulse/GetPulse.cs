using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Pulse.Models;

namespace CorleonMatch.Application.Pulse;

public sealed record GetPulse(Guid Id, bool Administration = false);
public static class GetPulseHandler
{
    public static async Task<PulseView> Handle(GetPulse query, IAuthenticationService authentication, IPulseQueries queries, CancellationToken token) =>
        await queries.DetailAsync(query.Id, (await PulseAuthorization.RequireAsync(authentication, query.Administration)).Id, query.Administration, token);
}
