using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace CorleonMatch.Agent.Services;

internal static class LanAddress
{
    public static string Resolve()
    {
        var addresses = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork && IsPrivate(a))
            .Distinct().ToArray();
        var configured = Environment.GetEnvironmentVariable("CORLEONMATCH_LAN_ADDRESS");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (IPAddress.TryParse(configured, out var address) && addresses.Contains(address)) return address.ToString();
            throw new InvalidOperationException("Configured LAN address is not assigned to an active network adapter.");
        }
        if (addresses.Length != 1)
            throw new InvalidOperationException("Set CORLEONMATCH_LAN_ADDRESS to the tournament network IPv4 address.");
        return addresses[0].ToString();
    }

    private static bool IsPrivate(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168);
    }
}