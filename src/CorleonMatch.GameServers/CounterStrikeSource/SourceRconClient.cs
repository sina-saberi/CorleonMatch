using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CorleonMatch.GameServers.CounterStrikeSource;

// Source RCON over TCP; each operation has its own authenticated local connection.
internal static class SourceRconClient
{
    internal static async Task<string> ExecuteAsync(int port, string password, string command, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        var token = timeout.Token;
        using var client = new TcpClient(AddressFamily.InterNetwork);
        await client.ConnectAsync(IPAddress.Loopback, port, token);
        using var stream = client.GetStream();
        await WriteAsync(stream, 1, 3, password, token);
        var authenticated = false;
        for (var i = 0; i < 4; i++)
        {
            var response = await ReadAsync(stream, token);
            if (response.Id == -1) throw new InvalidOperationException("RCON authentication rejected.");
            if (response.Type == 2 && response.Id == 1) { authenticated = true; break; }
        }
        if (!authenticated) throw new IOException("RCON authentication response missing.");
        await WriteAsync(stream, 2, 2, command, token);
        var result = await ReadAsync(stream, token);
        if (result.Id != 2 || result.Type != 0) throw new IOException("Unexpected RCON response.");
        // Current callers use small responses (status with at most 32 players, or quit).
        return result.Body;
    }

    private static async Task WriteAsync(NetworkStream stream, int id, int type, string body, CancellationToken token)
    {
        if (body.Contains('\0')) throw new ArgumentException("Invalid RCON body.");
        var payload = Encoding.UTF8.GetBytes(body);
        if (payload.Length > 4086) throw new ArgumentException("RCON request too large.");
        var bytes = new byte[payload.Length + 14];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, bytes.Length - 4);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), id);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), type);
        payload.CopyTo(bytes, 12);
        await stream.WriteAsync(bytes, token);
    }

    private static async Task<(int Id, int Type, string Body)> ReadAsync(NetworkStream stream, CancellationToken token)
    {
        var header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is < 10 or > 4096) throw new IOException("Invalid RCON packet length.");
        var bytes = new byte[length];
        await stream.ReadExactlyAsync(bytes, token);
        if (bytes[^1] != 0 || bytes[^2] != 0) throw new IOException("Invalid RCON packet terminator.");
        return (
            BinaryPrimitives.ReadInt32LittleEndian(bytes),
            BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4)),
            Encoding.UTF8.GetString(bytes, 8, length - 10)
        );
    }
}
