using System.Security.Cryptography;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Application.Agent.Releases;

public static class AgentReleaseHandler
{
    public const long MaxBytes = 512L * 1024 * 1024;

    public static async Task<AgentReleaseCatalog> Handle(GetAgentRelease query, IAuthenticationService authentication,
        IAgentReleaseStorage storage, CancellationToken token)
    {
        if (await authentication.CurrentUserAsync() is null) throw new UnauthorizedAccessException();
        return new(await storage.GetLatestAsync(token));
    }

    public static async Task<AgentReleaseDownloadResult> Handle(DownloadAgentRelease query, IAuthenticationService authentication,
        IAgentReleaseStorage storage, CancellationToken token)
    {
        if (await authentication.CurrentUserAsync() is null) throw new UnauthorizedAccessException();
        return new(await storage.OpenAsync(token));
    }

    public static async Task<AgentRelease> Handle(PublishAgentRelease command, IAuthenticationService authentication,
        IAgentReleaseStorage storage, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.Roles.Contains(SystemRoles.Administrator)) throw new UnauthorizedAccessException();
        if (!Version.TryParse(command.Version, out var version) || version.Build < 0 || version.Revision != -1 ||
            command.Length is < 1 or > MaxBytes || !command.Content.CanSeek)
            throw new ArgumentException("Supply a Windows x64 executable and a three-part release version.");
        if (PortableExecutableVersion.Read(command.Content) != new Version(version.Major, version.Minor, version.Build, 0))
            throw new ArgumentException("The executable file version must match the Agent release.");
        command.Content.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(command.Content, token));
        command.Content.Position = 0;
        return await storage.PublishAsync(version.ToString(3), command.Content, command.Length, hash, token);
    }
}
