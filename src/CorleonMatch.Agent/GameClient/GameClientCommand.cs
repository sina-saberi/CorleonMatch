using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Builds game client commands.</summary>
public static class GameClientCommand
{
    public const string HelperArgument="--join-client";

    public static async Task JoinAsync(int processId,string installation,IPAddress address,int port,CancellationToken cancellationToken)
    {
        try { await Task.Run(()=>Send(processId,installation,address,port),cancellationToken); }
        catch(Win32Exception error) when(error.NativeErrorCode==5)
        {
            // Windows blocks commands into an elevated game. Elevate only this
            // short-lived, connect-only helper when the Agent is running without elevation.
            var start=new ProcessStartInfo(Environment.ProcessPath??throw new InvalidOperationException("Agent executable path unavailable."))
                {UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden};
            foreach(var argument in new[]{HelperArgument,processId.ToString(System.Globalization.CultureInfo.InvariantCulture),installation,address.ToString(),port.ToString(System.Globalization.CultureInfo.InvariantCulture)})start.ArgumentList.Add(argument);
            using var helper=Process.Start(start)??throw new InvalidOperationException("Client connection helper did not start.");
            await helper.WaitForExitAsync(cancellationToken);
            if(helper.ExitCode!=0)throw new InvalidOperationException("The running client did not accept the connection command. Use the displayed console command.");
        }
    }

    public static int RunHelper(string[] args)
    {
        if(args.Length!=5||args[0]!=HelperArgument||!int.TryParse(args[1],out var pid)||!IPAddress.TryParse(args[3],out var address)||!int.TryParse(args[4],out var port))return 2;
        try { Send(pid,args[2],address,port);return 0; }
        catch(Exception error) when(error is Win32Exception or InvalidOperationException or ArgumentException or System.IO.IOException or UnauthorizedAccessException) { return 3; }
    }

    public static bool HasCommandWindow(Process process)
    {
        process.Refresh();
        var window=process.MainWindowHandle;
        var name=new StringBuilder(128);
        GetWindowThreadProcessId(window,out var owner);
        return window!=IntPtr.Zero&&owner==process.Id&&GetClassName(window,name,name.Capacity)>0&&name.ToString()=="Valve001";
    }

    private static void Send(int processId,string installation,IPAddress address,int port)
    {
        var command=GameClientLauncher.ConnectCommand(address,port)+";";
        using var process=Process.GetProcessById(processId);
        using var current=Process.GetCurrentProcess();
        if(process.HasExited||process.SessionId!=current.SessionId||
            process.ProcessName is not ("cstrike_win64" or "cstrike" or "hl2")||
            !string.Equals(System.IO.Path.GetDirectoryName(GameClientLauncher.GetProcessPath(process)),System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(installation)),StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The selected game process is no longer available in this installation/session.");
        var window=process.MainWindowHandle;
        var className=new StringBuilder(128);
        GetWindowThreadProcessId(window,out var windowProcessId);
        if(window==IntPtr.Zero||windowProcessId!=processId||GetClassName(window,className,className.Capacity)==0||className.ToString()!="Valve001")
            throw new InvalidOperationException("The running game has no supported command window.");
        var text=Marshal.StringToCoTaskMemUTF8(command);
        try
        {
            var data=new CopyData { Size=Encoding.UTF8.GetByteCount(command)+1,Text=text };
            Marshal.SetLastPInvokeError(0);
            if(SendMessageTimeout(window,0x004A,IntPtr.Zero,ref data,2,2000,out var result)==IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if(result==IntPtr.Zero)throw new InvalidOperationException("The game declined the connection command.");
        }
        finally { Marshal.FreeCoTaskMem(text); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CopyData { public IntPtr Id;public int Size;public IntPtr Text; }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window,StringBuilder name,int size);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window,out int processId);
    [DllImport("user32.dll",SetLastError=true)]
    private static extern IntPtr SendMessageTimeout(IntPtr window,uint message,IntPtr parameter,ref CopyData data,uint flags,uint timeout,out IntPtr result);
}
