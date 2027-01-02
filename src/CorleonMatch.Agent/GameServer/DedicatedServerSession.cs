using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.Persistence;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.GameServer;

// Infrastructure primitive. Call only after a fresh backend authorization; it does not grant host authority.
/// <summary>Manages the owned dedicated server process and its lifecycle.</summary>
public sealed class DedicatedServerSession : IDisposable
{
    private readonly Process _process;
    private readonly FileStream _lease;
    private readonly string _password;
    private readonly string _configuration;
    private int _port;
    private readonly int _requestedPort;
    private bool _portConfirmed;
    private readonly AgentLog? _log;
    public Guid? LogAttemptId { get; private set; }
    private CancellationTokenSource? _consoleTail;
    private bool _disposed;
    public int ProcessId => _process.Id;
    public int Port => _port;
    public int? SourceTvPort { get; private set; }
    public bool HasExited => _process.HasExited;
    public int? ExitCode => _process.HasExited ? _process.ExitCode : null;
    public async Task<string> CommandAsync(string command, CancellationToken token=default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_portConfirmed || !OwnedServerPorts.List(_process.Id).Contains(_port))
            if (!await ResolvePortAsync(null, token)) throw new IOException("Owned server RCON endpoint is not ready.");
        // Never retry a mutating command after an uncertain response.
        // Record only known operation names; command arguments can contain secrets.
        var operation = command.Split(' ', 2)[0];
        var trace = operation is "cm_load" or "cm_start" or "cm_warmup" or "changelevel" or "quit";
        if (trace) _log?.Info($"Server operation {operation} started (PID {_process.Id}).");
        try
        {
            var response = await SourceRcon.ExecuteAsync("127.0.0.1",_port,_password,command,token);
            if (trace) _log?.Info($"Server operation {operation} replied (PID {_process.Id}).");
            return response;
        }
        catch (Exception error) when (error is IOException or System.Net.Sockets.SocketException)
        {
            if (trace) _log?.Warning($"Server operation {operation} lost its RCON connection (PID {_process.Id}, exited: {_process.HasExited}).");
            throw;
        }
    }

    private DedicatedServerSession(Process process, FileStream lease, string password, string configuration, int port, AgentLog? log=null, int? requestedPort=null, Guid? logAttemptId=null)
    {
        _process = process; _lease = lease; _password = password; _configuration = configuration; _port = port;
        _requestedPort = requestedPort ?? port; _log = log;
        LogAttemptId = logAttemptId;
    }

    public static string LogDirectory(Guid tournamentId, Guid? attemptId) =>
        $"corleon_{tournamentId:N}" + (attemptId is Guid id ? $"_{id:N}" : "");

    private async Task<bool> ResolvePortAsync(string? expectedMap, CancellationToken token)
    {
        if (_process.HasExited) return false;
        var endpoint=await OwnedServerPorts.FindRconAsync(_process.Id,_requestedPort,_password,expectedMap,token);
        if(endpoint is null)return false;
        _port=endpoint.Value.Port;
        var tv=Regex.Match(endpoint.Value.Status,@"\blocal:\s*(?:\[[^\]]+\]|[0-9.]+):(?<port>\d+)");
        SourceTvPort=tv.Success && int.TryParse(tv.Groups["port"].Value,out var tvPort) && tvPort is >0 and <=65535 ? tvPort : null;
        // Preserve the verified process identity and all other marker fields.
        _lease.Position=0;
        var marker=JsonNode.Parse(_lease)?.AsObject() ?? throw new InvalidDataException("Invalid server ownership marker.");
        marker["RequestedPort"] ??= marker["Port"]?.DeepClone();
        marker["Port"]=_port;
        if(SourceTvPort is {} sourceTv)marker["SourceTvPort"]=sourceTv;
        var bytes=JsonSerializer.SerializeToUtf8Bytes(marker);
        _lease.Position=0;_lease.Write(bytes);_lease.SetLength(bytes.Length);_lease.Flush(true);
        _portConfirmed=true;
        _log?.Info($"Owned server endpoints confirmed: game/RCON {_port}, SourceTV {SourceTvPort?.ToString()??"unavailable"}.");
        return true;
    }

    public static async Task<DedicatedServerSession> StartAsync(string installation, string storage,
        Guid tournamentId, string map, int port, AgentLog log, CancellationToken token = default, int maxPlayers = 32, Guid? logAttemptId = null)
    {
        if (!GameInstallation.IsValid(installation)) throw new InvalidOperationException("Invalid server installation.");
        if (!Regex.IsMatch(map, "^[a-zA-Z0-9_-]{1,128}$") || port is < 1024 or > 65533 || maxPlayers is < 2 or > 64)
            throw new ArgumentException("Invalid server map or port.");
        var root = GameInstallation.Normalize(installation)!;
        if (!File.Exists(Path.Combine(root, "cstrike", "maps", map + ".bsp")))
            throw new InvalidOperationException("Selected map is not installed.");
        if (!LocalStorage.Check(storage, root).IsValid) throw new IOException("Local storage is unavailable.");
        PreserveLauncherConfiguration(root, storage, tournamentId);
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
                        if(!existing.HasExited) throw new InvalidOperationException("A dedicated server already exists; reconcile it before starting another.");
            var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            // Create a private file before writing the RCON secret; never place it in arguments or logs.
            if (File.Exists(configuration)) throw new InvalidOperationException("Existing tournament configuration requires reconciliation.");
            using (File.Create(configuration)) { }
            var security = new FileSecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!,
                FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(configuration).SetAccessControl(security);
            var logDirectory = LogDirectory(tournamentId, logAttemptId);
            Directory.CreateDirectory(Path.Combine(root,"cstrike","logs",logDirectory));
            await File.WriteAllTextAsync(configuration,
                $"rcon_password \"{password}\"\nsv_lan 1\nsv_allowdownload 1\nsv_downloadurl \"\"\nnet_maxfilesize 64\ncon_logfile logs/{logDirectory}/console.log\nsv_logsdir logs/{logDirectory}\nlog on\nmp_logdetail 3\nsv_logflush 1\ntv_enable 1\ntv_transmitall 1\n", token);
            var exe = File.Exists(Path.Combine(root, "srcds_win64.exe")) &&
                File.Exists(Path.Combine(root, "cstrike", "bin", "x64", "server.dll")) && File.Exists(Path.Combine(root,"bin","x64","engine.dll"))
                ? "srcds_win64.exe" : "srcds.exe";
            var start = new ProcessStartInfo(Path.Combine(root, exe))
            {
                WorkingDirectory = root, UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden
            };
            foreach (var argument in new[] { "-console", "-insecure", "-ip", "0.0.0.0", "-game", "cstrike", "-port", port.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "+servercfgfile", Path.GetFileName(configuration), "+maxplayers", maxPlayers.ToString(System.Globalization.CultureInfo.InvariantCulture), "+tv_enable", "1", "+tv_port", (port+1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                "+sv_lan", "1", "+map", map }) start.ArgumentList.Add(argument);
            process = new Process { StartInfo = start, EnableRaisingEvents = true };
            process.Exited += (_, _) => log.Warning($"Owned dedicated server exited (code {process.ExitCode}). Reconcile capture before restarting; inspect Windows Application Error events for a native fault.");
            // Persist start intent before spawning: a crash in this window must also block replay.
            await JsonSerializer.SerializeAsync(lease, new { TournamentId = tournamentId, Map = map, Phase = "StartIntent", Port = port, LogAttemptId = logAttemptId }, cancellationToken: token);
            lease.Flush(true);
            if (!process.Start()) throw new IOException("Server process did not start.");
            var instant = process.StartTime.ToUniversalTime();
            lease.Position = 0;
            await JsonSerializer.SerializeAsync(lease, new
            {
                TournamentId = tournamentId, Map = map, ProcessId = process.Id,
                ProcessStartDate = DateOnly.FromDateTime(instant), ProcessStartTime = TimeOnly.FromDateTime(instant),
                Phase = "Starting", Port = port, LogAttemptId = logAttemptId
            }, cancellationToken: token);
            lease.Flush(true);
            var session = new DedicatedServerSession(process, lease, password, configuration, port, log, logAttemptId: logAttemptId);
            session.StartConsoleTail(Path.Combine(root,"cstrike","logs",logDirectory,"console.log"));
            log.Info("Dedicated server started; waiting for RCON readiness.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            while (true)
            {
                if (process.HasExited) throw new IOException("Dedicated server exited before readiness.");
                timeout.Token.ThrowIfCancellationRequested();
                if(!File.Exists(Path.Combine(root,"cstrike","logs",logDirectory,"console.log"))) { await Task.Delay(250,timeout.Token);continue; }
                try
                {
                    if (await session.ResolvePortAsync(map, timeout.Token))
                    { log.Success("Dedicated server map confirmed through RCON."); return session; }
                }
                catch (System.Net.Sockets.SocketException) { }
                catch (IOException) { }
                catch (InvalidOperationException e) when(e.Message=="RCON authentication rejected.") { }
                catch (OperationCanceledException) when (!timeout.IsCancellationRequested) { }
                await Task.Delay(500, timeout.Token);
            }
        }
        catch (Exception error)
        {
            // No forced termination: leave the durable marker when a started process is ambiguous.
            process?.Dispose(); lease.Dispose();
            if (error is OperationCanceledException && !token.IsCancellationRequested)
                throw new IOException("Dedicated server readiness timed out. Its process and ownership marker were retained for safe recovery.", error);
            throw;
        }
    }

    private static void PreserveLauncherConfiguration(string installation, string storage, Guid tournamentId)
    {
        // Hosting shares the selected installation with the client. Keep a recovery copy;
        // never modify third-party launcher files or try to reconstruct their settings.
        var source = Path.Combine(installation, "rev.ini");
        if (!File.Exists(source)) return;
        var metadata = new FileInfo(source);
        if (metadata.Length > 1024 * 1024) throw new IOException("Launcher configuration exceeds the backup limit.");
        var folder = Path.Combine(storage, "installation-backups", tournamentId.ToString("N"));
        Directory.CreateDirectory(folder);
        var destination = Path.Combine(folder, "rev.ini");
        if (!File.Exists(destination)) File.Copy(source, destination, overwrite: false);
    }

    private void StartConsoleTail(string path, bool fromEnd = false)
    {
        if (_log is null) return;
        _consoleTail?.Cancel();
        _consoleTail?.Dispose();
        _consoleTail = new CancellationTokenSource();
        _ = TailConsoleAsync(_process, path, _password, _log, fromEnd, _consoleTail.Token);
    }

    private static async Task TailConsoleAsync(Process process,string path,string password,AgentLog log,bool fromEnd,CancellationToken token)
    {
        try {
            while(!process.HasExited&&!File.Exists(path))await Task.Delay(250,token);
            if(!File.Exists(path))return;
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
            if(fromEnd)stream.Seek(0,SeekOrigin.End);
            using var reader=new StreamReader(stream);
            while(!process.HasExited) {
                var line=await reader.ReadLineAsync(token);
                if(line==null) { await Task.Delay(250,token);continue; }
                if(Regex.IsMatch(line,"(?i)(rcon_password|password|token|secret)"))line="[credential-bearing server output redacted]";
                var sanitized=line.Replace(password,"[redacted]");log.Info("[server] "+sanitized[..Math.Min(sanitized.Length,1024)]);
            }
        } catch(OperationCanceledException) when(token.IsCancellationRequested) { }
        catch(Exception e) when(e is IOException or InvalidOperationException or UnauthorizedAccessException) { log.Warning("Server console tail ended; native logs remain on disk."); }
    }

    public async Task SwitchLogAttemptAsync(Guid tournamentId, Guid attemptId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (LogAttemptId == attemptId) return;
        _lease.Position = 0;
        var marker = JsonNode.Parse(_lease)?.AsObject() ?? throw new InvalidDataException("Invalid server ownership marker.");
        if (marker["TournamentId"]?.GetValue<Guid>() != tournamentId || _process.HasExited)
            throw new InvalidOperationException("The reset does not own this server.");
        var directory = LogDirectory(tournamentId, attemptId);
        var game = Path.GetDirectoryName(Path.GetDirectoryName(_configuration)!)!;
        var logPath = Path.Combine(game, "logs", directory);
        Directory.CreateDirectory(logPath);

        // The engine executes this configuration again on changelevel. Persist the new
        // log destination first, preserving the existing private RCON configuration.
        var content = await File.ReadAllTextAsync(_configuration, token);
        var changed = Regex.Replace(content, @"(?m)^con_logfile [^\r\n]+", $"con_logfile logs/{directory}/console.log");
        changed = Regex.Replace(changed, @"(?m)^sv_logsdir [^\r\n]+", $"sv_logsdir logs/{directory}");
        if (!changed.Contains($"con_logfile logs/{directory}/console.log") || !changed.Contains($"sv_logsdir logs/{directory}"))
            throw new InvalidDataException("The server logging configuration is missing.");
        if (changed != content)
        {
            var temporary = _configuration + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (File.Create(temporary)) { }
                new FileInfo(temporary).SetAccessControl(new FileInfo(_configuration).GetAccessControl());
                await File.WriteAllTextAsync(temporary, changed, token);
                File.Replace(temporary, _configuration, null);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        await CommandAsync("log off", token);
        await CommandAsync("con_logfile \"\"", token);
        await CommandAsync($"sv_logsdir logs/{directory}", token);
        await CommandAsync($"con_logfile logs/{directory}/console.log", token);
        await CommandAsync("log on", token);
        var status = await CommandAsync("sv_logsdir", token);
        if (!status.Contains($"logs/{directory}", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The server did not confirm the fresh log directory.");
        _lease.Position = 0;
        marker = JsonNode.Parse(_lease)?.AsObject() ?? throw new InvalidDataException("Invalid server ownership marker.");
        marker["LogAttemptId"] = attemptId;
        var bytes = JsonSerializer.SerializeToUtf8Bytes(marker);
        _lease.Position = 0; _lease.Write(bytes); _lease.SetLength(bytes.Length); _lease.Flush(true);
        LogAttemptId = attemptId;
        StartConsoleTail(Path.Combine(logPath, "console.log"));
    }

    public static DedicatedServerSession? Recover(string installation,AgentLog? log=null)
    {
        var root=GameInstallation.Normalize(installation) ?? throw new InvalidOperationException("Invalid recovery installation.");
        var path=Path.Combine(root,".corleon-server.lock");
        if(!File.Exists(path) || new FileInfo(path).Length==0) return null;
        var lease=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None);
        try {
            using var json=JsonDocument.Parse(lease);
            var data=json.RootElement;
            if(!data.TryGetProperty("ProcessId",out var id)) throw new InvalidOperationException("Ambiguous server start; explicit reconciliation required.");
            Process process;
            try { process=Process.GetProcessById(id.GetInt32()); }
            catch(ArgumentException) { lease.Dispose(); return null; }
            if(process.HasExited) { process.Dispose();lease.Dispose();return null; }
            var instant=process.StartTime.ToUniversalTime();
            if(DateOnly.FromDateTime(instant)!=data.GetProperty("ProcessStartDate").Deserialize<DateOnly>() || TimeOnly.FromDateTime(instant)!=data.GetProperty("ProcessStartTime").Deserialize<TimeOnly>()) throw new InvalidOperationException("Server process identity changed.");
            var exe=Path.GetFullPath(process.MainModule!.FileName);
            if(!new[]{Path.Combine(root,"srcds.exe"),Path.Combine(root,"srcds_win64.exe")}.Contains(exe,StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Server executable identity changed.");
            var cfg=Path.Combine(root,"cstrike","cfg",$"corleon_{data.GetProperty("TournamentId").GetGuid():N}.cfg");
            var password=Regex.Match(File.ReadAllText(cfg),"rcon_password \"([A-F0-9]+)\"").Groups[1].Value;
            if(password.Length!=64) throw new InvalidDataException("Invalid recovery credentials.");
            var logAttemptId = data.TryGetProperty("LogAttemptId", out var attempt) && attempt.ValueKind != JsonValueKind.Null ? attempt.GetGuid() : (Guid?)null;
            var session = new DedicatedServerSession(process,lease,password,cfg,data.GetProperty("Port").GetInt32(),log,
                data.TryGetProperty("RequestedPort",out var requested) ? requested.GetInt32() : null, logAttemptId);
            session.StartConsoleTail(Path.Combine(root,"cstrike","logs",LogDirectory(data.GetProperty("TournamentId").GetGuid(), logAttemptId),"console.log"), true);
            return session;
        } catch { lease.Dispose();throw; }
    }
    public static void ClearStoppedMarker(string installation, Guid tournamentId)
    {
        foreach(var name in new[]{"srcds","srcds_win64"}) foreach(var p in Process.GetProcessesByName(name)) using(p) if(!p.HasExited) throw new InvalidOperationException("A server is still running; reconcile ownership first.");
        var root=GameInstallation.Normalize(installation)!;
        using (var lease = new FileStream(Path.Combine(root, ".corleon-server.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            if (lease.Length > 0)
            {
                using var marker = JsonDocument.Parse(lease);
                if (marker.RootElement.GetProperty("TournamentId").GetGuid() != tournamentId)
                    throw new InvalidOperationException("The server marker belongs to another tournament.");
            }
            lease.SetLength(0);
            lease.Flush(true);
        }
        File.Delete(Path.Combine(root,"cstrike","cfg",$"corleon_{tournamentId:N}.cfg"));
    }

    public async Task StopAsync(CancellationToken token = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_process.HasExited)
        {
            try { await CommandAsync("quit", token); }
            catch (IOException) { }
            catch (System.Net.Sockets.SocketException) { } // quit normally closes RCON before responding.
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
        _disposed = true; _consoleTail?.Cancel(); _consoleTail?.Dispose(); _process.Dispose(); _lease.Dispose();
    }
}


