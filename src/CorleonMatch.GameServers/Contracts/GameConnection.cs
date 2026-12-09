using System.Net;
using System.Net.Sockets;

namespace CorleonMatch.GameServers.Contracts;

public sealed class GameConnection
{
    public GameConnection(string address, int port, string password)
    {
        if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.Broadcast) || ip.GetAddressBytes()[0] >= 224)
            throw new ArgumentException("A valid IPv4 game server address is required.", nameof(address));
        if (port is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        ArgumentNullException.ThrowIfNull(password);
        if (password.Length > 128 || password.Any(c => !char.IsAsciiLetterOrDigit(c))) throw new ArgumentException("Invalid game connection credential.", nameof(password));
        Address = ip.ToString();
        Port = port;
        Password = password;
    }
    public string Address { get; }
    public int Port { get; }
    public string Password { get; }
    public string Endpoint => $"{Address}:{Port}";
    public override string ToString() => Endpoint;
}