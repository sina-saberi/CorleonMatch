namespace CorleonMatch.GameServers.Contracts;

public enum ClientLaunchResult { LaunchRequested, AlreadyRunning }

public interface IGameClient
{
    ClientLaunchResult LaunchAndJoin(string installationPath, GameConnection connection);
}