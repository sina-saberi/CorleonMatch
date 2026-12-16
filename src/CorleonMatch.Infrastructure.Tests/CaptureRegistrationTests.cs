using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Application.Agent.DemoUploads;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.ValueObjects;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class CaptureRegistrationTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task RejectsInvalidManifestIdentityArtifactsAndSizeBudgetsBeforePersisting()
    {
        var scenario = await CreateScenarioAsync();
        try
        {
            var storage = new TestStorage();
            var invalidManifests = new[]
            {
                CreateManifest(scenario, schemaVersion: 2),
                CreateManifest(scenario, rootRunId: Guid.NewGuid()),
                CreateManifest(scenario, stateRunId: Guid.NewGuid()),
                CreateManifest(scenario, outcome: "Stopped"),
                CreateManifest(scenario, phase: "Stopped"),
                CreateManifest(scenario, recording: true),
                CreateManifest(scenario, map: "de_inferno"),
                CreateManifest(scenario, alpha: 1, bravo: 3),
                CreateManifest(scenario, artifacts:
                [
                    Demo(scenario), Log("console.log"), Log("console.log"), Log("l0000001.log")
                ]),
                CreateManifest(scenario, artifacts:
                [
                    Demo(scenario), new ManifestArtifact("console.log", 64, "not-a-sha256"), Log("l0000001.log")
                ]),
                CreateManifest(scenario, artifacts:
                [
                    Demo(scenario), Log("../console.log"), Log("l0000001.log")
                ]),
                CreateManifest(scenario, artifacts:
                [
                    Demo(scenario), new ManifestArtifact("console.log", DemoUploadHandler.MaxLogBytes + 1, HashOf('c')),
                    Log("l0000001.log")
                ]),
                CreateManifest(scenario, artifacts:
                [
                    Demo(scenario), new ManifestArtifact("console.log", DemoUploadHandler.MaxLogBytes, HashOf('c')),
                    new ManifestArtifact("l0000001.log", DemoUploadHandler.MaxLogBytes, HashOf('b')),
                    new ManifestArtifact("l0000002.log", 1, HashOf('a'))
                ]),
                CreateManifest(scenario, artifacts: [Log("console.log"), Log("l0000001.log")])
            };

            foreach (var manifest in invalidManifests)
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    RegisterAsync(scenario, manifest, storage));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                RegisterAsync(scenario, CreateManifest(scenario), storage, mapIndex: 1));

            await using var verify = fixture.CreateContext();
            var mapIds = await verify.Set<MapMatch>().Where(x => x.TournamentId == scenario.Tournament.Id)
                .Select(x => x.Id).ToArrayAsync();
            Assert.Empty(mapIds);
            Assert.Empty(await verify.Set<MatchAttempt>().Where(x => x.TournamentId == scenario.Tournament.Id).ToListAsync());
            Assert.Empty(await verify.Set<MatchCapture>().Where(x => mapIds.Contains(x.MapMatchId)).ToListAsync());
            Assert.Empty(await verify.Set<MatchAnalysisRevision>().Where(x => mapIds.Contains(x.MapMatchId)).ToListAsync());
        }
        finally
        {
            await CleanupScenarioAsync(scenario);
        }
    }

    [Fact]
    public async Task RequiresManifestAndEveryReferencedObjectThenRegistersExactlyOnce()
    {
        var scenario = await CreateScenarioAsync();
        try
        {
            var manifest = CreateManifest(scenario);
            var manifestHash = Hash(manifest);
            var manifestKey = GetManifestKey(scenario, manifestHash);
            var demo = Demo(scenario);
            var demoKey = $"{scenario.Prefix}/{demo.Sha256}.dem";
            var storage = new TestStorage();

            storage.MissingKey = manifestKey;
            await Assert.ThrowsAsync<InvalidOperationException>(() => RegisterAsync(scenario, manifest, storage));

            storage.MissingKey = demoKey;
            await Assert.ThrowsAsync<InvalidOperationException>(() => RegisterAsync(scenario, manifest, storage));

            storage.MissingKey = null;
            await RegisterAsync(scenario, manifest, storage);
            await RegisterAsync(scenario, manifest, storage);

            await using var verify = fixture.CreateContext();
            var mapMatch = await verify.Set<MapMatch>().SingleAsync(x => x.TournamentId == scenario.Tournament.Id);
            var attempt = await verify.Set<MatchAttempt>().SingleAsync(x => x.MapMatchId == mapMatch.Id);
            var capture = await verify.Set<MatchCapture>().SingleAsync(x => x.MatchAttemptId == attempt.Id);
            Assert.Equal(manifestHash, capture.ManifestSha256);
            Assert.Equal(CaptureIntegrity.Complete, capture.Integrity);
            Assert.Equal(4, await verify.Set<MatchArtifact>().CountAsync(x => x.MatchCaptureId == capture.Id));
            Assert.Single(await verify.Set<MatchAnalysisRevision>().Where(x => x.MapMatchId == mapMatch.Id).ToListAsync());
            Assert.Single(await verify.Set<MapMatch>().Where(x => x.TournamentId == scenario.Tournament.Id).ToListAsync());
            Assert.Single(await verify.Set<MatchAttempt>().Where(x => x.TournamentId == scenario.Tournament.Id).ToListAsync());
        }
        finally
        {
            await CleanupScenarioAsync(scenario);
        }
    }

    private async Task<Scenario> CreateScenarioAsync()
    {
        var hostId = $"p17-manifest-{Guid.NewGuid():N}";
        var tournament = Tournament.Create(
            hostId, $"P1.7 manifest validation {Guid.NewGuid():N}", "",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), new TimeOnly(18, 0),
            ["de_dust2"], new MatchConfiguration(rounds: 4, switchAfter: 2),
            new WarmupConfiguration(enabled: false));
        var run = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, hostId);
        const string resultsJson = """[{"MapIndex":0,"Alpha":2,"Bravo":2}]""";
        run.Observe("MapComplete", 0, 1, 2, 2, "", resultsJson);
        run.Observe("Stopped", 0, 2, 2, 2, "", resultsJson);

        await using var db = fixture.CreateContext();
        db.Users.Add(new ApplicationUser
        {
            Id = hostId,
            UserName = hostId,
            NormalizedUserName = hostId.ToUpperInvariant(),
            DisplayName = "P1.7 manifest validation test host"
        });
        db.Add(tournament);
        db.Add(run);
        await db.SaveChangesAsync();

        return new Scenario(tournament, run,
            $"tournaments/{tournament.Id:N}/runs/{run.Id:N}/maps/0");
    }

    private static byte[] CreateManifest(
        Scenario scenario,
        int schemaVersion = 1,
        Guid? rootRunId = null,
        Guid? stateRunId = null,
        string outcome = "MapComplete",
        string phase = "MapComplete",
        int mapIndex = 0,
        int alpha = 2,
        int bravo = 2,
        string map = "de_dust2",
        bool recording = false,
        ManifestArtifact[]? artifacts = null)
    {
        var document = new ManifestDocument(
            schemaVersion,
            rootRunId ?? scenario.Run.Id,
            outcome,
            new ManifestState(stateRunId ?? scenario.Run.Id, phase, mapIndex, alpha, bravo, map, recording),
            artifacts ?? [Demo(scenario), Log("console.log"), Log("l0000001.log")]);
        return JsonSerializer.SerializeToUtf8Bytes(document, Json);
    }

    private static ManifestArtifact Demo(Scenario scenario) =>
        new($"corleon_{scenario.Run.Id}_0.dem", 128, HashOf('d'));

    private static ManifestArtifact Log(string file) =>
        new(file, 64, HashOf(file.StartsWith("console", StringComparison.Ordinal) ? 'c' : 'b'));

    private static string HashOf(char value) => new(value, 64);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string GetManifestKey(Scenario scenario, string hash) =>
        $"{scenario.Prefix}/evidence/{hash}/manifest.json";

    private async Task RegisterAsync(Scenario scenario, byte[] manifest, TestStorage storage, int mapIndex = 0)
    {
        var hash = Hash(manifest);
        var key = GetManifestKey(scenario, hash);
        await using var db = fixture.CreateContext();
        using var content = new MemoryStream(manifest);
        await CreateRegistration(db, storage).RegisterAsync(
            scenario.Tournament, scenario.Run, mapIndex, scenario.Prefix, key, hash,
            manifest.Length, content, CancellationToken.None);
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

    private async Task CleanupScenarioAsync(Scenario scenario)
    {
        await using var db = fixture.CreateContext();
        var mapIds = await db.Set<MapMatch>().Where(x => x.TournamentId == scenario.Tournament.Id)
            .Select(x => x.Id).ToArrayAsync();
        var captureIds = await db.Set<MatchCapture>().Where(x => mapIds.Contains(x.MapMatchId))
            .Select(x => x.Id).ToArrayAsync();
        await db.Set<MatchArtifact>().Where(x => captureIds.Contains(x.MatchCaptureId)).ExecuteDeleteAsync();
        await db.Set<MatchAnalysisRevision>().Where(x => mapIds.Contains(x.MapMatchId)).ExecuteDeleteAsync();
        await db.Set<MatchCapture>().Where(x => mapIds.Contains(x.MapMatchId)).ExecuteDeleteAsync();
        await db.Set<MatchAttempt>().Where(x => x.TournamentId == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Set<MapMatch>().Where(x => x.TournamentId == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Set<TournamentRun>().Where(x => x.Id == scenario.Run.Id).ExecuteDeleteAsync();
        await db.Set<Tournament>().Where(x => x.Id == scenario.Tournament.Id).ExecuteDeleteAsync();
        await db.Users.Where(x => x.Id == scenario.Tournament.HostUserId).ExecuteDeleteAsync();
    }

    private sealed class TestStorage : IDemoStorage
    {
        public string? MissingKey { get; set; }
        public Task<bool> StoreAsync(string key, Stream content, long bytes, string sha256, CancellationToken token) =>
            throw new NotSupportedException();
        public Task<bool> VerifyAsync(string key, long bytes, string sha256, CancellationToken token) =>
            Task.FromResult(!string.Equals(key, MissingKey, StringComparison.Ordinal));
    }

    private sealed record Scenario(Tournament Tournament, TournamentRun Run, string Prefix);
    private sealed record ManifestDocument(int SchemaVersion, Guid RunId, string Outcome, ManifestState State, ManifestArtifact[] Artifacts);
    private sealed record ManifestState(Guid RunId, string Phase, int MapIndex, int Alpha, int Bravo, string Map, bool Recording);
    private sealed record ManifestArtifact(string File, long Bytes, string Sha256);
}