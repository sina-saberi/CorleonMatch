using CorleonMatch.Application.Agent.Models;

namespace CorleonMatch.Application.Agent.Interfaces;

public interface IAgentPlayerNames
{
    Task<IReadOnlyList<AgentPlayerName>> GetAsync(string[] userIds, CancellationToken cancellationToken);
}
