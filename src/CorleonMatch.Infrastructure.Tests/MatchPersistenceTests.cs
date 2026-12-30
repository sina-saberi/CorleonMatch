using Amazon.S3;
using Amazon.S3.Model;
using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application;
using CorleonMatch.Application.Agent.DemoUploads;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Dashboard;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Application.Settings;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Infrastructure.Players;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Players;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Infrastructure.Storage;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Realtime.Contracts.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class MatchPersistenceTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task MissingRunReturnsNoReceiptOrObservationThroughWolverine()
    {
        using var host = Host.CreateDefaultBuilder().AddApplication().ConfigureServices(services =>
        {
            services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(fixture.ConnectionString));
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
            services.AddScoped<IAuthenticationService>(_ => new TestAuth("unknown-run-test"));
            services.AddScoped<CaptureRegistration>();
            services.AddSingleton<IDemoStorage, UnusedDemoStorage>();
        }).Build();
        await host.StartAsync();
        try
        {
            using var scope = host.Services.CreateScope();
            var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            var missingRun = Guid.NewGuid();

            Assert.Null(await bus.InvokeAsync<DemoUploadReceipt?>(new UploadDemoCommand(missingRun, 0, "", 1, Stream.Null)));
            Assert.Null(await bus.InvokeAsync<DemoUploadReceipt?>(new UploadDemoCommand(missingRun, 0, "", 1, Stream.Null, "manifest.json")));
            Assert.Null(await bus.InvokeAsync<TournamentRunState?>(new ObserveTournamentRunCommand(missingRun, "MapComplete", 0, 1, 8, 8, "")));
        }
        finally { await host.StopAsync(); }
    }

    public sealed class UnusedDemoStorage : IDemoStorage
    {
        public Task<bool> StoreAsync(string key, Stream content, long bytes, string sha256, CancellationToken token) => throw new NotSupportedException();
        public Task<bool> VerifyAsync(string key, long bytes, string sha256, CancellationToken token) => throw new NotSupportedException();
    }

    [Fact]
    public async Task ArchiveAndRestoreChangeReportsDashboardCareerAndDelegatedAuditVisibility()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var graph = BuildGraph();
        var tournament = graph.Tournament;
        var human = graph.Players.Single(p => !p.IsBot).UserId;
        graph.Run.Observe("MapComplete", 0, 2, 8, 8, "", """[{"MapIndex":0,"Alpha":8,"Bravo":8}]""");
        graph.Run.Observe("Stopped", 0, 3, 8, 8, "", """[{"MapIndex":0,"Alpha":8,"Bravo":8}]""");
        graph.Revision.Begin(DateTime.UtcNow);
        graph.Revision.Finish(DateTime.UtcNow, "tests/archive.json", "{}");
        AddGraph(db, graph);
        await db.SaveChangesAsync();

        var admin = new TestAuth(tournament.HostUserId, SystemRoles.Administrator);
        var manager = new TestAuth(tournament.HostUserId, "Manager", Permissions.All);
        var tournaments = new Repository<Tournament>(db);
        var runs = new Repository<TournamentRun>(db);
        var players = new Repository<MatchPlayer>(db);
        var maps = new Repository<MapMatch>(db);
        var logs = new Repository<AuditLog>(db);
        var careers = new PlayerCareerQuery(db);
        var token = CancellationToken.None;
        Task<Guid> Act(string action, TestAuth actor) => ApplyTournamentActionHandler.Handle(
            new(tournament.Id, tournament.Version, action), actor, tournaments, logs, runs, db, token);
        Task<AuditLogPage> Audit(TestAuth actor) => GetAuditLogsHandler.Handle(
            new(Search: tournament.Name), actor, logs, new ArchivedSessionIds(db), token);

        async Task CheckVisibility(bool visible)
        {
            var dashboard = await GetDashboardHandler.Handle(new(), admin, new Repository<Player>(db),
                tournaments, runs, players, maps, token);
            Assert.Equal(visible, dashboard.RecentMatches.Any(m => m.TournamentId == tournament.Id));
            var career = await careers.ReadAsync([human], null, token);
            Assert.Equal(visible ? 1 : 0, career.GetValueOrDefault(human)?.Matches ?? 0);
            var history = await GetHistoricalResultsHandler.Handle(new(), admin, tournaments, runs, maps,
                new Repository<MatchAnalysisRevision>(db), players, new Repository<MatchPlayerResult>(db),
                new Repository<MatchRound>(db), new Repository<MatchCapture>(db), new SuccessfulTestExtraction(), token);
            Assert.Equal(visible, history.Matches.Any(m => m.TournamentId == tournament.Id));
            var archive = await GetArchivedSessionsHandler.Handle(new(), admin, tournaments, token);
            Assert.Equal(!visible, archive.Items.Any(item => item.Id == tournament.Id));
        }

        await CheckVisibility(true);
        await Act("archive", manager);
        await CheckVisibility(false);
        Assert.Equal(0, (await Audit(manager)).Total);
        Assert.Equal(1, (await Audit(admin)).Total);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            GetArchivedSessionsHandler.Handle(new(), manager, tournaments, token));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Act("restore", manager));
        await Act("restore", admin);
        await CheckVisibility(true);
        Assert.Equal(2, (await Audit(manager)).Total);
    }

    [Fact]
    public async Task FailedNewRevisionRetainsLastSuccessfulResultSelection()
    {
        await using var db=fixture.CreateContext();
        var graph=BuildGraph();
        graph.Revision.Begin(DateTime.UtcNow);
        graph.Revision.Finish(DateTime.UtcNow,"tests/previous-result.json","{}");
        AddGraph(db,graph);
        var failed=new MatchAnalysisRevision { MapMatchId=graph.MapMatch.Id,MatchCaptureId=graph.Capture.Id,
            InputFingerprint=new string('f',64),ExtractorVersion="test",SchemaVersion=1,PolicyVersion="test",
            CreatedDate=graph.Revision.CreatedDate,CreatedTime=graph.Revision.CreatedTime.Add(TimeSpan.FromSeconds(1)) };
        failed.Begin(DateTime.UtcNow);failed.Fail(DateTime.UtcNow,"{}");db.Add(failed);
        await db.SaveChangesAsync();
        var report=await CorleonMatch.Application.Matches.Results.GetTournamentResultsHandler.ReadAsync(graph.Tournament,
            new Repository<TournamentRun>(db),new Repository<MapMatch>(db),new Repository<MatchAnalysisRevision>(db),
            new Repository<MatchPlayer>(db),new Repository<MatchPlayerResult>(db),new Repository<MatchRound>(db),new SuccessfulTestExtraction(),CancellationToken.None);
        Assert.Equal(graph.Revision.Id,Assert.Single(report.Maps).Analysis!.Id);
        Assert.Equal(AnalysisStatus.Failed,(await db.Set<MatchAnalysisRevision>().SingleAsync(r=>r.Id==failed.Id)).Status);
    }
    [Fact]
    public async Task PersistsCompleteMatchGraphIncludingHumanAndBotPlayers()
    {
        await using var db = fixture.CreateContext();
        var graph = await SeedGraphAsync(db);

        db.ChangeTracker.Clear();

        var players = await db.Set<MatchPlayer>()
            .Where(x => x.MapMatchId == graph.MapMatch.Id)
            .OrderBy(x => x.DisplayName)
            .ToListAsync();
        Assert.Equal(2, players.Count);
        Assert.Contains(players, x => !x.IsBot && x.SteamId64 == "76561198000000001");
        Assert.Contains(players, x => x.IsBot && x.SteamId64 is null);

        Assert.Single(await db.Set<MatchAttempt>().Where(x => x.MapMatchId == graph.MapMatch.Id).ToListAsync());
        Assert.Single(await db.Set<MatchCapture>().Where(x => x.MapMatchId == graph.MapMatch.Id).ToListAsync());
        Assert.Single(await db.Set<MatchArtifact>().Where(x => x.MatchCaptureId == graph.Capture.Id).ToListAsync());
        Assert.Single(await db.Set<MatchAnalysisRevision>().Where(x => x.MapMatchId == graph.MapMatch.Id).ToListAsync());
        Assert.Single(await db.Set<MatchRound>().Where(x => x.AnalysisRevisionId == graph.Revision.Id).ToListAsync());
        Assert.Equal(2, await db.Set<MatchPlayerResult>().CountAsync(x => x.AnalysisRevisionId == graph.Revision.Id));
    }

    [Fact]
    public async Task EnforcesOneSnapshotPlayerPerTournamentParticipantAndMap()
    {
        await using var db = fixture.CreateContext();
        var graph = await SeedGraphAsync(db);
        var original = graph.Players[0];

        db.Add(new MatchPlayer
        {
            MapMatchId = original.MapMatchId,
            TournamentId = original.TournamentId,
            TournamentParticipantId = original.TournamentParticipantId,
            TournamentTeamId = original.TournamentTeamId,
            UserId = original.UserId,
            DisplayName = original.DisplayName + " duplicate",
            IsBot = original.IsBot
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task RejectsArtifactWithUnknownCapture()
    {
        await using var db = fixture.CreateContext();
        db.Add(new MatchArtifact
        {
            MatchCaptureId = Guid.NewGuid(),
            Role = MatchArtifactRole.Demo,
            Ordinal = 0,
            ObjectKey = $"tests/{Guid.NewGuid():N}.dem",
            Bytes = 128,
            Sha256 = new string('a', 64),
            ContentType = "application/octet-stream"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task AnalysisRevisionVersionProvidesOptimisticConcurrency()
    {
        Guid revisionId;
        await using (var seed = fixture.CreateContext())
        {
            var graph = await SeedGraphAsync(seed);
            revisionId = graph.Revision.Id;
        }

        await using var first = fixture.CreateContext();
        await using var second = fixture.CreateContext();
        var firstRevision = await first.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
        var secondRevision = await second.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);

        firstRevision.Begin(DateTime.UtcNow);
        secondRevision.Begin(DateTime.UtcNow.AddSeconds(1));

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChangesRollsBackEntireGraphWhenOneForeignKeyFails()
    {
        await using var db = fixture.CreateContext();
        var graph = BuildGraph();
        AddGraph(db, graph);

        db.Add(new MatchArtifact
        {
            MatchCaptureId = Guid.NewGuid(),
            Role = MatchArtifactRole.Demo,
            Ordinal = 0,
            ObjectKey = $"tests/{Guid.NewGuid():N}.dem",
            Bytes = 128,
            Sha256 = new string('b', 64),
            ContentType = "application/octet-stream"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        await using var verify = fixture.CreateContext();
        Assert.False(await verify.Set<Tournament>().AnyAsync(x => x.Id == graph.Tournament.Id));
        Assert.False(await verify.Set<TournamentRun>().AnyAsync(x => x.Id == graph.Run.Id));
        Assert.False(await verify.Set<MapMatch>().AnyAsync(x => x.Id == graph.MapMatch.Id));
        Assert.False(await verify.Set<MatchCapture>().AnyAsync(x => x.Id == graph.Capture.Id));
        Assert.False(await verify.Set<MatchAnalysisRevision>().AnyAsync(x => x.Id == graph.Revision.Id));
    }

    [Fact]
    public async Task PendingAnalysisJobSurvivesBackendContextRestart()
    {
        Guid revisionId;
        await using (var seed = fixture.CreateContext())
        {
            var graph = await SeedGraphAsync(seed);
            revisionId = graph.Revision.Id;
        }

        // A fresh DbContext represents a restarted backend process. The pending job is
        // discovered from PostgreSQL; no in-memory Wolverine message is required.
        await using var restartedBackend = fixture.CreateContext();
        var revision = await restartedBackend.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
        Assert.Equal(AnalysisStatus.Pending, revision.Status);
        Assert.Equal(0, revision.AttemptCount);
    }

    [Fact]
    public async Task ExpiredProcessingLeaseIsRecoveredAfterRestartAndStopsAfterThreeAttempts()
    {
        Guid revisionId;
        await using (var seed = fixture.CreateContext())
        {
            var graph = await SeedGraphAsync(seed);
            revisionId = graph.Revision.Id;
        }

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            // Backend claims the durable row, persists its lease, then crashes before
            // it can publish a result or mark the job failed.
            await using (var worker = fixture.CreateContext())
            {
                var revision = await worker.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
                revision.Begin(DateTime.UtcNow.AddMinutes(-20));
                await worker.SaveChangesAsync();
            }

            // A later backend instance sees the expired lease and performs recovery.
            await using (var restartedBackend = fixture.CreateContext())
            {
                var revision = await restartedBackend.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
                revision.Recover(DateTime.UtcNow);
                await restartedBackend.SaveChangesAsync();
            }

            await using var verify = fixture.CreateContext();
            var recovered = await verify.Set<MatchAnalysisRevision>().AsNoTracking()
                .SingleAsync(x => x.Id == revisionId);
            Assert.Equal(attempt, recovered.AttemptCount);
            Assert.Equal(attempt < 3 ? AnalysisStatus.Pending : AnalysisStatus.Failed, recovered.Status);
        }
    }

    [Fact]
    public async Task ConcurrentWorkersCannotRecoverTheSameExpiredLeaseTwice()
    {
        Guid revisionId;
        await using (var seed = fixture.CreateContext())
        {
            var graph = await SeedGraphAsync(seed);
            revisionId = graph.Revision.Id;
            graph.Revision.Begin(DateTime.UtcNow.AddMinutes(-20));
            await seed.SaveChangesAsync();
        }

        await using var first = fixture.CreateContext();
        await using var second = fixture.CreateContext();
        var firstRevision = await first.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
        var secondRevision = await second.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
        var now = DateTime.UtcNow;
        firstRevision.Recover(now);
        secondRevision.Recover(now);

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        await using var verify = fixture.CreateContext();
        var recovered = await verify.Set<MatchAnalysisRevision>().AsNoTracking()
            .SingleAsync(x => x.Id == revisionId);
        Assert.Equal(1, recovered.AttemptCount);
        Assert.Equal(AnalysisStatus.Pending, recovered.Status);
    }

    [Fact]
    public async Task HostedDispatcherRecoversExpiredJobAndWolverineProcessesItAfterBackendRestart()
    {
        Guid revisionId;
        await using (var seed = fixture.CreateContext())
        {
            var graph = BuildGraph();
            AddGraph(seed, graph);
            seed.Entry(graph.Round).State = EntityState.Detached;
            foreach(var row in graph.Results) seed.Entry(row).State = EntityState.Detached;
            seed.Add(new MatchArtifact
            {
                MatchCaptureId = graph.Capture.Id,
                Role = MatchArtifactRole.Manifest,
                Ordinal = 0,
                ObjectKey = $"tests/{Guid.NewGuid():N}/manifest.json",
                Bytes = 64,
                Sha256 = new string('f', 64),
                ContentType = "application/json"
            });
            graph.Revision.Begin(DateTime.UtcNow.AddMinutes(-20));
            await seed.SaveChangesAsync();
            revisionId = graph.Revision.Id;
        }

        var builder = Host.CreateDefaultBuilder();
        builder.AddApplication();
        builder.ConfigureServices(services =>
        {
            services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(fixture.ConnectionString));
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IRepository<MatchAnalysisRevision>>(sp =>
                new TargetRevisionRepository(new Repository<MatchAnalysisRevision>(sp.GetRequiredService<ApplicationDbContext>()), revisionId));
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
            services.AddSingleton<IMatchExtraction, SuccessfulTestExtraction>();
            services.AddScoped<CorleonMatch.Application.Matches.Results.TournamentStatisticsPublisher>();
            services.AddHostedService<CorleonMatch.Infrastructure.Telemetry.MatchAnalysisDispatcher>();
        });

        using var host = builder.Build();
        SuccessfulTestExtraction.Calls = 0;
        await host.StartAsync();
        try
        {
            Assert.True(host.Services.GetRequiredService<IMatchExtraction>().Enabled);
            var deadline = DateTime.UtcNow.AddSeconds(25);
            while (DateTime.UtcNow < deadline)
            {
                await using var poll = fixture.CreateContext();
                var status = await poll.Set<MatchAnalysisRevision>().AsNoTracking()
                    .Where(x => x.Id == revisionId).Select(x => x.Status).SingleAsync();
                if (status == AnalysisStatus.Succeeded) break;
                await Task.Delay(250);
            }
        }
        finally
        {
            await host.StopAsync();
        }

        await using var verify = fixture.CreateContext();
        var completed = await verify.Set<MatchAnalysisRevision>().AsNoTracking()
            .SingleAsync(x => x.Id == revisionId);
        Assert.Equal(AnalysisStatus.Succeeded, completed.Status);
        Assert.Equal(2, completed.AttemptCount);
        Assert.Equal("tests/results.json", completed.ResultObjectKey);
        Assert.Equal(1, SuccessfulTestExtraction.Calls);
    }

    [Fact]
    public async Task ResultObjectSurvivesRejectedAnalysisAndNewRevisionCommitsExactlyOnce()
    {
        Guid revisionId;
        Guid validPlayerId;
        await using (var seed = fixture.CreateContext())
        {
            var graph = BuildGraph();
            AddGraph(seed, graph);
            seed.Entry(graph.Round).State = EntityState.Detached;
            foreach (var existingResult in graph.Results)
                seed.Entry(existingResult).State = EntityState.Detached;
            seed.Add(new MatchArtifact
            {
                MatchCaptureId = graph.Capture.Id,
                Role = MatchArtifactRole.Manifest,
                Ordinal = 0,
                ObjectKey = $"tests/{Guid.NewGuid():N}/manifest.json",
                Bytes = 64,
                Sha256 = new string('f', 64),
                ContentType = "application/json"
            });
            await seed.SaveChangesAsync();
            revisionId = graph.Revision.Id;
            validPlayerId = graph.Players[0].Id;
        }

        var storage = CreateTestMinioStorage();
        var extraction = new ResultPublishingTestExtraction(storage, revisionId, validPlayerId);
        try
        {
            // The first extraction publishes its immutable result object, then the relational
            // output is rejected before attaching rows because its player identity is invalid.
            await using (var failedAttempt = fixture.CreateContext())
            {
                await ProcessAnalysisAsync(failedAttempt, revisionId, extraction);
            }

            await using (var afterFailure = fixture.CreateContext())
            {
                var revision = await afterFailure.Set<MatchAnalysisRevision>().AsNoTracking()
                    .SingleAsync(x => x.Id == revisionId);
                Assert.Equal(AnalysisStatus.Failed, revision.Status);
                Assert.Equal(1, revision.AttemptCount);
                Assert.Null(revision.ResultObjectKey);
                Assert.Empty(await afterFailure.Set<MatchRound>().Where(x => x.AnalysisRevisionId == revisionId).ToListAsync());
                Assert.Empty(await afterFailure.Set<MatchPlayerResult>().Where(x => x.AnalysisRevisionId == revisionId).ToListAsync());
            }

            Assert.True(await storage.VerifyAsync(extraction.ResultKey, extraction.ResultBytes.Length,
                extraction.ResultSha256, CancellationToken.None));

            // Validation rejects malformed results before relational attachment. A retry
            // is a fresh immutable revision; the failed revision is preserved.
            await using (var recovery = fixture.CreateContext())
            {
                var source = await recovery.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
                var fresh = new MatchAnalysisRevision { MapMatchId=source.MapMatchId,MatchCaptureId=source.MatchCaptureId,
                    InputFingerprint=new string('f',64),ExtractorVersion=source.ExtractorVersion,SchemaVersion=source.SchemaVersion,
                    PolicyVersion=source.PolicyVersion,CreatedDate=source.CreatedDate,CreatedTime=source.CreatedTime };
                recovery.Add(fresh);await recovery.SaveChangesAsync();revisionId=fresh.Id;
            }

            await using (var retry = fixture.CreateContext())
                await ProcessAnalysisAsync(retry, revisionId, extraction);

            await using var verify = fixture.CreateContext();
            var completed = await verify.Set<MatchAnalysisRevision>().AsNoTracking()
                .SingleAsync(x => x.Id == revisionId);
            Assert.Equal(AnalysisStatus.Succeeded, completed.Status);
            Assert.Equal(1, completed.AttemptCount);
            Assert.Equal(extraction.ResultKey, completed.ResultObjectKey);
            Assert.Single(await verify.Set<MatchRound>().Where(x => x.AnalysisRevisionId == revisionId).ToListAsync());
            Assert.Equal(2, (await verify.Set<MatchPlayerResult>().Where(x => x.AnalysisRevisionId == revisionId).ToListAsync()).Count);
            Assert.Equal(new[] { false, true }, extraction.AlreadyStored);
            Assert.True(await storage.VerifyAsync(extraction.ResultKey, extraction.ResultBytes.Length,
                extraction.ResultSha256, CancellationToken.None));
        }
        finally
        {
            await DeleteTestMinioObjectAsync(extraction.ResultKey);
        }
    }

    [Fact]
    public async Task RealDemoUploadSurvivesRestartAndPublishesDraftAnalysis()
    {
        var demoPath = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_REAL_DEMO")
            ?? throw new InvalidOperationException("Set CORLEONMATCH_TEST_REAL_DEMO to a completed de_dust2 recording.");
        var extractorPath = RequiredEnvironment("CORLEONMATCH_TEST_EXTRACTOR_PATH");
        var extractorHash = RequiredEnvironment("CORLEONMATCH_TEST_EXTRACTOR_SHA256");
        var graph = BuildGraph();
        graph.Run.Observe("MapComplete", 0, 2, 8, 8, "", """[{"MapIndex":0,"Alpha":8,"Bravo":8}]""");
        graph.Run.Observe("Stopped", 0, 3, 8, 8, "", """[{"MapIndex":0,"Alpha":8,"Bravo":8}]""");
        var storage = CreateTestMinioStorage();
        var config = new ConfigurationManager
        {
            ["Telemetry:EnableTrustedDevelopmentExtraction"] = "true",
            ["Telemetry:ExtractorRuntime"] = "wsl",
            ["Telemetry:WslDistribution"] = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_WSL_DISTRIBUTION") ?? "Ubuntu",
            ["Telemetry:ExtractorPath"] = extractorPath,
            ["Telemetry:ExtractorSha256"] = extractorHash,
            ["Minio:Endpoint"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ENDPOINT"),
            ["Minio:AccessKey"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ACCESS_KEY"),
            ["Minio:SecretKey"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_SECRET_KEY")
        };
        var extraction = new CorleonMatch.Infrastructure.Telemetry.MatchExtraction(config,
            new CorleonMatch.Infrastructure.Telemetry.NativeExtractorRunner(config), storage);
        Assert.True(extraction.Enabled);
        var keys = new List<string>();
        Guid revisionId = Guid.Empty;
        try
        {
            await using (var seed = fixture.CreateContext())
            {
                AddGraph(seed, graph);
                seed.Entry(graph.Round).State = EntityState.Detached;
                foreach (var result in graph.Results) seed.Entry(result).State = EntityState.Detached;
                seed.Entry(graph.Revision).State = EntityState.Detached;
                seed.Entry(graph.Artifact).State = EntityState.Detached;
                seed.Entry(graph.Capture).State = EntityState.Detached;
                seed.Entry(graph.Attempt).State = EntityState.Detached;
                await seed.SaveChangesAsync();
            }
            var entries = new List<object>();
            async Task Upload(string? name, byte[] bytes)
            {
                await using var db = fixture.CreateContext();
                var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                var registration = new CaptureRegistration(new Repository<MapMatch>(db),
                    new Repository<MatchAttempt>(db), new Repository<MatchCapture>(db),
                    new Repository<MatchArtifact>(db), new Repository<MatchAnalysisRevision>(db), db, storage);
                var receipt = await DemoUploadHandler.Handle(new UploadDemoCommand(graph.Run.Id, 0, hash, bytes.Length,
                    new MemoryStream(bytes), name), new TestAuth(graph.Tournament.HostUserId),
                    new Repository<TournamentRun>(db), new Repository<Tournament>(db), storage, registration, CancellationToken.None);
                Assert.NotNull(receipt);
                keys.Add(receipt.ObjectKey);
                Assert.True(await storage.VerifyAsync(receipt.ObjectKey, bytes.Length, hash, CancellationToken.None));
                if (name != "manifest.json")
                    entries.Add(new { file = name ?? $"corleon_{graph.Run.Id}_0.dem", bytes = bytes.Length, sha256 = hash });
            }
            await Upload(null, await File.ReadAllBytesAsync(demoPath));
            // Structurally present but empty logs deliberately provide no trusted
            // combat/admission evidence; statistics must remain unknown.
            await Upload("console.log", Encoding.UTF8.GetBytes("\n"));
            await Upload("l0000001.log", Encoding.UTF8.GetBytes("\n"));
            // No trusted server evidence is fabricated for this historical demo.
            var manifest = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
            {
                schemaVersion = 1, runId = graph.Run.Id, outcome = "MapComplete",
                state = new { runId = graph.Run.Id, phase = "MapComplete", mapIndex = 0, alpha = 8, bravo = 8, map = "de_dust2", recording = false },
                artifacts = entries
            });
            await Upload("manifest.json", manifest);
            await Upload("manifest.json", manifest);
            await using (var claim = fixture.CreateContext())
            {
                var revision = await claim.Set<MatchAnalysisRevision>().SingleAsync(x => x.MapMatchId == graph.MapMatch.Id);
                revisionId = revision.Id;
                Assert.Equal(AnalysisStatus.Pending, revision.Status);
                revision.Begin(DateTime.UtcNow.AddMinutes(-20));
                await claim.SaveChangesAsync();
            }
            var builder = Host.CreateDefaultBuilder();
            builder.AddApplication();
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(fixture.ConnectionString));
                services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
                services.AddScoped<IRepository<MatchAnalysisRevision>>(sp =>
                    new TargetRevisionRepository(new Repository<MatchAnalysisRevision>(sp.GetRequiredService<ApplicationDbContext>()), revisionId));
                services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
                services.AddSingleton<IMatchExtraction>(extraction);
                services.AddScoped<CorleonMatch.Application.Matches.Results.TournamentStatisticsPublisher>();
                services.AddHostedService<CorleonMatch.Infrastructure.Telemetry.MatchAnalysisDispatcher>();
            });
            using var host = builder.Build();
            await host.StartAsync();
            try
            {
                var deadline = DateTime.UtcNow.AddSeconds(150);
                while (DateTime.UtcNow < deadline)
                {
                    await using var poll = fixture.CreateContext();
                    var status = await poll.Set<MatchAnalysisRevision>().Where(x => x.Id == revisionId).Select(x => x.Status).SingleAsync();
                    if (status is AnalysisStatus.Succeeded or AnalysisStatus.Failed) break;
                    await Task.Delay(500);
                }
            }
            finally { await host.StopAsync(); }
            await using var verify = fixture.CreateContext();
            var completed = await verify.Set<MatchAnalysisRevision>().SingleAsync(x => x.Id == revisionId);
            Assert.True(completed.Status == AnalysisStatus.Succeeded, completed.DiagnosticsJson);
            Assert.Equal(2, completed.AttemptCount);
            Assert.NotNull(completed.ResultObjectKey);
            keys.Add(completed.ResultObjectKey!);
            var rounds = await verify.Set<MatchRound>().Where(x => x.AnalysisRevisionId == revisionId).ToListAsync();
            Assert.NotEmpty(rounds);
            Assert.All(rounds, x => Assert.False(x.Eligible));
            var players = await verify.Set<MatchPlayerResult>().Where(x => x.AnalysisRevisionId == revisionId).ToListAsync();
            Assert.Equal(2, players.Count);
            Assert.All(players, x => Assert.Null(x.Kills));
            using var s3 = new AmazonS3Client(config["Minio:AccessKey"], config["Minio:SecretKey"],
                new AmazonS3Config { ServiceURL = config["Minio:Endpoint"], ForcePathStyle = true, AuthenticationRegion = "us-east-1" });
            using var resultObject = await s3.GetObjectAsync("corleonmatch-demos", completed.ResultObjectKey);
            using var resultJson = await System.Text.Json.JsonDocument.ParseAsync(resultObject.ResponseStream);
            Assert.Equal(revisionId, resultJson.RootElement.GetProperty("revisionId").GetGuid());
            Assert.Equal(rounds.Count, resultJson.RootElement.GetProperty("rounds").GetArrayLength());
        }
        finally
        {
            foreach (var key in keys.Distinct()) await DeleteTestMinioObjectAsync(key);
        }
    }

    private sealed class TestAuth(string userId, string role = SystemRoles.Player, IReadOnlyList<string>? permissions = null) : IAuthenticationService
    {
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
        public Task<CorleonMatch.Application.Authentication.Models.AuthenticatedUser?> CurrentUserAsync() =>
            Task.FromResult<CorleonMatch.Application.Authentication.Models.AuthenticatedUser?>(new(userId, "Test host", [role])
            {
                GrantedPermissions = permissions ?? (role == SystemRoles.Administrator ? Permissions.All : Permissions.PlayerDefaults)
            });
    }

    private static MinioDemoStorage CreateTestMinioStorage()
    {
        var configuration = new ConfigurationManager
        {
            ["Minio:Endpoint"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ENDPOINT"),
            ["Minio:AccessKey"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ACCESS_KEY"),
            ["Minio:SecretKey"] = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_SECRET_KEY")
        };
        return new MinioDemoStorage(configuration);
    }

    private static async Task DeleteTestMinioObjectAsync(string key)
    {
        using var client = new AmazonS3Client(
            RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ACCESS_KEY"),
            RequiredEnvironment("CORLEONMATCH_TEST_MINIO_SECRET_KEY"),
            new AmazonS3Config
            {
                ServiceURL = RequiredEnvironment("CORLEONMATCH_TEST_MINIO_ENDPOINT"),
                ForcePathStyle = true,
                AuthenticationRegion = "us-east-1"
            });
        await client.DeleteObjectAsync("corleonmatch-demos", key);
    }

    private static string RequiredEnvironment(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Set {name} for the local Aspire MinIO test service.");

    private static Task ProcessAnalysisAsync(ApplicationDbContext db, Guid revisionId, IMatchExtraction extraction) =>
        ProcessMatchAnalysisHandler.Handle(new ProcessMatchAnalysis(revisionId),
            new Repository<MatchAnalysisRevision>(db), new Repository<MatchArtifact>(db),
            new Repository<MatchPlayer>(db), new Repository<MapMatch>(db),
            new Repository<MatchRound>(db), new Repository<MatchPlayerResult>(db),
            db, extraction, CancellationToken.None);

    private sealed class ResultPublishingTestExtraction : IMatchExtraction
    {
        private readonly IDemoStorage _storage;
        private readonly Guid _revisionId;
        private readonly Guid _validPlayerId;
        private int _calls;

        public ResultPublishingTestExtraction(IDemoStorage storage, Guid revisionId, Guid validPlayerId)
        {
            _storage = storage;
            _revisionId = revisionId;
            _validPlayerId = validPlayerId;
        }

        public bool Enabled => true;
        public List<bool> AlreadyStored { get; } = [];
        public byte[] ResultBytes { get; } = Encoding.UTF8.GetBytes("synthetic analysis result");
        public string ResultSha256 => Convert.ToHexString(SHA256.HashData(ResultBytes)).ToLowerInvariant();
        public string ResultKey => $"analysis/{_revisionId:N}/{ResultSha256}.json";

        public async Task<ExtractionResult> ExtractAsync(MatchAnalysisRevision revision, MatchArtifact demo,
            MatchArtifact manifest, IReadOnlyList<MatchArtifact> logs, IReadOnlyList<MatchPlayer> players,
            string settingsJson, CancellationToken token)
        {
            var alreadyStored = await _storage.StoreAsync(ResultKey, new MemoryStream(ResultBytes),
                ResultBytes.Length, ResultSha256, token);
            AlreadyStored.Add(alreadyStored);
            if (!await _storage.VerifyAsync(ResultKey, ResultBytes.Length, ResultSha256, token))
                throw new IOException("Synthetic analysis result failed verification.");

            var invalid = Interlocked.Increment(ref _calls) == 1;
            return new ExtractionResult(ResultKey, "{}",
                [new ExtractedRound(1, 0, 100, 200, true, "Alpha", "Bravo", "Elimination", "{}")],
                players.Select(p => new ExtractedPlayerResult(invalid&&p.Id==_validPlayerId?Guid.NewGuid():p.Id, 1, 1, 0, 0, 1, 100, 2, 1, "{}")).ToArray());
        }
    }

    private sealed class TargetRevisionRepository(
        IRepository<MatchAnalysisRevision> inner, Guid revisionId) : IRepository<MatchAnalysisRevision>
    {
        public Task<MatchAnalysisRevision?> FindAsync(object[] keyValues, CancellationToken cancellationToken = default) =>
            inner.FindAsync(keyValues, cancellationToken);

        public Task<IReadOnlyList<TResult>> ListAsync<TResult>(
            System.Linq.Expressions.Expression<Func<MatchAnalysisRevision, bool>> predicate,
            System.Linq.Expressions.Expression<Func<MatchAnalysisRevision, TResult>> selector,
            Func<IQueryable<MatchAnalysisRevision>, IOrderedQueryable<MatchAnalysisRevision>> orderBy,
            int skip, int take, CancellationToken cancellationToken = default)
        {
            var parameter = predicate.Parameters[0];
            var id = System.Linq.Expressions.Expression.Property(parameter, nameof(MatchAnalysisRevision.Id));
            var target = System.Linq.Expressions.Expression.Equal(id, System.Linq.Expressions.Expression.Constant(revisionId));
            var filtered = System.Linq.Expressions.Expression.Lambda<Func<MatchAnalysisRevision, bool>>(
                System.Linq.Expressions.Expression.AndAlso(predicate.Body, target), parameter);
            return inner.ListAsync(filtered, selector, orderBy, skip, take, cancellationToken);
        }

        public Task<int> CountAsync(System.Linq.Expressions.Expression<Func<MatchAnalysisRevision, bool>> predicate,
            CancellationToken cancellationToken = default) => inner.CountAsync(predicate, cancellationToken);
        public void Add(MatchAnalysisRevision entity) => inner.Add(entity);
        public void Update(MatchAnalysisRevision entity) => inner.Update(entity);
        public void Remove(MatchAnalysisRevision entity) => inner.Remove(entity);
    }

    private sealed class SuccessfulTestExtraction : IMatchExtraction
    {
        public static int Calls;
        public bool Enabled => true;

        public Task<ExtractionResult> ExtractAsync(MatchAnalysisRevision revision, MatchArtifact demo,
            MatchArtifact manifest, IReadOnlyList<MatchArtifact> logs, IReadOnlyList<MatchPlayer> players,
            string settingsJson, CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(new ExtractionResult("tests/results.json", "{}", [], players.Select(p =>
                new ExtractedPlayerResult(p.Id,null,null,null,null,null,null,null,null,"{}")).ToArray()));
        }
    }

    private static async Task<Graph> SeedGraphAsync(ApplicationDbContext db)
    {
        var graph = BuildGraph();
        AddGraph(db, graph);
        await db.SaveChangesAsync();
        return graph;
    }

    private static Graph BuildGraph()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var host = $"host-{suffix}";
        var humanUser = $"human-{suffix}";
        const string botUser = "corleon-bot-01";
        var tournament = Tournament.Create(host, $"Persistence test {suffix}", "",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), new TimeOnly(18, 0), ["de_dust2"]);

        tournament.Join(humanUser);
        tournament.ConfirmParticipation(humanUser);
        tournament.Join(botUser);
        tournament.ConfirmParticipation(botUser);

        var map = tournament.Maps.Single();
        var humanParticipant = tournament.Participants.Single(x => x.UserId == humanUser);
        var botParticipant = tournament.Participants.Single(x => x.UserId == botUser);
        var humanTeam = tournament.TeamMembers.Single(x => x.ParticipantId == humanParticipant.Id);
        var botTeam = tournament.TeamMembers.Single(x => x.ParticipantId == botParticipant.Id);

        var mapMatch = new MapMatch
        {
            TournamentId = tournament.Id,
            TournamentMapId = map.Id,
            MapName = map.MapName,
            SettingsJson = System.Text.Json.JsonSerializer.Serialize(tournament.Configuration,
                new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))
        };
        var run = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, host);
        run.Observe("Stopped", 0, 1, 0, 0, "", "[]");
        var attempt = new MatchAttempt
        {
            MapMatchId = mapMatch.Id,
            TournamentId = tournament.Id,
            TournamentRunId = run.Id,
            AttemptNumber = 1
        };
        attempt.ConfirmCompleted();

        var players = new[]
        {
            new MatchPlayer
            {
                MapMatchId = mapMatch.Id, TournamentId = tournament.Id,
                TournamentParticipantId = humanParticipant.Id, TournamentTeamId = humanTeam.TeamId,
                UserId = humanUser, DisplayName = "Human test player",
                SteamId64 = "76561198000000001", IsBot = false
            },
            new MatchPlayer
            {
                MapMatchId = mapMatch.Id, TournamentId = tournament.Id,
                TournamentParticipantId = botParticipant.Id, TournamentTeamId = botTeam.TeamId,
                UserId = botUser, DisplayName = "Bot test player", IsBot = true
            }
        };

        var capture = new MatchCapture
        {
            MatchAttemptId = attempt.Id,
            MapMatchId = mapMatch.Id,
            ManifestSha256 = new string('c', 64),
            CreatedDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedTime = TimeOnly.FromDateTime(DateTime.UtcNow)
        };
        var artifact = new MatchArtifact
        {
            MatchCaptureId = capture.Id,
            Role = MatchArtifactRole.Demo,
            Ordinal = 0,
            ObjectKey = $"tests/{suffix}/match.dem",
            Bytes = 128,
            Sha256 = new string('d', 64),
            ContentType = "application/octet-stream"
        };
        var revision = new MatchAnalysisRevision
        {
            MatchCaptureId = capture.Id,
            MapMatchId = mapMatch.Id,
            InputFingerprint = new string('e', 64),
            ExtractorVersion = "test",
            SchemaVersion = 1,
            PolicyVersion = "test",
            CreatedDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedTime = TimeOnly.FromDateTime(DateTime.UtcNow)
        };
        var round = new MatchRound
        {
            AnalysisRevisionId = revision.Id,
            Sequence = 1,
            Segment = 0,
            StartTick = 100,
            EndTick = 500,
            Eligible = true,
            CounterTerroristTeam = TeamSide.Alpha,
            Winner = TeamSide.Bravo,
            Reason = "Elimination",
            ProvenanceJson = "{}"
        };
        var results = players.Select(player => new MatchPlayerResult
        {
            AnalysisRevisionId = revision.Id,
            MapMatchId = mapMatch.Id,
            MatchPlayerId = player.Id,
            EligibleRounds = 1,
            Kills = 1,
            Deaths = 0,
            Assists = 0,
            Headshots = 1,
            EffectiveEnemyDamage = 100,
            EligibleShots = 2,
            EnemyHitShots = 1,
            CoverageJson = "{}"
        }).ToArray();

        return new Graph(tournament, mapMatch, run, attempt, players, capture, artifact, revision, round, results);
    }

    private static void AddGraph(ApplicationDbContext db, Graph graph)
    {
        var hostId = graph.Tournament.HostUserId;
        db.Users.Add(new ApplicationUser
        {
            Id = hostId,
            UserName = hostId,
            NormalizedUserName = hostId.ToUpperInvariant(),
            DisplayName = "Persistence test host"
        });
        var humanId = graph.Players.Single(x => !x.IsBot).UserId;
        db.Set<Player>().Add(Player.Human(humanId, "Human test player"));

        db.Add(graph.Tournament);
        db.Add(graph.Run);
        db.Add(graph.MapMatch);
        db.Add(graph.Attempt);
        db.AddRange(graph.Players);
        db.Add(graph.Capture);
        db.Add(graph.Artifact);
        db.Add(graph.Revision);
        db.Add(graph.Round);
        db.AddRange(graph.Results);
    }

    private sealed record Graph(Tournament Tournament, MapMatch MapMatch, TournamentRun Run,
        MatchAttempt Attempt, MatchPlayer[] Players, MatchCapture Capture, MatchArtifact Artifact,
        MatchAnalysisRevision Revision, MatchRound Round, MatchPlayerResult[] Results);
}
