using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Launches the local game client.</summary>
public static class GameClientLauncher
{
    public const string ExecutableName = "cstrike.exe";

    public static ProcessStartInfo Create(string installation)
    {
        var root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(installation));
        var launcher = Path.Combine(root, ExecutableName);
        if (!File.Exists(launcher))
            throw new InvalidOperationException("cstrike.exe was not found in the selected installation.");

        return new ProcessStartInfo(launcher)
        {
            WorkingDirectory = root,
            UseShellExecute = true,
            ArgumentList = { "-steam", "-game", "cstrike", "-insecure", "+sv_lan", "1" }
        };
    }

    public static ProcessStartInfo CreateJoin(string installation, IPAddress address, int port)
    {
        var start = Create(installation);
        var endpoint = ConnectCommand(address, port)["connect ".Length..];
        start.ArgumentList.Add("+connect");
        start.ArgumentList.Add(endpoint);
        return start;
    }

    public static string ConnectCommand(IPAddress address,int port)
    {
        if(port is <1 or >65535)throw new ArgumentOutOfRangeException(nameof(port));
        return "connect "+new IPEndPoint(address,port);
    }

    public static IPEndPoint ParseEndpoint(string value)
    {
        if(!IPEndPoint.TryParse(value,out var endpoint)||endpoint.Port is <1 or >65535)
            throw new InvalidOperationException("Invalid tournament endpoint.");
        return endpoint;
    }

    public static string GetProcessPath(Process process)
    {
        // MainModule requires more access than an elevated client grants. Querying
        // only its image path preserves installation checks without elevating Agent.
        var handle=OpenProcess(0x1000,false,process.Id);
        if(handle==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            var path=new StringBuilder(32768);var size=path.Capacity;
            if(!QueryFullProcessImageName(handle,0,path,ref size))throw new Win32Exception(Marshal.GetLastWin32Error());
            return path.ToString();
        }
        finally { CloseHandle(handle); }
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    private static extern IntPtr OpenProcess(uint access,bool inherit,int processId);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder path,ref int size);
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
