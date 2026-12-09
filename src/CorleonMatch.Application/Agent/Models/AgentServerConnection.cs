namespace CorleonMatch.Application.Agent.Models;

public sealed class AgentServerConnection(string address, int port, string password)
{
    public string Address { get; } = address;
    public int Port { get; } = port;
    public string Password { get; } = password;
}