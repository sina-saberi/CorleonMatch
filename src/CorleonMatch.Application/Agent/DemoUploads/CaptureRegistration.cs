using CorleonMatch.Application.Matches.Processing;
using System.Text.Json;
using System.Text.RegularExpressions;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;

namespace CorleonMatch.Application.Agent.DemoUploads;

// The manifest is the commit marker. A Pending revision is a durable job,
// not an instruction to execute untrusted native code inline with an upload.
public sealed class CaptureRegistration(
    IRepository<MapMatch> maps, IRepository<MatchAttempt> attempts,
    IRepository<MatchCapture> captures, IRepository<MatchArtifact> artifacts,
    IRepository<MatchAnalysisRevision> revisions, IUnitOfWork work, IDemoStorage storage)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private sealed record Entry(string File, long Bytes, string Sha256);
    private sealed record State(Guid RunId, string Phase, int MapIndex, int Alpha, int Bravo, string Map, bool Recording);
    private sealed record Manifest(int SchemaVersion, Guid RunId, string Outcome, State State, Entry[] Artifacts);
    private sealed record Score(int MapIndex, int Alpha, int Bravo);

    public async Task RegisterAsync(Tournament tournament, TournamentRun run, int mapIndex,
        string prefix, string manifestKey, string manifestHash, long manifestBytes, Stream content, CancellationToken token)
    {
        if (!content.CanSeek || content.Length != manifestBytes || manifestBytes is <= 0 or > DemoUploadHandler.MaxManifestBytes ||
            manifestHash is null || manifestHash.Length != 64 || !manifestHash.All(Uri.IsHexDigit))
            throw new ArgumentException("Invalid manifest object metadata.");
        content.Position = 0;
        if (!await storage.VerifyAsync(manifestKey, manifestBytes, manifestHash.ToLowerInvariant(), token))
            throw new InvalidOperationException("Uploaded manifest object is not available in storage.");

        Manifest manifest;
        try
        {
            manifest = await JsonSerializer.DeserializeAsync<Manifest>(content, Json, token)
                ?? throw new ArgumentException("Empty evidence manifest.");
        }
        catch (JsonException) { throw new ArgumentException("Invalid evidence manifest JSON."); }

        var orderedMaps = tournament.Maps.OrderBy(x => x.Order).ToArray();
        if (mapIndex < 0 || mapIndex >= orderedMaps.Length)
            throw new ArgumentException("Invalid tournament map index.");
        var map = orderedMaps[mapIndex];
        var score = JsonSerializer.Deserialize<Score[]>(run.ResultsJson)?.SingleOrDefault(x => x.MapIndex == mapIndex);
        if (manifest.SchemaVersion != 1 || manifest.RunId != run.Id || manifest.Outcome != "MapComplete" ||
            manifest.State is null || manifest.State.RunId != run.Id || manifest.State.MapIndex != mapIndex ||
            manifest.State.Phase != "MapComplete" || manifest.State.Recording || manifest.State.Map != map.MapName ||
            score is null || manifest.State.Alpha != score.Alpha || manifest.State.Bravo != score.Bravo ||
            score.Alpha + score.Bravo != (tournament.Kind == CorleonMatch.Domain.Tournaments.Enums.SessionKind.Deathmatch ? 0 : tournament.Configuration.Rounds))
            throw new ArgumentException("Manifest does not match the confirmed map result.");

        var demoName = $"corleon_{run.Id}_{mapIndex}.dem";
        if (manifest.Artifacts is null || manifest.Artifacts.Length is < 1 or > 256 ||
            manifest.Artifacts.Any(x => x is null || string.IsNullOrEmpty(x.File) || x.Bytes <= 0 ||
                x.Bytes > DemoUploadHandler.MaxBytes || x.Sha256 is null || x.Sha256.Length != 64 ||
                !x.Sha256.All(Uri.IsHexDigit) ||
                (x.File != demoName && !Regex.IsMatch(x.File, @"\A(?:console\.log|[lL][0-9]{7}\.log)\z", RegexOptions.CultureInvariant))) ||
            manifest.Artifacts.Select(x => x.File).Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Artifacts.Length ||
            manifest.Artifacts.Count(x => x.File == demoName) != 1)
            throw new ArgumentException("Invalid manifest artifact list.");

        var logs = manifest.Artifacts.Where(x => x.File != demoName).ToArray();
        if (logs.Any(x => x.Bytes > DemoUploadHandler.MaxLogBytes) ||
            logs.Sum(x => x.Bytes) > DemoUploadHandler.MaxTotalLogBytes)
            throw new ArgumentException("Manifest log artifacts exceed the capture size budget.");

        var evidence = new List<(MatchArtifactRole Role, int Ordinal, string Key, long Bytes, string Hash)>();
        var logOrdinal = 0;
        foreach (var entry in manifest.Artifacts.OrderBy(x => x.File, StringComparer.Ordinal))
        {
            var hash = entry.Sha256.ToLowerInvariant();
            var isDemo = entry.File == demoName;
            var key = isDemo ? $"{prefix}/{hash}.dem" : $"{prefix}/evidence/{hash}/{entry.File}";
            if (!await storage.VerifyAsync(key, entry.Bytes, hash, token))
                throw new InvalidOperationException("Manifest references evidence that has not been uploaded.");
            var role = isDemo ? MatchArtifactRole.Demo : entry.File.Equals("console.log", StringComparison.OrdinalIgnoreCase) ? MatchArtifactRole.ConsoleLog : MatchArtifactRole.NativeLog;
            evidence.Add((role, role == MatchArtifactRole.NativeLog ? logOrdinal++ : 0, key, entry.Bytes, hash));
        }
        evidence.Add((MatchArtifactRole.Manifest, 0, manifestKey, manifestBytes, manifestHash));

        var match = (await maps.ListAsync(x => x.TournamentId == tournament.Id && x.TournamentMapId == map.Id,
            x => x, q => q.OrderBy(x => x.Id), 0, 1, token)).SingleOrDefault();
        if (match is null)
        {
            match = new MapMatch
            {
                TournamentId = tournament.Id,
                TournamentMapId = map.Id,
                MapName = map.MapName,
                SettingsJson = CorleonMatch.Application.Agent.Operations.MatchRosterSnapshot.SerializeSettings(tournament)
            };
            maps.Add(match);
        }
        var attempt = (await attempts.ListAsync(x => x.MapMatchId == match.Id && x.TournamentRunId == run.Id,
            x => x, q => q.OrderByDescending(x => x.AttemptNumber), 0, 1, token)).SingleOrDefault();
        if (attempt is null)
        {
            var last = (await attempts.ListAsync(x => x.MapMatchId == match.Id, x => x.AttemptNumber,
                q => q.OrderByDescending(x => x.AttemptNumber), 0, 1, token)).SingleOrDefault();
            attempt = new MatchAttempt
            {
                MapMatchId = match.Id,
                TournamentId = tournament.Id,
                TournamentRunId = run.Id,
                AttemptNumber = checked(last + 1)
            };
            attempt.ConfirmCompleted();
            attempts.Add(attempt);
        }
        if (await captures.CountAsync(x => x.MatchAttemptId == attempt.Id && x.ManifestSha256 == manifestHash, token) > 0)
            return;

        var now = DateTime.UtcNow;
        var capture = new MatchCapture
        {
            MapMatchId = match.Id,
            MatchAttemptId = attempt.Id,
            ManifestSha256 = manifestHash,
            CreatedDate = DateOnly.FromDateTime(now),
            CreatedTime = TimeOnly.FromDateTime(now)
        };
        var hasConsoleLog = evidence.Any(x => x.Role == MatchArtifactRole.ConsoleLog);
        var hasGameLog = evidence.Any(x => x.Role == MatchArtifactRole.NativeLog);
        capture.MarkValidated(CaptureIntegrity.Partial,
            JsonSerializer.Serialize(new
            {
                runId = run.Id,
                mapIndex,
                alpha = score.Alpha,
                bravo = score.Bravo,
                manifestSha256 = manifestHash,
                artifactCount = evidence.Count,
                hasConsoleLog,
                hasGameLog,
                validationStage = "TransportVerified",
                evidenceCertification = "PendingIndependentReconciliation"
            }, Json));
        captures.Add(capture);
        foreach (var item in evidence)
            artifacts.Add(new MatchArtifact
            {
                MatchCaptureId = capture.Id,
                Role = item.Role,
                Ordinal = item.Ordinal,
                ObjectKey = item.Key,
                Bytes = item.Bytes,
                Sha256 = item.Hash,
                ContentType = item.Role == MatchArtifactRole.Manifest
                    ? "application/json" : "application/octet-stream"
            });
        revisions.Add(new MatchAnalysisRevision
        {
            MapMatchId = match.Id,
            MatchCaptureId = capture.Id,
            InputFingerprint = manifestHash,
            ExtractorVersion = "1.0.0",
            SchemaVersion = 1,
            PolicyVersion = ExtractedAnalysisPolicy.CurrentVersion,
            CreatedDate = capture.CreatedDate,
            CreatedTime = capture.CreatedTime
        });
        // Existing historical runs lack a frozen roster. Never manufacture one from current accounts.
        await work.SaveChangesAsync(token);
    }
}
