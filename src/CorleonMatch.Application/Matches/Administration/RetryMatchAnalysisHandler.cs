using CorleonMatch.Application.Matches.Processing;
using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Matches.Enums;

namespace CorleonMatch.Application.Matches.Administration;

public static class RetryMatchAnalysisHandler
{
    public static async Task<Guid> Handle(RetryMatchAnalysis command, IAuthenticationService authentication,
        IRepository<MapMatch> maps, IRepository<Tournament> tournaments,
        IRepository<MatchAnalysisRevision> revisions, IRepository<MatchArtifact> artifacts, IUnitOfWork work,
        CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        await AnalysisVisibility.RequireVisibleMapAsync(command.MapMatchId, maps, tournaments, token);
        if (command.RequestId == Guid.Empty) throw new ArgumentException("Request ID is required.");
        var source = await revisions.FindAsync([command.RevisionId], token) ?? throw new KeyNotFoundException();
        if (source.MapMatchId != command.MapMatchId) throw new KeyNotFoundException();
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{source.Id:N}:{command.RequestId:N}"))).ToLowerInvariant();
        var existing = await revisions.ListAsync(x => x.MatchCaptureId == source.MatchCaptureId &&
            x.InputFingerprint == fingerprint, x => x.Id, q => q.OrderBy(x => x.Id), 0, 1, token);
        if (existing.Count != 0) return existing[0];
        if (source.Version != command.ExpectedVersion) throw new InvalidOperationException("Analysis changed.");
        if (source.Status is AnalysisStatus.Pending or AnalysisStatus.Processing)
            throw new InvalidOperationException("Analysis is still active.");
        if (!await HasReplayInputsAsync(artifacts, source.MatchCaptureId, token))
            throw new InvalidOperationException("The recording or capture manifest is unavailable.");
        source.ReserveReprocessing();
        var now = DateTime.UtcNow;
        var revision = new MatchAnalysisRevision {
            MapMatchId = source.MapMatchId, MatchCaptureId = source.MatchCaptureId,
            InputFingerprint = fingerprint, ExtractorVersion = source.ExtractorVersion,
            SchemaVersion = source.SchemaVersion, PolicyVersion = ExtractedAnalysisPolicy.CurrentVersion,
            CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now)
        };
        revision.RecordReprocessing(source.Id, user.Id, command.RequestId);
        revisions.Add(revision);
        await work.SaveChangesAsync(token);
        return revision.Id;
    }

    internal static async Task<bool> HasReplayInputsAsync(IRepository<MatchArtifact> artifacts, Guid captureId, CancellationToken token)
    {
        var roles = await artifacts.ListAsync(artifact => artifact.MatchCaptureId == captureId &&
            (artifact.Role == MatchArtifactRole.Demo || artifact.Role == MatchArtifactRole.Manifest),
            artifact => artifact.Role, query => query.OrderBy(artifact => artifact.Role), 0, 3, token);
        return roles.Count == 2 && roles.Contains(MatchArtifactRole.Demo) && roles.Contains(MatchArtifactRole.Manifest);
    }
}
