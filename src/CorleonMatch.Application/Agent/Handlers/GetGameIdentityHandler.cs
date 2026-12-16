using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;

namespace CorleonMatch.Application.Agent.Handlers;

public static class GetGameIdentityHandler
{
    public static async Task<AgentGameIdentity?> Handle(GetGameIdentityQuery query, IAuthenticationService authentication,
        IRepository<ConnectedAccount> accounts, CancellationToken cancellationToken)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return null;
        var ids = await accounts.ListAsync(a => a.UserId == user.Id && a.Provider == ConnectedAccountProvider.LanGame,
            a => a.ExternalId, q => q.OrderBy(a => a.Id), 0, 1, cancellationToken);
        return new(ids.SingleOrDefault());
    }
}
