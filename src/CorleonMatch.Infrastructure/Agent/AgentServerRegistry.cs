using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Models;

namespace CorleonMatch.Infrastructure.Agent;

// A live registration is intentionally lost when the single backend process restarts.
public sealed class AgentServerRegistry : IAgentServerRegistry
{
    private sealed record Registration(Guid Version, string Owner, Guid Instance, AgentServerConnection Connection, IReadOnlyList<string> ObservedGameIds, IReadOnlyDictionary<string, int>? ObservedSides, long ObservedUntil, long ExpiresAt);
    private readonly Dictionary<Guid, Registration> _entries = [];
    private readonly object _gate = new();

    public bool Renew(Guid tournamentId, Guid version, string ownerId, Guid instanceId, AgentServerConnection connection, IReadOnlyList<string> observedGameIds, IReadOnlyDictionary<string, int>? observedSides)
    {
        lock (_gate)
        {
            var now = Environment.TickCount64;
            foreach (var id in _entries.Where(x => x.Value.ExpiresAt <= now).Select(x => x.Key).ToArray()) _entries.Remove(id);
            if (_entries.TryGetValue(tournamentId, out var current) && (current.Owner != ownerId || current.Instance != instanceId)) return false;
            if (!_entries.ContainsKey(tournamentId) && _entries.Count >= 1024) return false;
            _entries[tournamentId] = new(version, ownerId, instanceId, connection, observedGameIds.ToArray(), observedSides is null ? null : new Dictionary<string, int>(observedSides, StringComparer.Ordinal), now + 45_000, now + 90_000);
            return true;
        }
    }

    public void Remove(Guid tournamentId, string ownerId, Guid instanceId)
    {
        lock (_gate) if (_entries.TryGetValue(tournamentId, out var current) && current.Owner == ownerId && current.Instance == instanceId) _entries.Remove(tournamentId);
    }

    public AgentServerSnapshot? Get(Guid tournamentId, Guid version)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(tournamentId, out var current)) return null;
            if (current.ExpiresAt <= Environment.TickCount64) { _entries.Remove(tournamentId); return null; }
            return current.Version == version
                ? new(current.Connection, current.ObservedUntil > Environment.TickCount64 ? current.ObservedGameIds : [], current.ObservedUntil > Environment.TickCount64 ? current.ObservedSides : null)
                : null;
        }
    }
}