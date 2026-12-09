namespace CorleonMatch.GameServers.Contracts;

public interface IGameServer<in TConfiguration> : IDisposable
{
    bool IsOwned { get; }
    bool IsReady { get; }
    int Port { get; }
    string? Map { get; }
    Task StartAsync(string installationPath, TConfiguration configuration, bool canManage, CancellationToken token);
    Task<string> StatusAsync(CancellationToken token);
    Task StopAsync();
}