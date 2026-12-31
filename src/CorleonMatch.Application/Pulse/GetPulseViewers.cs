using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Pulse.Models;

namespace CorleonMatch.Application.Pulse;

public sealed record GetPulseViewers(Guid Id, int Page = 0, int PageSize = 10);

public static class GetPulseViewersHandler
{
    public static async Task<PulseViewerPage> Handle(GetPulseViewers query, IAuthenticationService authentication, IPulseQueries queries, CancellationToken token)
    {
        await PulseAuthorization.RequireAsync(authentication, true);
        if (query.Page < 0 || query.PageSize is < 1 or > 50) throw new ArgumentException("Invalid viewer pagination.");
        return await queries.ViewersAsync(query.Id, query.Page, query.PageSize, token);
    }
}
