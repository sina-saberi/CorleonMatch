namespace CorleonMatch.Application.Agent.Commands;

public sealed class RegisterAgentServerCommand(Guid tournamentId, Guid version, Guid instanceId, string address, int port, string password, string[]? observedGameIds, Dictionary<string, int>? observedSides)
{
    public Guid TournamentId { get; } = tournamentId;
    public Guid Version { get; } = version;
    public Guid InstanceId { get; } = instanceId;
    public string Address { get; } = address;
    public int Port { get; } = port;
    public string Password { get; } = password;
    public string[]? ObservedGameIds { get; } = observedGameIds;
    public Dictionary<string, int>? ObservedSides { get; } = observedSides;
}