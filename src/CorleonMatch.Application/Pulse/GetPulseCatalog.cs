using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Pulse.Models;

namespace CorleonMatch.Application.Pulse;

public sealed record GetPulseCatalog(bool Administration, string? Search = null, string? Type = null, string? Status = null, bool Oldest = false, int Page = 0, int PageSize = 8);
public static class GetPulseCatalogHandler
{
    public static async Task<PulseCatalog> Handle(GetPulseCatalog query, IAuthenticationService authentication, IPulseQueries queries, CancellationToken token)
    {
        var actor = await PulseAuthorization.RequireAsync(authentication, query.Administration);
        if (query.Page < 0 || query.PageSize is < 1 or > 50 || query.Search?.Length > 180) throw new ArgumentException("Invalid pagination or search.");
        return await queries.CatalogAsync(actor.Id, query.Administration, query.Search, query.Type, query.Status, query.Oldest, query.Page, query.PageSize, token);
    }
}
