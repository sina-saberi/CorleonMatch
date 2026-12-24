using System.Runtime.InteropServices;
using System.IO;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.GameServer;

// Select only listeners belonging to the already verified server process. Never probe
// unrelated local services with the tournament's private RCON credential.
/// <summary>Tracks ports associated with owned server processes.</summary>
public static class OwnedServerPorts
{
    public static async Task<(int Port, string Status)?> FindRconAsync(int processId, int requestedPort,
        string password, string? expectedMap, CancellationToken token)
    {
        // Source may move to a nearby free port. Restrict discovery to this process
        // and its requested range; authenticate and confirm status before adopting it.
        foreach (var port in List(processId).Where(p => p >= requestedPort && (long)p <= requestedPort + 8L)
                     .OrderByDescending(p => p == requestedPort).ThenBy(p => p))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var status = await SourceRcon.ExecuteAsync("127.0.0.1", port, password, "status", token);
                var map = Regex.Match(status, @"(?m)^\s*map\s*:\s*([A-Za-z0-9_-]+)(?:\s|$)");
                if (map.Success && (expectedMap is null || string.Equals(map.Groups[1].Value, expectedMap, StringComparison.OrdinalIgnoreCase)))
                    return (port, status);
            }
            catch (Exception e) when (e is SocketException or IOException ||
                e is InvalidOperationException { Message: "RCON authentication rejected." }) { }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        }
        return null;
    }

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern uint GetExtendedTcpTable(IntPtr table, ref int length, bool ordered,
        int family, int tableClass, uint reserved);

    public static int[] List(int processId)
    {
        if (!OperatingSystem.IsWindows()) return [];
        var length = 0;
        var error = GetExtendedTcpTable(IntPtr.Zero, ref length, false, 2, 3, 0);
        if (error != 122 || length is < 4 or > 16 * 1024 * 1024) return [];
        var table = Marshal.AllocHGlobal(length);
        try
        {
            if (GetExtendedTcpTable(table, ref length, false, 2, 3, 0) != 0) return [];
            var count = Marshal.ReadInt32(table);
            if (count < 0 || count > (length - 4) / 24) return [];
            var ports = new HashSet<int>();
            for (var i = 0; i < count; i++)
            {
                var row = IntPtr.Add(table, 4 + i * 24);
                if (Marshal.ReadInt32(row, 20) != processId) continue;
                var networkPort = Marshal.ReadInt32(row, 8);
                var port = ((networkPort & 255) << 8) | ((networkPort >> 8) & 255);
                if (port > 0) ports.Add(port);
            }
            return ports.Order().ToArray();
        }
        finally { Marshal.FreeHGlobal(table); }
    }
}
