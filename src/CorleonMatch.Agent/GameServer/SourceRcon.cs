using System.Buffers.Binary;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace CorleonMatch.Agent.GameServer;

// One connection per command avoids interleaving responses from concurrent callers.
/// <summary>Implements Source remote console communication.</summary>
public static class SourceRcon
{
    public static async Task<string> ExecuteAsync(string host, int port, string password, string command,
        CancellationToken cancellationToken = default)
    {
        if (port is < 1 or > 65535 || string.IsNullOrWhiteSpace(password) ||
            password.Contains('\0') || command.Contains('\0')) throw new ArgumentException("Invalid RCON request.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, timeout.Token);
        await using var stream = client.GetStream();
        await SendAsync(stream, 1, 3, password, timeout.Token);
        var authenticated = false;
        for (var i = 0; i < 3; i++)
        {
            var packet = await ReadAsync(stream, timeout.Token);
            if (packet.Id == -1) throw new InvalidOperationException("RCON authentication rejected.");
            if (packet.Id == 1 && packet.Type == 2) { authenticated = true; break; }
        }
        if (!authenticated) throw new InvalidDataException("Missing RCON authentication response.");
        await SendAsync(stream, 2, 2, command, timeout.Token);
        // On this CS:S build a type-0 probe can overtake command output. An ordered
        // command-stream echo closes the response only when its unique marker arrives.
        var marker = "CORLEON_RCON_END_" + Guid.NewGuid().ToString("N");
        await SendAsync(stream, 3, 2, "echo " + marker, timeout.Token);
        var result = new StringBuilder();
        for (var i = 0; i < 512; i++)
        {
            var packet = await ReadAsync(stream, timeout.Token);
            if (packet.Id is not (2 or 3) || packet.Type != 0) throw new InvalidDataException("Unexpected RCON response.");
            // Some builds redirect queued output into the echo's response ID. Keep
            // all text before the nonce, including a nonce split across fragments.
            result.Append(packet.Body);
            if (result.Length > 1024 * 1024) throw new InvalidDataException("RCON response exceeds limit.");
            var text=result.ToString();
            var end=text.IndexOf(marker,StringComparison.Ordinal);
            if(end>=0)return text[..end];
        }
        throw new InvalidDataException("Too many RCON response packets.");
    }

    private static async Task SendAsync(NetworkStream stream, int id, int type, string body, CancellationToken token)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        if (bytes.Length > 4086) throw new ArgumentException("RCON command exceeds packet limit.");
        var packet = new byte[bytes.Length + 14];
        BinaryPrimitives.WriteInt32LittleEndian(packet, bytes.Length + 10);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4), id);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(8), type);
        bytes.CopyTo(packet, 12);
        await stream.WriteAsync(packet, token);
    }

    private static async Task<(int Id, int Type, string Body)> ReadAsync(NetworkStream stream, CancellationToken token)
    {
        var header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is < 10 or > 4096) throw new InvalidDataException("Invalid RCON packet length.");
        var packet = new byte[length];
        await stream.ReadExactlyAsync(packet, token);
        if (packet[^1] != 0 || packet[^2] != 0) throw new InvalidDataException("Invalid RCON packet terminator.");
        return (BinaryPrimitives.ReadInt32LittleEndian(packet),
            BinaryPrimitives.ReadInt32LittleEndian(packet.AsSpan(4)), Encoding.UTF8.GetString(packet, 8, length - 10));
    }
}
