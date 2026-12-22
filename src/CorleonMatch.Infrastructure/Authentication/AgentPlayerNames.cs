using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Models;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class AgentPlayerNames(ApplicationDbContext context) : IAgentPlayerNames
{
    public async Task<IReadOnlyList<AgentPlayerName>> GetAsync(string[] userIds, CancellationToken cancellationToken) =>
        await context.Set<CorleonMatch.Domain.Players.Player>().AsNoTracking().Where(p => userIds.Contains(p.Id))
            .Select(p => new AgentPlayerName(p.Id, p.DisplayName, p.IsBot,
                context.Users.Where(u => u.Id == p.Id).Select(u => u.UserName).FirstOrDefault()))
            .ToListAsync(cancellationToken);
}
