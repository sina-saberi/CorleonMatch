using System.Diagnostics;
using System.IO;
using System.Net;

namespace CorleonMatch.Agent.Services;

public static class GameClientLauncher
{
    public const string ExecutableName = "Counter-Strike_Source.exe";

    public static ProcessStartInfo Create(string installation)
    {
        var root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(installation));
        var launcher=Path.Combine(root,ExecutableName);
        if(!File.Exists(launcher))throw new InvalidOperationException("Counter-Strike_Source.exe was not found in the selected installation.");
        // The installation launcher owns client/session initialization. Its support
        // for engine flags is unverified; never bypass it or rewrite its configuration.
        return new(launcher) { UseShellExecute=true,WorkingDirectory=root };
    }

    public static string ConnectCommand(IPAddress address,int port)
    {
        if(port is <1 or >65535)throw new ArgumentOutOfRangeException(nameof(port));
        return "connect "+new IPEndPoint(address,port);
    }
}
