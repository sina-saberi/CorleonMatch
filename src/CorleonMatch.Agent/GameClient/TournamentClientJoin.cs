using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using CorleonMatch.Agent.Tournaments;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Starts or reuses the selected local client and delivers a freshly authorized connection command.</summary>
internal static class TournamentClientJoin
{
    /// <summary>Validates existing processes, waits for the command window and refreshes authorization before IPC.</summary>
    internal static async Task JoinAsync(string installation, IPEndPoint endpoint, Func<Task<IPEndPoint>> refreshEndpoint, Action<string> publishCommand, CancellationToken token)
    {
        var address = endpoint.Address;
            var clients=0;int? runningClient=null;var launcherRunning=false;
            foreach(var name in new[]{"Counter-Strike_Source","cstrike_win64","cstrike","hl2"})
                foreach(var process in Process.GetProcessesByName(name))using(process)
                {
                    if(process.HasExited)continue;
                    var existing=GameClientLauncher.GetProcessPath(process);
                    if(!string.Equals(Path.GetDirectoryName(existing),Path.TrimEndingDirectorySeparator(installation),StringComparison.OrdinalIgnoreCase))
                        throw new TournamentOperationException("Another game installation is running. Connect from its console or close it first.");
                    if(name!="Counter-Strike_Source" && ++clients>1)
                        throw new TournamentOperationException("Multiple game clients are running; select the desired client manually.");
                    if(name=="Counter-Strike_Source")launcherRunning=true;else runningClient=process.Id;
                }

            publishCommand(GameClientLauncher.ConnectCommand(address,endpoint.Port));
            if(!runningClient.HasValue&&!launcherRunning)
            {
                var start=GameClientLauncher.CreateJoin(installation,address,endpoint.Port);
                using var launched=Process.Start(start)??throw new TournamentOperationException("Game launcher did not start.");
            }
            var client=await WaitForRunningClientAsync(installation,token);
            if(client is null)throw new TournamentOperationException("The game command window was not ready in time. Use the displayed console command.");
            using(client)
            {
                // Initialization can outlive endpoint authorization. Refresh it
                // before sending the command to the now-ready game window.
                endpoint = await refreshEndpoint();

                publishCommand(GameClientLauncher.ConnectCommand(endpoint.Address,endpoint.Port));
                await GameClientCommand.JoinAsync(client.Id,installation,endpoint.Address,endpoint.Port,token);
            }
    }

    private static async Task<Process?> WaitForRunningClientAsync(string installation,CancellationToken cancellationToken)
    {
        var deadline=DateTime.UtcNow.AddSeconds(45);
        while(DateTime.UtcNow<deadline)
        {
            foreach(var name in new[]{"cstrike_win64","cstrike","hl2"})
                foreach(var process in Process.GetProcessesByName(name))
                {
                    if(process.HasExited) { process.Dispose(); continue; }
                    try
                    {
                        var path=GameClientLauncher.GetProcessPath(process);
                        if(string.Equals(Path.GetDirectoryName(path),Path.TrimEndingDirectorySeparator(installation),StringComparison.OrdinalIgnoreCase)&&GameClientCommand.HasCommandWindow(process))return process;
                    }
                    catch(InvalidOperationException) { }
                    catch(Win32Exception) { }
                    process.Dispose();
                }
            await Task.Delay(250,cancellationToken);
        }
        return null;
    }
}
