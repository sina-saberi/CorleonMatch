using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Text;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Launches the local game client.</summary>
public static class GameClientLauncher
{
    public const string ExecutableName = "Counter-Strike_Source.exe";

    public static ProcessStartInfo Create(string installation)
    {
        var root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(installation));
        var launcher=Path.Combine(root,ExecutableName);
        if(!File.Exists(launcher))throw new InvalidOperationException("Counter-Strike_Source.exe was not found in the selected installation.");
        // The installation launcher owns client/session initialization. Never
        // bypass it or rewrite its configuration.
        return new(launcher) { UseShellExecute=true,WorkingDirectory=root };
    }

    public static ProcessStartInfo CreateJoin(string installation,IPAddress address,int port)
    {
        var start=Create(installation);
        var endpoint=ConnectCommand(address,port)["connect ".Length..];
        var configuration=Path.Combine(start.WorkingDirectory,"rev.ini");
        if(!File.Exists(configuration))throw new InvalidOperationException("The installation launcher configuration rev.ini is missing.");
        var command=ReadLoaderCommand(File.ReadAllLines(configuration));
        // RevLoader treats raw engine flags as the executable when -launch is absent.
        // Supply its configured command as one argument, preserving session flags.
        // This path is for a closed client only. Never invoke the engine directly
        // or edit rev.ini. An open client receives a targeted IPC command instead.
        start.ArgumentList.Add("-launch");
        start.ArgumentList.Add(command);
        start.ArgumentList.Add("+connect");
        start.ArgumentList.Add(endpoint);
        return start;
    }

    public static string ReadLoaderCommand(IEnumerable<string> lines)
    {
        var inLoader=false;
        string? command=null;
        foreach(var raw in lines)
        {
            var line=raw.Trim();
            if(line.StartsWith(';')||line.StartsWith('#')||line.Length==0)continue;
            if(line.StartsWith('[')) { inLoader=line.Equals("[Loader]",StringComparison.OrdinalIgnoreCase);continue; }
            if(!inLoader)continue;
            var equals=line.IndexOf('=');
            if(equals<0||!line[..equals].Trim().Equals("ProcName",StringComparison.OrdinalIgnoreCase))continue;
            if(command!=null)throw new InvalidOperationException("Duplicate launcher ProcName configuration.");
            command=line[(equals+1)..].Trim();
        }
        // Only supported local CS:S engine commands; reject nested launchers,
        // other applications and oversized values (the loader has a fixed buffer).
        if(command==null||command.Length>240||command.Any(c=>char.IsControl(c)||c>126)||
            !Regex.IsMatch(command,"^(?:cstrike_win64\\.exe|cstrike\\.exe|hl2\\.exe)(?: +[^\\r\\n]*)?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Unsupported launcher ProcName; configure the local CS:S executable in rev.ini first.");
        return command;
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
