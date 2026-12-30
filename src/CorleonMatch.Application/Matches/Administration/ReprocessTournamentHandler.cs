using CorleonMatch.Application.Matches.Processing;
﻿using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.Matches.Administration;

public sealed record ReprocessTournament(Guid TournamentId, Guid RequestId);

public static class ReprocessTournamentHandler
{
    public static async Task<int> Handle(ReprocessTournament command, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IRepository<MapMatch> matches,
        IRepository<MatchAnalysisRevision> revisions, IRepository<MatchArtifact> artifacts, IUnitOfWork work, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null || !user.HasPermission(Permissions.Tournaments.ManageAll)) throw new UnauthorizedAccessException();
        if (command.RequestId == Guid.Empty) throw new ArgumentException("Request ID is required.");
        var tournament = await tournaments.FindAsync([command.TournamentId], token) ?? throw new KeyNotFoundException();
        if (tournament.IsArchived) throw new KeyNotFoundException();
        if (!user.CanViewTournament(tournament.HostUserId)) throw new UnauthorizedAccessException();
        var maps = await matches.ListAsync(x => x.TournamentId == command.TournamentId, x => x.Id,
            q => q.OrderBy(x => x.Id), 0, 256, token);
        var count = 0;
        foreach (var map in maps)
        {
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"tournament:{command.TournamentId:N}:{map:N}:{command.RequestId:N}"))).ToLowerInvariant();
            if (await revisions.CountAsync(x => x.MapMatchId == map && x.InputFingerprint == fingerprint, token) != 0)
            { count++; continue; }
            var source = (await revisions.ListAsync(x => x.MapMatchId == map, x => x,
                q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenByDescending(x => x.Id), 0, 1, token)).FirstOrDefault();
            if (source is null || !await RetryMatchAnalysisHandler.HasReplayInputsAsync(artifacts, source.MatchCaptureId, token)) continue;
            if (await revisions.CountAsync(x => x.MapMatchId == map && (x.Status == AnalysisStatus.Pending || x.Status == AnalysisStatus.Processing), token) != 0)
                throw new InvalidOperationException("Analysis is still active.");
            source.ReserveReprocessing();
            var now = DateTime.UtcNow;
            var revision = new MatchAnalysisRevision { MapMatchId = map, MatchCaptureId = source.MatchCaptureId,
                InputFingerprint = fingerprint, ExtractorVersion = source.ExtractorVersion, SchemaVersion = source.SchemaVersion,
                PolicyVersion = ExtractedAnalysisPolicy.CurrentVersion, CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now) };
            revision.RecordReprocessing(source.Id, user.Id, command.RequestId);
            revisions.Add(revision);
            count++;
        }
        if (count == 0) throw new InvalidOperationException("No captured maps to reprocess.");
        await work.SaveChangesAsync(token);
        return count;
    }
}
