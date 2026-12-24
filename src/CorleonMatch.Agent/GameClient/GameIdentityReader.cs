using System.Diagnostics;
using System.IO;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Reads local game identity.</summary>
public static class GameIdentityReader
{
    // The local dedicated server may write remote clients' identities into the same RevEmu log.
    public static bool HasLocalDedicatedServer()
    {
        foreach (var name in new[] { "srcds", "srcds_win64" })
        {
            var processes = Process.GetProcessesByName(name);
            var running = processes.Length > 0;
            foreach (var process in processes) process.Dispose();
            if (running) return true;
        }
        return false;
    }

    // These logs can contain remote clients too. Never select the newest identity
    // from a log containing multiple accounts, even when their timestamps differ.
    public static GameIdentity? Read(string? installation)
    {
        var root = GameInstallation.Normalize(installation);
        if (root is null || !GameInstallation.IsValid(root) || HasLocalDedicatedServer()) return null;
        return GameIdentityLogReader.Read(new[] { "rev-client.log", @"bin\x64\rev-client.log", @"bin\rev-client.log" }
            .Select(relative => Path.Combine(root, relative)));
    }

}
