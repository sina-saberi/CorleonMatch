using CorleonMatch.Application.Agent.Models;

namespace CorleonMatch.Application.Agent.Interfaces;

public interface IAgentServerRegistry
{
    bool Renew(Guid tournamentId, Guid version, string ownerId, Guid instanceId, AgentServerConnection connection, IReadOnlyList<string> observedGameIds);
    void Remove(Guid tournamentId, string ownerId, Guid instanceId);
    AgentServerSnapshot? Get(Guid tournamentId, Guid version);
}