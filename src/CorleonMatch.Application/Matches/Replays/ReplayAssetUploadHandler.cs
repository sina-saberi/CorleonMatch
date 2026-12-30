using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Matches.Replays;

public static class ReplayAssetUploadHandler
{
    public const int ChunkBytes = 1024 * 1024;
    public const long MaxBytes = 512L * 1024 * 1024;
    public const int MinimumBytes = 24;

    public static bool IsAssetName(string name) =>
        name.Length is > 0 and <= 128 &&
        name.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

    public static async Task<ReplayAssetCatalog> Handle(ListReplayAssets query, IAuthenticationService auth,
        IReplayAssetStorage storage, CancellationToken token)
    {
        await RequireAdministratorAsync(auth);
        return new(storage.List(), ChunkBytes, MaxBytes);
    }

    public static async Task<ReplayAssetUploadProgress> Handle(GetReplayAssetUpload query, IAuthenticationService auth,
        IReplayAssetStorage storage, CancellationToken token)
    {
        var owner = await RequireAdministratorAsync(auth);
        ValidateMetadata(query.Name, query.Sha256, query.Bytes);
        return await storage.GetUploadAsync(owner, query.Name, query.Sha256.ToLowerInvariant(), query.Bytes, token);
    }

    public static async Task<ReplayAssetUploadProgress> Handle(StoreReplayAssetChunk command, IAuthenticationService auth,
        IReplayAssetStorage storage, CancellationToken token)
    {
        var owner = await RequireAdministratorAsync(auth);
        ValidateMetadata(command.Name, command.Sha256, command.Bytes);
        if (command.Offset < 0 || command.Offset >= command.Bytes || command.Offset % ChunkBytes != 0 ||
            command.Length != Math.Min(ChunkBytes, command.Bytes - command.Offset))
            throw new ArgumentException("Invalid replay asset chunk.");
        return await storage.StoreChunkAsync(owner, command with { Sha256 = command.Sha256.ToLowerInvariant() }, token);
    }

    private static void ValidateMetadata(string name, string sha256, long bytes)
    {
        if (!IsAssetName(name) || sha256.Length != 64 || !sha256.All(Uri.IsHexDigit) ||
            name != name.ToLowerInvariant() || IsDeviceName(name) || bytes is < MinimumBytes or > MaxBytes)
            throw new ArgumentException("Invalid replay asset metadata.");
    }

    private static bool IsDeviceName(string name) =>
        name is "con" or "prn" or "aux" or "nul" ||
        (name.Length == 4 && (name.StartsWith("com", StringComparison.Ordinal) ||
            name.StartsWith("lpt", StringComparison.Ordinal)) && char.IsAsciiDigit(name[3]));

    private static async Task<string> RequireAdministratorAsync(IAuthenticationService auth)
    {
        var user = await auth.CurrentUserAsync();
        if (user is null || !user.Roles.Contains(SystemRoles.Administrator)) throw new UnauthorizedAccessException();
        return user.Id.ToString();
    }
}
