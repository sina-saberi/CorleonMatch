using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Models;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class AgentPlayerNames(ApplicationDbContext context) : IAgentPlayerNames
{
    public async Task<IReadOnlyList<AgentPlayerName>> GetAsync(string[] userIds, CancellationToken cancellationToken) =>
        await context.Set<CorleonMatch.Domain.Players.Player>().AsNoTracking().Where(u => userIds.Contains(u.Id))
            .Select(u => new AgentPlayerName(u.Id, u.DisplayName, u.IsBot))
            .ToListAsync(cancellationToken);
}
