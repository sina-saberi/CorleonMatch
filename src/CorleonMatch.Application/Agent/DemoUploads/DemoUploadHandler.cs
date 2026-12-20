using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Policies;

namespace CorleonMatch.Application.Agent.DemoUploads;

public sealed record UploadDemoCommand(Guid RunId, int MapIndex, string Sha256, long Bytes, Stream Content, string? ArtifactName = null);
public sealed record DemoUploadReceipt(Guid TournamentId, Guid RunId, int MapIndex, string Sha256, long Bytes, string ObjectKey, bool AlreadyStored);
public interface IDemoStorage
{
    // Returns true when the matching object already existed; false when this call created it.
    // Both outcomes mean the object is stored. Call VerifyAsync when a separate integrity check is required.
    Task<bool> StoreAsync(string key, Stream content, long bytes, string sha256, CancellationToken token);
    Task<bool> VerifyAsync(string key, long bytes, string sha256, CancellationToken token);
}

public static class DemoUploadHandler
{
    public const long MaxBytes = 512L * 1024 * 1024;
    public const long MaxManifestBytes = 2L * 1024 * 1024;
    public const long MaxLogBytes = 16L * 1024 * 1024;
    public const long MaxTotalLogBytes = 32L * 1024 * 1024;

    public static async Task<DemoUploadReceipt> Handle(UploadDemoCommand command, IAuthenticationService auth,
        IRepository<TournamentRun> runs, IRepository<Tournament> tournaments, IDemoStorage storage, CaptureRegistration registration, CancellationToken token)
    {
        var user = await auth.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var run = await runs.FindAsync([command.RunId], token) ?? throw new KeyNotFoundException();
        var tournament = await tournaments.FindAsync([run.TournamentId], token) ?? throw new KeyNotFoundException();
        if (!user.HasPermission(Permissions.Tournaments.ManageOwn) || run.OwnerUserId != user.Id || !TournamentAccess.CanManage(user.Id, tournament.HostUserId, user.Roles.Contains(SystemRoles.Administrator)))
            throw new UnauthorizedAccessException();

        if (command.MapIndex < 0 || command.MapIndex >= tournament.Maps.Count || command.Bytes <= 0 ||
            command.Bytes > MaxBytes || command.Sha256.Length != 64 || !command.Sha256.All(Uri.IsHexDigit))
            throw new ArgumentException("Invalid demo metadata.");

        if (command.ArtifactName is { } name &&
            !System.Text.RegularExpressions.Regex.IsMatch(name, @"\A(?:manifest\.json|console\.log|[lL][0-9]{7}\.log)\z", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new ArgumentException("Unsupported evidence artifact name.");
        if (command.ArtifactName == "manifest.json" && command.Bytes > MaxManifestBytes)
            throw new ArgumentException("Manifest exceeds the size limit.");
        if (command.ArtifactName is not null and not "manifest.json" && command.Bytes > MaxLogBytes)
            throw new ArgumentException("Evidence log exceeds the size limit.");
        using var results = JsonDocument.Parse(run.ResultsJson);
        if (!results.RootElement.EnumerateArray().Any(map => map.GetProperty("MapIndex").GetInt32() == command.MapIndex))
            throw new InvalidOperationException("The map has not been confirmed complete.");

        if (!command.Content.CanSeek || command.Content.Length != command.Bytes)
            throw new ArgumentException("Demo length does not match.");
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(command.Content, token)).ToLowerInvariant();
        if (!string.Equals(hash, command.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Demo SHA-256 does not match.");
        command.Content.Position = 0;
        var prefix = $"tournaments/{run.TournamentId:N}/runs/{run.Id:N}/maps/{command.MapIndex}";
        var key = command.ArtifactName is null ? $"{prefix}/{hash}.dem" : $"{prefix}/evidence/{hash}/{command.ArtifactName}";
        var alreadyStored = await storage.StoreAsync(key, command.Content, command.Bytes, hash, token);
        if (command.ArtifactName == "manifest.json")
            await registration.RegisterAsync(tournament, run, command.MapIndex, prefix, key, hash, command.Bytes, command.Content, token);
        return new(run.TournamentId, run.Id, command.MapIndex, hash, command.Bytes, key, alreadyStored);
    }
}
