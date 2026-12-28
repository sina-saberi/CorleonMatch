using System.IO;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.Persistence;

namespace CorleonMatch.Agent.GameServer;

/// <summary>Headless installation hook. Exit 2 defers provisioning until a game is selected.</summary>
internal static class ServerDependencyInstaller
{
    internal const string Argument = "--provision-server-dependencies";

    internal static int Run(Action<string> log, Action<string> error, string? selectedInstallation = null)
    {
        try
        {
            var installation = selectedInstallation is null ? GameInstallation.Discover() : GameInstallation.Normalize(selectedInstallation);
            if (installation is null)
            {
                log("Server dependencies bundled; provisioning will run when a valid game installation is selected in Agent settings.");
                return 2;
            }
            if (!GameInstallation.IsValid(installation)) throw new InvalidOperationException("Select a valid Counter-Strike: Source dedicated server installation.");
            var storage = LocalStorage.Check(LocalStorage.Load(), installation);
            if (!storage.IsValid) throw new IOException(storage.Error);
            Task.Run(() => ServerDependencyBundle.EnsureAsync(installation, storage.Path!, log, CancellationToken.None))
                .GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            error("Server dependency provisioning failed; the Agent will retry before server startup. " + failure.Message);
            return 1;
        }
    }
}
