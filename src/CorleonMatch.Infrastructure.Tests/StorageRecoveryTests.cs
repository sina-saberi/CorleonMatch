using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using CorleonMatch.Application.Agent.DemoUploads;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.ValueObjects;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class StorageRecoveryTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private const string Bucket = "corleonmatch-demos";
    [Fact]
    public async Task InterruptedUploadLeavesNoVerifiablePartialObjectAndConflictingRetryCannotOverwrite()
    {
        var storage = CreateStorage();
        using var s3 = CreateS3Client();
        var prefix = $"tests/p14/{Guid.NewGuid():N}";
        var interruptedKey = $"{prefix}/interrupted.bin";
        var stableKey = $"{prefix}/stable.bin";
        var payload = Encoding.UTF8.GetBytes(new string('x', 4096));
        var payloadHash = Hash(payload);

        try
        {
            await using (var interrupted = new FailingReadStream(payload, 512))
            {
                await Assert.ThrowsAnyAsync<Exception>(() =>
                    storage.StoreAsync(interruptedKey, interrupted, payload.Length, payloadHash, CancellationToken.None));
            }

            Assert.False(await storage.VerifyAsync(interruptedKey, payload.Length, payloadHash, CancellationToken.None));

            var original = Encoding.UTF8.GetBytes("accepted-evidence-original");
            var originalHash = Hash(original);
            Assert.False(await storage.StoreAsync(stableKey, new MemoryStream(original), original.Length, originalHash, CancellationToken.None));
            Assert.True(await storage.StoreAsync(stableKey, new MemoryStream(original), original.Length, originalHash, CancellationToken.None));

            var conflicting = Encoding.UTF8.GetBytes("replacement-evidence-must-not-win");
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                storage.StoreAsync(stableKey, new MemoryStream(conflicting), conflicting.Length, Hash(conflicting), CancellationToken.None));

            using var stored = await s3.GetObjectAsync(Bucket, stableKey);
            using var output = new MemoryStream();
            await stored.ResponseStream.CopyToAsync(output);
            Assert.Equal(original, output.ToArray());
            Assert.True(await storage.VerifyAsync(stableKey, original.Length, originalHash, CancellationToken.None));
        }
        finally
        {
            await s3.DeleteObjectAsync(Bucket, interruptedKey);
            await s3.DeleteObjectAsync(Bucket, stableKey);
        }
    }

    [Fact]
    public async Task StoredObjectsSurviveDatabaseFailureAndMissingObjectCanBeRestoredWithoutDuplicateRegistration()
    {
        var storage = CreateStorage();
        using var s3 = CreateS3Client();
        var scenario = await CreateAndUploadScenarioAsync(storage);
        try
        {
            // Deliberately register before the referenced tournament/run exist. PostgreSQL must
            // reject the graph atomically while the already-committed MinIO objects remain intact.
            await using (var failed = fixture.CreateContext())
            {
                var registration = CreateRegistration(failed, storage);
                await Assert.ThrowsAsync<DbUpdateException>(() => registration.RegisterAsync(
                    scenario.Tournament, scenario.Run, 0, scenario.Prefix, scenario.ManifestKey,
                    scenario.ManifestHash, scenario.Manifest.Length, new MemoryStream(scenario.Manifest), CancellationToken.None));
            }

            Assert.True(await storage.VerifyAsync(scenario.DemoKey, scenario.Demo.Length, scenario.DemoHash, CancellationToken.None));
            Assert.True(await storage.VerifyAsync(scenario.ConsoleKey, scenario.ConsoleLog.Length, scenario.ConsoleHash, CancellationToken.None));
            Assert.True(await storage.VerifyAsync(scenario.NativeKey, scenario.NativeLog.Length, scenario.NativeHash, CancellationToken.None));
            Assert.True(await storage.VerifyAsync(scenario.ManifestKey, scenario.Manifest.Length, scenario.ManifestHash, CancellationToken.None));

            await using (var verifyFailure = fixture.CreateContext())
            {
                Assert.False(await verifyFailure.Set<MapMatch>().AnyAsync(x => x.TournamentId == scenario.Tournament.Id));
            }

            await using (var seed = fixture.CreateContext())
            {
                seed.Users.Add(new ApplicationUser
                {
                    Id = scenario.Tournament.HostUserId,
                    UserName = scenario.Tournament.HostUserId,
                    NormalizedUserName = scenario.Tournament.HostUserId.ToUpperInvariant(),
                    DisplayName = "P1.4 storage recovery test host"
                });
                seed.Add(scenario.Tournament);
                seed.Add(scenario.Run);
                await seed.SaveChangesAsync();
            }

            await using (var retry = fixture.CreateContext())
            {
                var registration = CreateRegistration(retry, storage);
                await registration.RegisterAsync(scenario.Tournament, scenario.Run, 0, scenario.Prefix,
                    scenario.ManifestKey, scenario.ManifestHash, scenario.Manifest.Length,
                    new MemoryStream(scenario.Manifest), CancellationToken.None);
            }

            await AssertRegisteredExactlyOnceAsync(scenario);

            // Simulate out-of-band object loss after registration. Re-registering the manifest
            // must detect the missing object instead of silently accepting the DB row.
            await s3.DeleteObjectAsync(Bucket, scenario.DemoKey);
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await using var missing = fixture.CreateContext();
                await CreateRegistration(missing, storage).RegisterAsync(
                    scenario.Tournament, scenario.Run, 0, scenario.Prefix, scenario.ManifestKey,
                    scenario.ManifestHash, scenario.Manifest.Length, new MemoryStream(scenario.Manifest), CancellationToken.None);
            });

            await AssertRegisteredExactlyOnceAsync(scenario);

            // Restore the exact content-addressed object and retry registration. The existing
            // capture is reused; no second capture or artifact rows are created.
            Assert.False(await storage.StoreAsync(scenario.DemoKey, new MemoryStream(scenario.Demo),
                scenario.Demo.Length, scenario.DemoHash, CancellationToken.None));
            await using (var recovered = fixture.CreateContext())
            {
                await CreateRegistration(recovered, storage).RegisterAsync(
                    scenario.Tournament, scenario.Run, 0, scenario.Prefix, scenario.ManifestKey,
                    scenario.ManifestHash, scenario.Manifest.Length, new MemoryStream(scenario.Manifest), CancellationToken.None);
            }

            await AssertRegisteredExactlyOnceAsync(scenario);
            Assert.True(await storage.VerifyAsync(scenario.DemoKey, scenario.Demo.Length, scenario.DemoHash, CancellationToken.None));
        }
        finally
        {
            await CleanupScenarioAsync(scenario);
            await DeleteObjectsUnderPrefixAsync(s3, scenario.Prefix + "/");
        }
    }

    private async Task CleanupScenarioAsync(Scenario scenario)
    {
        await using var db = fixture.CreateContext();
        var mapMatchIds = await db.Set<MapMatch>()
            .Where(x => x.TournamentId == scenario.Tournament.Id).Select(x => x.Id).ToArrayAsync();
        var revisionIds = await db.Set<MatchAnalysisRevision>()
            .Where(x => mapMatchIds.Contains(x.MapMatchId)).Select(x => x.Id).ToArrayAsync();
        var captureIds = await db.Set<MatchCapture>()
            .Where(x => mapMatchIds.Contains(x.MapMatchId)).Select(x => x.Id).ToArrayAsync();

        await db.Set<MatchRound>().Where(x => revisionIds.Contains(x.AnalysisRevisionId)).ExecuteDeleteAsync();
        await db.Set<MatchPlayerResult>().Where(x => revisionIds.Contains(x.AnalysisRevisionId)).ExecuteDeleteAsync();
        await db.Set<MatchArtifact>().Where(x => captureIds.Contains(x.MatchCaptureId)).ExecuteDeleteAsync();
        await db.Set<MatchAnalysisRevision>().Where(x => mapMatchIds.Contains(x.MapMatchId)).ExecuteDeleteAsync();
        await db.Set<MatchCapture>().Where(x => mapMatchIds.Contains(x.MapMatchId)).ExecuteDeleteAsync();
        await db.Set<MatchAttempt>().Where(x => x.TournamentId == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Set<MatchPlayer>().Where(x => x.TournamentId == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Set<MapMatch>().Where(x => x.TournamentId == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Set<TournamentRun>().Where(x => x.TournamentId == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Set<Tournament>().Where(x => x.Id == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Users.Where(x => x.Id == scenario.Tournament.HostUserId).ExecuteDeleteAsync();
    }

    private static async Task DeleteObjectsUnderPrefixAsync(IAmazonS3 s3, string prefix)
    {
        string? continuationToken = null;
        do
        {
            var page = await s3.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = Bucket,
                Prefix = prefix,
                ContinuationToken = continuationToken
            });
            foreach (var item in page.S3Objects)
                await s3.DeleteObjectAsync(Bucket, item.Key);
            continuationToken = page.IsTruncated == true ? page.NextContinuationToken : null;
        } while (continuationToken is not null);
    }

    private async Task AssertRegisteredExactlyOnceAsync(Scenario scenario)
    {
        await using var db = fixture.CreateContext();
        var mapMatch = await db.Set<MapMatch>().SingleAsync(x => x.TournamentId == scenario.Tournament.Id);
        var capture = await db.Set<MatchCapture>().SingleAsync(x => x.MapMatchId == mapMatch.Id);
        Assert.Equal(scenario.ManifestHash, capture.ManifestSha256);
        Assert.Equal(4, await db.Set<MatchArtifact>().CountAsync(x => x.MatchCaptureId == capture.Id));
        Assert.Single(await db.Set<MatchAnalysisRevision>().Where(x => x.MapMatchId == mapMatch.Id).ToListAsync());
    }

    private static CaptureRegistration CreateRegistration(ApplicationDbContext db, IDemoStorage storage) =>
        new(
            new Repository<MapMatch>(db),
            new Repository<MatchAttempt>(db),
            new Repository<MatchCapture>(db),
            new Repository<MatchArtifact>(db),
            new Repository<MatchAnalysisRevision>(db),
            db,
            storage);

    private static async Task<Scenario> CreateAndUploadScenarioAsync(IDemoStorage storage)
    {
        var host = $"p14-storage-recovery-{Guid.NewGuid():N}";
        var tournament = Tournament.Create(
            host, $"P1.4 storage recovery {Guid.NewGuid():N}", "",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), new TimeOnly(18, 0),
            ["de_dust2"], new MatchConfiguration(rounds: 4, switchAfter: 2), new WarmupConfiguration(enabled: false));
        var run = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, host);
        const string resultsJson = """[{"MapIndex":0,"Alpha":2,"Bravo":2}]""";
        run.Observe("MapComplete", 0, 1, 2, 2, "", resultsJson);
        // Persist the test run without occupying the global active-tournament slot.
        run.Observe("Stopped", 0, 2, 2, 2, "", resultsJson);

        var demoName = $"corleon_{run.Id}_0.dem";
        var demo = Encoding.UTF8.GetBytes("P1.4 synthetic demo payload; not a game recording.");
        var consoleLog = Encoding.UTF8.GetBytes("P1.4 synthetic console log.");
        var nativeLog = Encoding.UTF8.GetBytes("P1.4 synthetic native log.");
        var demoHash = Hash(demo);
        var consoleHash = Hash(consoleLog);
        var nativeHash = Hash(nativeLog);
        var prefix = $"tournaments/{tournament.Id:N}/runs/{run.Id:N}/maps/0";
        var demoKey = $"{prefix}/{demoHash}.dem";
        var consoleKey = $"{prefix}/evidence/{consoleHash}/console.log";
        var nativeKey = $"{prefix}/evidence/{nativeHash}/l0000001.log";

        Assert.False(await storage.StoreAsync(demoKey, new MemoryStream(demo), demo.Length, demoHash, CancellationToken.None));
        Assert.False(await storage.StoreAsync(consoleKey, new MemoryStream(consoleLog), consoleLog.Length, consoleHash, CancellationToken.None));
        Assert.False(await storage.StoreAsync(nativeKey, new MemoryStream(nativeLog), nativeLog.Length, nativeHash, CancellationToken.None));

        var entries = new[]
        {
            new { File = demoName, Bytes = (long)demo.Length, Sha256 = demoHash },
            new { File = "console.log", Bytes = (long)consoleLog.Length, Sha256 = consoleHash },
            new { File = "l0000001.log", Bytes = (long)nativeLog.Length, Sha256 = nativeHash }
        };
        var manifest = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1,
            runId = run.Id,
            outcome = "MapComplete",
            state = new { runId = run.Id, phase = "MapComplete", mapIndex = 0, alpha = 2, bravo = 2, map = "de_dust2", recording = false },
            artifacts = entries
        });
        var manifestHash = Hash(manifest);
        var manifestKey = $"{prefix}/evidence/{manifestHash}/manifest.json";
        Assert.False(await storage.StoreAsync(manifestKey, new MemoryStream(manifest), manifest.Length, manifestHash, CancellationToken.None));

        return new Scenario(tournament, run, prefix, demo, consoleLog, nativeLog, manifest,
            demoHash, consoleHash, nativeHash, manifestHash, demoKey, consoleKey, nativeKey, manifestKey);
    }

    private static MinioDemoStorage CreateStorage()
    {
        var configuration = new ConfigurationManager
        {
            ["Minio:Endpoint"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ENDPOINT"),
            ["Minio:AccessKey"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ACCESS_KEY"),
            ["Minio:SecretKey"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_SECRET_KEY")
        };
        return new MinioDemoStorage(configuration);
    }

    private static AmazonS3Client CreateS3Client() =>
        new(RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ACCESS_KEY"),
            RequiredEnvironment("CORLEONMATCH_TEST_MINIO_SECRET_KEY"),
            new AmazonS3Config
            {
                ServiceURL = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ENDPOINT"),
                ForcePathStyle = true,
                AuthenticationRegion = "us-east-1"
            });

    private static string RequiredEnvironment(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Set {name} to the local Aspire MinIO test endpoint/credential.");

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private sealed record Scenario(
        Tournament Tournament, TournamentRun Run, string Prefix,
        byte[] Demo, byte[] ConsoleLog, byte[] NativeLog, byte[] Manifest,
        string DemoHash, string ConsoleHash, string NativeHash, string ManifestHash,
        string DemoKey, string ConsoleKey, string NativeKey, string ManifestKey);

    private sealed class FailingReadStream(byte[] content, int failAfter) : Stream
    {
        private int _position;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => content.Length;
        public override long Position { get => _position; set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
        public override int Read(Span<byte> buffer)
        {
            if (_position >= failAfter) throw new IOException("Synthetic interrupted upload.");
            var count = Math.Min(Math.Min(buffer.Length, failAfter - _position), content.Length - _position);
            if (count <= 0) return 0;
            content.AsSpan(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(Read(buffer.Span));
        }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            Task.FromResult(Read(buffer, offset, count));
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}