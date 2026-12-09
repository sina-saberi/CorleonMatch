using System.Diagnostics;
using CorleonMatch.GameServers.Contracts;

namespace CorleonMatch.GameServers.CounterStrikeSource;

public sealed class CounterStrikeSourceClient : IGameClient
{
    private static readonly string[] ProcessNames = ["cstrike", "cstrike_win64", "hl2", "hl2_win64", "Counter-Strike_Source"];
    private static readonly object LaunchGate = new();

    public ClientLaunchResult LaunchAndJoin(string installationPath, GameConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var root = ServerStartupValidation.ValidateInstallation(installationPath,
            CounterStrikeSourceInstallation.Normalize, CounterStrikeSourceInstallation.IsValid);
        lock (LaunchGate)
        {
            foreach (var name in ProcessNames)
            {
                var processes = Process.GetProcessesByName(name);
                try { if (processes.Length > 0) return ClientLaunchResult.AlreadyRunning; }
                finally { foreach (var existingProcess in processes) existingProcess.Dispose(); }
            }
            var executable = new[] { "cstrike_win64.exe", "cstrike.exe" }
                .Select(name => Path.Combine(root, name)).FirstOrDefault(File.Exists)
                ?? throw new InvalidOperationException("No supported Counter-Strike: Source client executable found.");
            var start = new ProcessStartInfo(executable) { WorkingDirectory = root, UseShellExecute = false };
            foreach (var arg in new[] { "-game", "cstrike", "+password", connection.Password, "+connect", connection.Endpoint })
                start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Game client could not be launched.");
            return ClientLaunchResult.LaunchRequested;
        }
    }
}