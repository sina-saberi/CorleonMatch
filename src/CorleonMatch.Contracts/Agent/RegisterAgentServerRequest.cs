namespace CorleonMatch.Contracts.Agent;

public sealed class RegisterAgentServerRequest
{
    public Guid Version { get; init; }
    public Guid InstanceId { get; init; }
    public string Address { get; init; } = "";
    public int Port { get; init; }
    public string Password { get; init; } = "";
    public string[]? ObservedGameIds { get; init; }
    public Dictionary<string, int>? ObservedSides { get; init; }
}