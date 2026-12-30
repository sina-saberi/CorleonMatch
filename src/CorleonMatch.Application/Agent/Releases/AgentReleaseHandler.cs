using System.Security.Cryptography;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Application.Agent.Releases;

public static class AgentReleaseHandler
{
    public const long MaxBytes = 512L * 1024 * 1024;
    public const int ChunkBytes = 512 * 1024;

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
        await RequireAdministratorAsync(authentication);
        return await PublishAsync(command, ParseVersion(command.Version), null, storage, token);
    }

    public static async Task<AgentReleaseUploadProgress> Handle(GetAgentReleaseUpload query,
        IAuthenticationService authentication, IAgentReleaseUploads uploads, IAgentReleaseStorage storage, CancellationToken token)
    {
        var owner = await RequireAdministratorAsync(authentication);
        var version = ValidateUpload(query.Version, query.Sha256, query.Bytes);
        var latest = await storage.GetLatestAsync(token);
        if (latest is not null && Version.Parse(latest.Version) >= version)
        {
            if (latest.Version == version.ToString(3) && latest.Size == query.Bytes &&
                latest.Sha256.Equals(query.Sha256, StringComparison.OrdinalIgnoreCase))
                return new(query.Bytes, true);
            throw new AgentReleaseConflictException("Release version must increase.");
        }
        var offset = await uploads.GetOffsetAsync(owner, query, token);
        return new(offset, false);
    }

    public static async Task<AgentReleaseUploadProgress> Handle(StoreAgentReleaseChunk command,
        IAuthenticationService authentication, IAgentReleaseUploads uploads, IAgentReleaseStorage storage, CancellationToken token)
    {
        var owner = await RequireAdministratorAsync(authentication);
        var version = ValidateUpload(command.Version, command.Sha256, command.Bytes);
        if (command.Offset < 0 || command.Offset >= command.Bytes || command.Offset % ChunkBytes != 0 ||
            command.Length != Math.Min(ChunkBytes, command.Bytes - command.Offset))
            throw new ArgumentException("Invalid Agent chunk.");
        return await uploads.StoreAsync(owner, command, async content =>
        {
            await PublishAsync(new(command.Version, content, command.Bytes), version, command.Sha256, storage, token);
        }, token);
    }

    private static async Task<string> RequireAdministratorAsync(IAuthenticationService authentication)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || user.MustChangePassword || !user.Roles.Contains(SystemRoles.Administrator))
            throw new UnauthorizedAccessException();
        return user.Id;
    }

    private static Version ValidateUpload(string version, string sha256, long bytes)
    {
        if (sha256.Length != 64 || !sha256.All(Uri.IsHexDigit) || bytes is < 1 or > MaxBytes)
            throw new ArgumentException("Invalid Agent upload metadata.");
        return ParseVersion(version);
    }

    private static Version ParseVersion(string value)
    {
        if (!Version.TryParse(value, out var version) || version.Build < 0 || version.Revision != -1)
            throw new ArgumentException("Supply a three-part release version.");
        return version;
    }

    private static async Task<AgentRelease> PublishAsync(PublishAgentRelease command, Version version, string? expectedHash,
        IAgentReleaseStorage storage, CancellationToken token)
    {
        if (command.Length is < 1 or > MaxBytes || !command.Content.CanSeek || command.Content.Length != command.Length)
            throw new ArgumentException("Supply a Windows x64 executable and a three-part release version.");
        if (PortableExecutableVersion.Read(command.Content) != new Version(version.Major, version.Minor, version.Build, 0))
            throw new ArgumentException("The executable file version must match the Agent release.");
        command.Content.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(command.Content, token));
        if (expectedHash != null && !hash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Agent checksum does not match.");
        command.Content.Position = 0;
        return await storage.PublishAsync(version.ToString(3), command.Content, command.Length, hash, token);
    }
}
