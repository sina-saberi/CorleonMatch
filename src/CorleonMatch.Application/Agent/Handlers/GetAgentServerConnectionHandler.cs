using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Handlers;

public static class GetAgentServerConnectionHandler
{
    public static async Task<AgentServerConnection?> Handle(GetAgentServerConnectionQuery query, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IAgentServerRegistry registry, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return null;
        var t = await tournaments.FindAsync([query.TournamentId], token);
        if (t is null || t.IsArchived || t.Status is not (TournamentStatus.Upcoming or TournamentStatus.Ongoing)) return null;
        var summary = AgentTournamentProjection.Summary(t, user);
        if (summary.AssignedTeam is not ("Alpha" or "Bravo")) return null;
        return registry.Get(t.Id, t.Version)?.Connection;
    }
}