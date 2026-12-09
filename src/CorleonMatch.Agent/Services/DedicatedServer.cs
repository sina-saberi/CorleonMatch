using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Security.Cryptography;

namespace CorleonMatch.Agent.Services;

internal sealed class DedicatedServer(AgentLog log) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Process? _process;
    private string? _password;
    private string? _joinPassword;
    private string? _configPath;
    private int _port;
    private bool _ready;
    private bool _disposed;
    public Guid? TournamentId { get; private set; }
    public string? Map { get; private set; }
    public bool IsOwned => _process is { HasExited: false };
    public bool IsReady => IsOwned && _ready;
    public int Port => _port;

    public async Task StartAsync(AgentTournamentDetail detail, string gamePath, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        if (_disposed || IsOwned)
        {
            _gate.Release();
            ObjectDisposedException.ThrowIf(_disposed, this);
            throw new InvalidOperationException("An Agent-owned server already exists.");
        }
        try
        {
            Cleanup();
            if (!detail.Tournament.CanManage) throw new UnauthorizedAccessException("Tournament management required.");
            var root = GameInstallation.Normalize(gamePath);
            if (root is null || !GameInstallation.IsValid(root)) throw new InvalidOperationException("Invalid game installation.");
            var map = detail.Maps.OrderBy(m => m.Order).FirstOrDefault()?.Name ?? throw new InvalidOperationException("Tournament has no maps.");
            if (map.Length > 128 || map.Length == 0 || !map.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')) throw new InvalidOperationException("Invalid map name.");
            if (!File.Exists(Path.Combine(root, "cstrike", "maps", map + ".bsp"))) throw new InvalidOperationException($"Required map is missing: {map}.");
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
            var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            _password = password;
            _joinPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            var configName = "corleon_" + Guid.NewGuid().ToString("N") + ".cfg";
            _configPath = Path.Combine(root, "cstrike", "cfg", configName);
            var c = detail.Configuration;
            var cfg = new[]
            {
                "hostname CorleonMatch", "sv_lan 1", "rcon_password " + password,
                "sv_password " + _joinPassword,
                "mp_autoteambalance 0", "mp_limitteams 0", "mp_autokick 0", "mp_tkpunish 0",
                "mp_spawnprotectiontime 0", "mp_timelimit 0", "mp_winlimit 0",
                "mp_maxrounds " + c.Rounds, "mp_roundtime " + (c.RoundTime / 60d).ToString("0.######", CultureInfo.InvariantCulture),
                "mp_buytime " + (c.BuyTime / 60d).ToString("0.######", CultureInfo.InvariantCulture),
                "mp_freezetime " + c.FreezeTime, "mp_c4timer " + c.BombTime,
                "mp_startmoney " + c.StartMoney, "mp_friendlyfire " + (c.FriendlyFire ? 1 : 0),
                "tv_enable 1", "tv_autorecord 0", "tv_transmitall 1",
                "log on", "mp_logdetail 3", "sv_logflush 1"
            };
            await File.WriteAllLinesAsync(_configPath, cfg, token);
            var exe = File.Exists(Path.Combine(root, "srcds_win64.exe")) ? "srcds_win64.exe" : "srcds.exe";
            var start = new ProcessStartInfo(Path.Combine(root, exe))
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var arg in new[] { "-console", "-game", "cstrike", "-port", _port.ToString(CultureInfo.InvariantCulture),
                "-maxplayers", Math.Clamp(detail.Capacity + 2, 4, 64).ToString(CultureInfo.InvariantCulture),
                "+servercfgfile", configName, "+exec", configName, "+map", map })
                start.ArgumentList.Add(arg);
            token.ThrowIfCancellationRequested();
            var owned = new Process { StartInfo = start, EnableRaisingEvents = true };
            owned.OutputDataReceived += (_, e) => Capture(e.Data, password);
            owned.ErrorDataReceived += (_, e) => Capture(e.Data, password);
            owned.Exited += (_, _) => log.Warning("Agent-owned dedicated server exited.");
            if (!owned.Start()) { owned.Dispose(); throw new InvalidOperationException("Server process could not start."); }
            _process = owned;
            TournamentId = detail.Tournament.Id;
            Map = map;
            owned.BeginOutputReadLine();
            owned.BeginErrorReadLine();
            log.Info($"Dedicated server starting on port {_port}, map {map}.");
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
                        _ready = true;
                        log.Success($"Dedicated server ready: {map}, port {_port}.");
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

    private void Capture(string? line, string secret)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        // Password-related console output is omitted altogether.
        if (line.Contains("password", StringComparison.OrdinalIgnoreCase) || line.Contains(secret, StringComparison.Ordinal) || (_joinPassword is { } join && line.Contains(join, StringComparison.Ordinal))) return;
        log.Info("[SRCDS] " + line);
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
                    log.Warning("Graceful shutdown timed out; terminating only the Agent-owned server.");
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
        TournamentId = null;
        Map = null;
        _password = null;
        _joinPassword = null;
        if (_configPath is { } path)
        {
            try { File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.Warning("Temporary server configuration could not be removed."); }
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
