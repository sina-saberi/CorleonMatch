namespace CorleonMatch.Application.Agent.Releases;

public sealed record GetAgentRelease;
public sealed record DownloadAgentRelease;
public sealed record PublishAgentRelease(string Version, Stream Content, long Length);
