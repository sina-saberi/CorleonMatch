using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Runtime.Versioning;
using CorleonMatch.Agent.Updates;

namespace CorleonMatch.Agent;

/// <summary>Requests Windows administrator approval before the desktop session starts.</summary>
internal static class AgentElevation
{
    private const string BackendOriginArgument = "--agent-backend-origin";

    [SupportedOSPlatform("windows")]
    internal static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>Relaunches the same Agent with its original arguments, without a shell command string.</summary>
    internal static int? Relaunch(string[] arguments, bool waitForExit)
    {
        var executable = Environment.ProcessPath ?? throw new IOException("Agent executable path unavailable.");
        // dotnet Agent.dll has no executable manifest. Prefer the apphost so the
        // elevated process retains the Agent's identity and single-instance behavior.
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            executable = Path.Combine(AppContext.BaseDirectory, "CorleonMatch.Agent.exe");
        if (!File.Exists(executable)) throw new IOException("Agent executable not found: " + executable);
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = AppContext.BaseDirectory,
            WindowStyle = waitForExit ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
        };
        // Shell elevation does not reliably retain launch-profile environment
        // variables. Carry only the validated, non-secret origin; never relay
        // arbitrary environment variables, credentials or session cookies.
        foreach (var argument in WithBackendOrigin(arguments, PortableAgent.ConfiguredEndpoint)) start.ArgumentList.Add(argument);
        try
        {
            using var elevated = Process.Start(start) ?? throw new IOException("The elevated Agent did not start.");
            // The installer needs the actual headless provisioning result. A normal
            // desktop bootstrap exits immediately so it cannot block single-instance startup.
            if (waitForExit) { elevated.WaitForExit(); return elevated.ExitCode; }
            return 0;
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 1223)
        {
            return null; // UAC cancellation is final for this launch; never prompt in a loop.
        }
    }

    internal static string[] WithBackendOrigin(string[] arguments, string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin)) return arguments;
        if (!PortableAgent.IsValidEndpoint(origin)) throw new ArgumentException("Invalid Agent backend origin.");
        return [BackendOriginArgument, origin, .. arguments];
    }

    /// <summary>Restores only a validated backend address and leaves helper arguments intact.</summary>
    internal static (string[] Arguments, string? BackendOrigin) ReadStartupArguments(string[] arguments)
    {
        if (arguments.FirstOrDefault() != BackendOriginArgument) return (arguments, null);
        if (arguments.Length < 2 || !PortableAgent.IsValidEndpoint(arguments[1]))
            throw new ArgumentException("Invalid Agent backend origin.");
        return (arguments[2..], arguments[1]);
    }
}
