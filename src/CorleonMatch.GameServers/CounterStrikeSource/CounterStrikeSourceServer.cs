using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using CorleonMatch.GameServers.Contracts;

namespace CorleonMatch.GameServers.CounterStrikeSource;

public sealed class CounterStrikeSourceServer(ServerLog log) : IGameServer<CounterStrikeSourceOptions>
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Process? _process;
    private string? _password;
    private string? _joinPassword;
    private string? _configPath;
    private int _port;
    private bool _ready;
    private bool _disposed;

    public string? Map { get; private set; }
    public bool IsOwned => _process is { HasExited: false };
    public bool IsReady => IsOwned && _ready;
    public int Port => _port;
    public GameConnection GetLocalConnection() => IsReady && _joinPassword is not null
        ? new GameConnection("127.0.0.1", Port, _joinPassword)
        : throw new InvalidOperationException("Server not ready.");

    public async Task StartAsync(string gamePath, CounterStrikeSourceOptions configuration, bool canManage, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ServerStartupValidation.EnsureCanStart(IsOwned, canManage);
        }
        catch
        {
            _gate.Release();
            throw;
        }

        try
        {
            Cleanup();
            var root = ServerStartupValidation.ValidateInstallation(gamePath,
                CounterStrikeSourceInstallation.Normalize, CounterStrikeSourceInstallation.IsValid);
            var map = configuration.Map;
            if (!File.Exists(Path.Combine(root, "cstrike", "maps", map + ".bsp")))
                throw new InvalidOperationException($"Required map is missing: {map}.");
            if (!Directory.Exists(Path.Combine(root, "cstrike", "cfg")))
                throw new InvalidOperationException("Configuration directory missing.");
            var exe = ResolveExecutable(root);
            // Do not touch independent servers, even if they occupy a different port.
            foreach (var name in new[] { "srcds", "srcds_win64" })
            {
                var processes = Process.GetProcessesByName(name);
                try { if (processes.Length != 0) throw new InvalidOperationException("A dedicated server is already running on this PC."); }
                finally { foreach (var process in processes) process.Dispose(); }
            }
            var network = IPGlobalProperties.GetIPGlobalProperties();
            var used = network.GetActiveTcpListeners().Concat(network.GetActiveUdpListeners()).Select(x => x.Port).ToHashSet();
            _port = Enumerable.Range(27015, 11).FirstOrDefault(p => !used.Contains(p));
            if (_port == 0) throw new InvalidOperationException("No available game port (27015-27025).");
            var password = configuration.RconPassword;
            _password = password;
            _joinPassword = configuration.Password;
            var configName = "corleon_" + Guid.NewGuid().ToString("N") + ".cfg";
            _configPath = Path.Combine(root, "cstrike", "cfg", configName);
            await File.WriteAllLinesAsync(_configPath, configuration.Commands, token);
            var start = new ProcessStartInfo(Path.Combine(root, exe))
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var arg in new[] { "-console", "-game", "cstrike", "-port", _port.ToString(CultureInfo.InvariantCulture),
                "-maxplayers", configuration.MaxPlayers.ToString(CultureInfo.InvariantCulture),
                "+servercfgfile", configName, "+exec", configName, "+map", map })
                start.ArgumentList.Add(arg);
            token.ThrowIfCancellationRequested();
            var owned = new Process { StartInfo = start, EnableRaisingEvents = true };
            owned.OutputDataReceived += (_, e) => Capture(e.Data, password);
            owned.ErrorDataReceived += (_, e) => Capture(e.Data, password);
            owned.Exited += (_, _) => log(ServerLogLevel.Warning, "Agent-owned dedicated server exited.");
            if (!owned.Start()) { owned.Dispose(); throw new InvalidOperationException("Server process could not start."); }
            _process = owned;

            Map = map;
            owned.BeginOutputReadLine();
            owned.BeginErrorReadLine();
            log(ServerLogLevel.Info, $"Dedicated server starting on port {_port}, map {map}.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            while (!timeout.IsCancellationRequested)
            {
                if (owned.HasExited) throw new InvalidOperationException("Dedicated server terminated before readiness.");
                try
                {
                    var status = await SourceRconClient.ExecuteAsync(_port, password, "status", timeout.Token);
                    if (status.Contains(map, StringComparison.OrdinalIgnoreCase) && status.Contains("map", StringComparison.OrdinalIgnoreCase))
                    {
                        var roster = await SourceRconClient.ExecuteAsync(_port, password, "corleon_roster", timeout.Token);
                        CounterStrikeSourceRoster.Parse(roster);
                        _ready = true;
                        log(ServerLogLevel.Success, $"Dedicated server ready: {map}, port {_port}.");
                        return;
                    }
                }
                catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or OperationCanceledException or InvalidOperationException) { }
                await Task.Delay(750, timeout.Token);
            }
            throw new TimeoutException("Dedicated server readiness timed out.");
        }
        catch
        {
            await StopCoreAsync();
            throw;
        }
        finally { _gate.Release(); }
    }

    private static string ResolveExecutable(string root)
    {
        if (File.Exists(Path.Combine(root, "srcds_win64.exe")) &&
            File.Exists(Path.Combine(root, "bin", "x64", "engine.dll")) &&
            File.Exists(Path.Combine(root, "cstrike", "bin", "x64", "server.dll"))) return "srcds_win64.exe";
        if (File.Exists(Path.Combine(root, "srcds.exe")) &&
            File.Exists(Path.Combine(root, "bin", "engine.dll")) &&
            File.Exists(Path.Combine(root, "cstrike", "bin", "server.dll"))) return "srcds.exe";
        throw new InvalidOperationException("No valid dedicated server executable.");
    }

    private void Capture(string? line, string secret)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        // Password-related console output is omitted altogether.
        if (line.Contains("password", StringComparison.OrdinalIgnoreCase) || line.Contains(secret, StringComparison.Ordinal) || (_joinPassword is { Length: > 0 } join && line.Contains(join, StringComparison.Ordinal))) return;
        log(ServerLogLevel.Info, "[SRCDS] " + line);
    }

    public async Task<string> StatusAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (!IsReady || _password is null) throw new InvalidOperationException("Server not ready.");
            return await SourceRconClient.ExecuteAsync(_port, _password, "status", token);
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<ObservedPlayerSide>> ObserveRosterAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (!IsReady || _password is null) throw new InvalidOperationException("Server not ready.");
            var response = await SourceRconClient.ExecuteAsync(_port, _password, "corleon_roster", token);
            return CounterStrikeSourceRoster.Parse(response);
        }
        finally { _gate.Release(); }
    }

    public async Task StopAsync()
    {
        await _gate.WaitAsync();
        try { await StopCoreAsync(); }
        finally { _gate.Release(); }
    }

    private async Task StopCoreAsync()
    {
        _ready = false;
        if (_process is { } owned && !owned.HasExited)
        {
            try
            {
                if (_password is not null)
                    await SourceRconClient.ExecuteAsync(_port, _password, "quit", CancellationToken.None);
            }
            catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or OperationCanceledException or InvalidOperationException) { }
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await owned.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException)
            {
                if (!owned.HasExited)
                {
                    log(ServerLogLevel.Warning, "Graceful shutdown timed out; terminating only the Agent-owned server.");
                    try { owned.Kill(); await owned.WaitForExitAsync(); }
                    catch (InvalidOperationException) when (owned.HasExited) { }
                }
            }
        }
        Cleanup();
    }

    private void Cleanup()
    {
        _process?.Dispose();
        _process = null;
        _ready = false;

        Map = null;
        _password = null;
        _joinPassword = null;
        if (_configPath is { } path)
        {
            try { File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log(ServerLogLevel.Warning, "Temporary server configuration could not be removed."); }
            _configPath = null;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        // Called after the asynchronous shutdown path on normal exit.
        if (!IsOwned) Cleanup();
    }
}
