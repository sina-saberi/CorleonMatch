using CorleonMatch.GameServers.Contracts;
using CorleonMatch.GameServers.CounterStrikeSource;

namespace CorleonMatch.Agent.Services;

// Tournament-aware adapter. Game executable, configuration and RCON are library concerns.
internal sealed class DedicatedServer(AgentLog log) : IDisposable
{
    private readonly CounterStrikeSourceServer _server = new CounterStrikeSourceServer((level, message) =>
    {
        switch (level)
        {
            case ServerLogLevel.Success: log.Success(message); break;
            case ServerLogLevel.Warning: log.Warning(message); break;
            case ServerLogLevel.Error: log.Error(message); break;
            default: log.Info(message); break;
        }
    });

    private readonly SemaphoreSlim _gate = new(1, 1);
    public Guid? TournamentId { get; private set; }
    public string? Map => _server.Map;
    public bool IsOwned => _server.IsOwned;
    public bool IsReady => _server.IsReady;
    public int Port => _server.Port;

    public async Task StartAsync(AgentTournamentDetail detail, string gamePath, CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            var map = detail.Maps.OrderBy(m => m.Order).FirstOrDefault()?.Name ?? throw new InvalidOperationException("Tournament has no maps.");

            var configuration = new CounterStrikeSourceConfiguration()
                .HostName("CorleonMatch")
                .SvLan(1)
                .MaxPlayers(Math.Clamp(detail.Capacity + 2, 4, 64))
                .Map(map)
                .AutoTeamBalance(false)
                .TeamLimit(0)
                .AutoKick(false)
                .TeamKillPunishment(false)
                .SpawnProtection(0)
                .TimeLimit(0)
                .WinLimit(0)
                .MaxRounds(detail.Configuration.Rounds)
                .RoundTime(detail.Configuration.RoundTime / 60d)
                .BuyTime(detail.Configuration.BuyTime / 60d)
                .FreezeTime(detail.Configuration.FreezeTime)
                .BombTime(detail.Configuration.BombTime)
                .StartMoney(detail.Configuration.StartMoney)
                .FriendlyFire(detail.Configuration.FriendlyFire)
                .EnableSourceTv(detail.Configuration.RecordSourceTv)
                .SourceTvAutoRecord(false)
                .SourceTvTransmitAll(true)
                .Logging(true)
                .LogDetail(3)
                .LogFlush(true)
                .Build();

            await _server.StartAsync(gamePath, configuration, detail.Tournament.CanManage, token);
            TournamentId = detail.Tournament.Id;
        }
        finally { _gate.Release(); }
    }

    public GameConnection GetLocalConnection() => _server.GetLocalConnection();

    public Task<string> StatusAsync(CancellationToken token) => _server.StatusAsync(token);

    public async Task<IReadOnlyList<string>> ObserveActiveGameIdsAsync(CancellationToken token) =>
        CounterStrikeSourceStatus.ActiveGameIds(await _server.StatusAsync(token));

    public Task<IReadOnlyList<ObservedPlayerSide>> ObserveRosterAsync(CancellationToken token) =>
        _server.ObserveRosterAsync(token);

    public async Task StopAsync()
    {
        await _gate.WaitAsync();
        try { await _server.StopAsync(); TournamentId = null; }
        finally { _gate.Release(); }
    }

    public void Dispose() => _server.Dispose();
}