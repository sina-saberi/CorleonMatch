namespace CorleonMatch.GameServers.Contracts;

public enum ServerLogLevel { Info, Success, Warning, Error }

public delegate void ServerLog(ServerLogLevel level, string message);