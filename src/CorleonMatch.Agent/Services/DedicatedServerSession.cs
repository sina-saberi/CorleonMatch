using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.Services;

// Infrastructure primitive. Call only after a fresh backend authorization; it does not grant host authority.
public sealed class DedicatedServerSession : IDisposable
{
    private readonly Process _process;
    private readonly FileStream _lease;
    private readonly string _password;
    private readonly string _configuration;
    private readonly int _port;
    private bool _disposed;
    public int ProcessId => _process.Id;
    public bool HasExited => _process.HasExited;

    private DedicatedServerSession(Process process, FileStream lease, string password, string configuration, int port)
    {
        _process = process; _lease = lease; _password = password; _configuration = configuration; _port = port;
    }

    public static async Task<DedicatedServerSession> StartAsync(string installation, string storage,
        Guid tournamentId, string map, int port, AgentLog log, CancellationToken token = default)
    {
        if (!GameInstallation.IsValid(installation)) throw new InvalidOperationException("Invalid server installation.");
        if (!Regex.IsMatch(map, "^[a-zA-Z0-9_]{1,64}$") || port is < 1024 or > 65533)
            throw new ArgumentException("Invalid server map or port.");
        var root = GameInstallation.Normalize(installation)!;
        if (!File.Exists(Path.Combine(root, "cstrike", "maps", map + ".bsp")))
            throw new InvalidOperationException("Selected map is not installed.");
        if (!LocalStorage.Check(storage, root).IsValid) throw new IOException("Local storage is unavailable.");
        // Exclusive installation-wide lease; a durable marker prevents blind replay after Agent failure.
        var leasePath = Path.Combine(root, ".corleon-server.lock");
        var lease = new FileStream(leasePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var configuration = Path.Combine(root, "cstrike", "cfg", $"corleon_{tournamentId:N}.cfg");
        Process? process = null;
        try
        {
            if (lease.Length != 0) throw new InvalidOperationException("Previous server ownership requires operator reconciliation.");
            foreach (var name in new[] { "srcds", "srcds_win64" })
                foreach (var existing in Process.GetProcessesByName(name))
                    using (existing)
                        throw new InvalidOperationException("A dedicated server already exists; reconcile it before starting another.");
            var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            // Create a private file before writing the RCON secret; never place it in arguments or logs.
            if (File.Exists(configuration)) throw new InvalidOperationException("Existing tournament configuration requires reconciliation.");
            using (File.Create(configuration)) { }
            var security = new FileSecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!,
                FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(configuration).SetAccessControl(security);
            await File.WriteAllTextAsync(configuration,
                $"rcon_password \"{password}\"\nsv_lan 1\nlog on\ntv_enable 1\n", token);
            var exe = File.Exists(Path.Combine(root, "srcds_win64.exe")) &&
                File.Exists(Path.Combine(root, "cstrike", "bin", "x64", "server.dll"))
                ? "srcds_win64.exe" : "srcds.exe";
            var start = new ProcessStartInfo(Path.Combine(root, exe))
            {
                WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var argument in new[] { "-console", "-game", "cstrike", "-port", port.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "+servercfgfile", Path.GetFileName(configuration), "+map", map }) start.ArgumentList.Add(argument);
            process = new Process { StartInfo = start, EnableRaisingEvents = true };
            // Raw server output can contain player-injected text and secrets. Diagnostics record lifecycle only.
            process.OutputDataReceived += (_, _) => { };
            process.ErrorDataReceived += (_, _) => { };
            process.Exited += (_, _) => log.Warning("Owned dedicated server exited; reconcile capture before restarting.");
            // Persist start intent before spawning: a crash in this window must also block replay.
            await JsonSerializer.SerializeAsync(lease, new { TournamentId = tournamentId, Map = map, Phase = "StartIntent", Port = port }, cancellationToken: token);
            lease.Flush(true);
            if (!process.Start()) throw new IOException("Server process did not start.");
            process.BeginOutputReadLine(); process.BeginErrorReadLine();
            var instant = process.StartTime.ToUniversalTime();
            lease.Position = 0;
            await JsonSerializer.SerializeAsync(lease, new
            {
                TournamentId = tournamentId, Map = map, ProcessId = process.Id,
                ProcessStartDate = DateOnly.FromDateTime(instant), ProcessStartTime = TimeOnly.FromDateTime(instant),
                Phase = "Starting", Port = port
            }, cancellationToken: token);
            lease.Flush(true);
            var session = new DedicatedServerSession(process, lease, password, configuration, port);
            log.Info("Dedicated server started; waiting for RCON readiness.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            while (true)
            {
                if (process.HasExited) throw new IOException("Dedicated server exited before readiness.");
                timeout.Token.ThrowIfCancellationRequested();
                try
                {
                    var status = await SourceRcon.ExecuteAsync(IPAddress.Loopback.ToString(), port, password, "status", timeout.Token);
                    if (Regex.IsMatch(status, @"(?m)^\s*map\s*:\s*" + Regex.Escape(map) + @"(?:\s|$)"))
                    { log.Success("Dedicated server map confirmed through RCON."); return session; }
                }
                catch (System.Net.Sockets.SocketException) { }
                catch (OperationCanceledException) when (!timeout.IsCancellationRequested) { }
                await Task.Delay(500, timeout.Token);
            }
        }
        catch
        {
            // No forced termination: leave the durable marker when a started process is ambiguous.
            process?.Dispose(); lease.Dispose();
            throw;
        }
    }

    public async Task StopAsync(CancellationToken token = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_process.HasExited)
        {
            try { await SourceRcon.ExecuteAsync("127.0.0.1", _port, _password, "quit", token); }
            catch (EndOfStreamException) { } // quit normally closes RCON before responding.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            await _process.WaitForExitAsync(timeout.Token);
        }
        // Only a confirmed process exit releases the recovery interlock.
        _lease.SetLength(0); _lease.Flush(true);
        File.Delete(_configuration);
    }

    // Disposing never kills a server or erases recovery evidence.
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; _process.Dispose(); _lease.Dispose();
    }
}


