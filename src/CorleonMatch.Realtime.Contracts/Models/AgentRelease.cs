namespace CorleonMatch.Realtime.Contracts.Models;

public sealed record AgentRelease(string Version, long Size, string Sha256);
public sealed record AgentReleaseCatalog(AgentRelease? Latest);
