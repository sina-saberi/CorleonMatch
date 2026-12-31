using CorleonMatch.Application;
using CorleonMatch.Application.Agent.Handlers;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Players.Commands;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Application.Players.Queries;
using CorleonMatch.Application.Settings;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Telegram;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Realtime.Contracts.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

[CollectionDefinition("Account and admission", DisableParallelization = true)]
public sealed class AccountAdmissionCollection;

[Collection("Account and admission")]
public sealed class PlayerAccountTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task TournamentWarmupUsesOfficialOrderForLegacyRequestsAndStoredMaps()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var host = new ApplicationUser();
        db.Users.Add(host);
        db.Add(Player.Human(host.Id, "Warmup test host"));
        await db.SaveChangesAsync();

        var authentication = new TestAuthentication { Actor = new(host.Id, "Warmup test host", [SystemRoles.Administrator]) };
        var players = new Repository<Player>(db);
        var tournaments = new Repository<Tournament>(db);
        var audit = new Repository<AuditLog>(db);
        var date = new DateOnly(2099, 1, 1);
        var time = new TimeOnly(15, 0);
        var id = await CreateTournamentHandler.Handle(new(host.Id, "Warmup order", "", date, time,
            ["de_dust2", "de_inferno"], 10, 16, 8, 180, 30, 5, 35, 800,
            true, true, false, false, ["aim_warmup"], ["glock"], []), authentication, players, tournaments, audit, db, default);

        async Task<AgentTournamentDetail> ReadDetail()
        {
            var detail = await GetAgentTournamentHandler.Handle(new(id), authentication, tournaments,
                new Repository<ConnectedAccount>(db), new Repository<TournamentRun>(db), new AgentPlayerNames(db), default);
            return Assert.IsType<AgentTournamentDetail>(detail);
        }

        var created = await ReadDetail();
        Assert.Equal(["de_dust2", "de_inferno"], created.Maps.Select(m => m.Name));
        Assert.True(created.Warmup.BeforeEveryMap);
        Assert.All(created.Maps, map => { Assert.True(map.WarmupEnabled); Assert.Null(map.WarmupMapName); });

        var stored = (await tournaments.FindAsync([id]))!;
        db.Entry(stored.Warmup).Property(w => w.BeforeEveryMap).CurrentValue = false;
        db.Entry(stored.Maps[0]).Property(m => m.WarmupMapName).CurrentValue = "aim_warmup";
        db.Entry(stored.Maps[1]).Property(m => m.WarmupEnabled).CurrentValue = false;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var legacy = await ReadDetail();
        Assert.True(legacy.Warmup.BeforeEveryMap);
        Assert.All(legacy.Maps, map => { Assert.True(map.WarmupEnabled); Assert.Null(map.WarmupMapName); });

        await UpdateTournamentHandler.Handle(new(id, legacy.Tournament.Version, new(host.Id, "Warmup order", "", date, time,
            ["de_inferno", "de_dust2"], 10, 16, 8, 180, 30, 5, 35, 800,
            true, true, false, false, ["aim_warmup"], ["glock"], [], [], [])), authentication, players, tournaments, audit, db, default);
        var edited = await ReadDetail();
        Assert.Equal(["de_inferno", "de_dust2"], edited.Maps.Select(m => m.Name));
        Assert.All(edited.Maps, map => { Assert.True(map.WarmupEnabled); Assert.Null(map.WarmupMapName); });
    }

    [Fact]
    public async Task AvatarSurvivesFreshScopesAndReplacementWithoutAllowingUnauthorizedWrites()
    {
        var authentication = new TestAuthentication { Actor = new("avatar-administrator", "Administrator", [SystemRoles.Administrator]) };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = fixture.ConnectionString,
            ["Minio:Endpoint"] = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_MINIO_ENDPOINT"),
            ["Minio:AccessKey"] = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_MINIO_ACCESS_KEY"),
            ["Minio:SecretKey"] = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_MINIO_SECRET_KEY")
        }).Build();
        var storage = new AvatarTestStorage(new CorleonMatch.Infrastructure.Storage.MinioPlayerAvatarStorage(configuration));
        using var host = Host.CreateDefaultBuilder().AddApplication().ConfigureServices(services =>
        {
            services.AddInfrastructure(configuration);
            services.AddSingleton<IAuthenticationService>(authentication);
            services.AddSingleton<CorleonMatch.Application.Players.Interfaces.IPlayerAvatarStorage>(storage);
        }).Build();
        await IdentitySetup.InitializeAsync(host.Services, configuration);
        await host.StartAsync();
        try
        {
            async Task<T> Read<T>(object command)
            {
                using var scope = host.Services.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync<T>(command);
            }
            async Task Send(object command)
            {
                using var scope = host.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(command);
            }
            var userName = "avatar-test-" + Guid.NewGuid().ToString("N");
            var player = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Avatar test", userName, null, SystemRoles.Player));
            authentication.Actor = new(player.Id, "Avatar test", [SystemRoles.Player]);
            Assert.Null((await Read<PlayerProfile>(new GetPlayerProfileQuery(player.Id))).AvatarUrl);
            var save = new UpdatePlayerCommand(player.Id, "Avatar test", userName, null, null, null, PlayerAvatarImageTests.Png);
            await Send(save);
            var initial = await Read<PlayerProfile>(new GetPlayerProfileQuery(player.Id));
            Assert.StartsWith($"/api/players/{player.Id}/avatar?version=", initial.AvatarUrl);
            var catalog = await Read<IReadOnlyList<PlayerCatalogItem>>(new GetPlayerCatalogQuery());
            Assert.Equal(initial.AvatarUrl, catalog.Single(p => p.Id == player.Id).AvatarUrl);
            Assert.All(catalog.Where(p => p.IsBot), p => Assert.Null(p.AvatarUrl));
            Assert.Equal(PlayerAvatarImageTests.Png, (await Read<PlayerAvatarImage>(new GetPlayerAvatarQuery(player.Id, null))).Content);
            await Send(save);
            var replaced = await Read<PlayerProfile>(new GetPlayerProfileQuery(player.Id));
            Assert.NotEqual(initial.AvatarUrl, replaced.AvatarUrl);
            Assert.Equal(replaced.AvatarUrl,
                (await Read<IReadOnlyList<PlayerCatalogItem>>(new GetPlayerCatalogQuery())).Single(p => p.Id == player.Id).AvatarUrl);
            var previousVersion = initial.AvatarUrl!.Split("version=")[1];
            await Assert.ThrowsAsync<KeyNotFoundException>(() => Read<PlayerAvatarImage>(new GetPlayerAvatarQuery(player.Id, previousVersion)));
            await Send(save with { Avatar = null, DisplayName = "Renamed avatar test" });
            Assert.Equal(replaced.AvatarUrl, (await Read<PlayerProfile>(new GetPlayerProfileQuery(player.Id))).AvatarUrl);
            storage.FailWrites = true;
            await Assert.ThrowsAsync<IOException>(() => Send(save));
            Assert.Equal(replaced.AvatarUrl, (await Read<PlayerProfile>(new GetPlayerProfileQuery(player.Id))).AvatarUrl);
            storage.FailWrites = false;
            authentication.Actor = new("outsider", "Outsider", []);
            var writes = storage.Writes;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(save));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<PlayerAvatarImage>(new GetPlayerAvatarQuery(player.Id, null)));
            Assert.Equal(writes, storage.Writes);
            authentication.Actor = null;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<PlayerAvatarImage>(new GetPlayerAvatarQuery(player.Id, null)));
        }
        finally { await host.StopAsync(); }
    }

    private sealed class AvatarTestStorage(CorleonMatch.Application.Players.Interfaces.IPlayerAvatarStorage inner)
        : CorleonMatch.Application.Players.Interfaces.IPlayerAvatarStorage
    {
        public bool FailWrites { get; set; }
        public int Writes { get; private set; }
        public Task StoreAsync(string key, PlayerAvatarImage image, CancellationToken token)
        {
            if (FailWrites) throw new IOException("Isolated storage failure.");
            Writes++;
            return inner.StoreAsync(key, image, token);
        }
        public Task<byte[]?> ReadAsync(string key, CancellationToken token) => inner.ReadAsync(key, token);
    }

    [Fact]
    public async Task GameAdmissionBindsOnlyReadyUnlinkedPlayersAndPreservesEarlierMaps()
    {
        var administrator = new AuthenticatedUser("test-administrator", "Administrator", [SystemRoles.Administrator]);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = fixture.ConnectionString
        }).Build();
        using var host = Host.CreateDefaultBuilder().ConfigureServices(services => services.AddInfrastructure(configuration)).Build();
        await IdentitySetup.InitializeAsync(host.Services, configuration);
        var suffix = Guid.NewGuid().ToString("N");
        var hostName = "admission-host-" + suffix;
        var playerName = "admission-player-" + suffix;
        var outsiderName = "admission-outsider-" + suffix;
        var knownId = (76561197960265728UL + (uint)Random.Shared.Next(1, int.MaxValue)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var newId = (76561197960265728UL + (uint)Random.Shared.Next(1, int.MaxValue)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        PlayerPasswordReceipt operatorAccount, playerAccount, outsider;
        Guid tournamentId, firstMap, secondMap, runId;
        using (var scope = host.Services.CreateScope())
        {
            var service = scope.ServiceProvider;
            var accounts = service.GetRequiredService<CorleonMatch.Application.Players.Interfaces.IPlayerAccountService>();
            operatorAccount = await accounts.CreateAsync("Host", hostName, null, SystemRoles.Player, administrator, default);
            playerAccount = await accounts.CreateAsync("Joining player", playerName, null, SystemRoles.Player, administrator, default);
            outsider = await accounts.CreateAsync("Outsider", outsiderName, null, SystemRoles.Player, administrator, default);
            var userManager = service.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var receipt in new[] { operatorAccount, playerAccount, outsider })
            {
                var user = (await userManager.FindByIdAsync(receipt.Id))!;
                user.MustChangePassword = false;
                Assert.True((await userManager.UpdateAsync(user)).Succeeded);
            }
            var db = service.GetRequiredService<ApplicationDbContext>();
            var now = DateTime.UtcNow;
            db.ConnectedAccounts.Add(ConnectedAccount.LinkLanGame(operatorAccount.Id, knownId, DateOnly.FromDateTime(now), TimeOnly.FromDateTime(now)));
            var tournament = Tournament.Create(operatorAccount.Id, "In-game admission", "", DateOnly.FromDateTime(now), new(12, 0), ["de_dust2", "de_nuke"]);
            tournament.Join(operatorAccount.Id); tournament.ConfirmParticipation(operatorAccount.Id);
            tournament.Join(playerAccount.Id); tournament.ConfirmParticipation(playerAccount.Id);
            tournament.Start(operatorAccount.Id, false);
            db.Add(tournament);
            await db.SaveChangesAsync();
            await service.GetRequiredService<MatchRosterSnapshot>().FreezeAsync(tournament, default);
            var run = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, operatorAccount.Id);
            run.Observe("Warmup", 0, 1, 0, 0, "", "[]");
            run.Observe("Live", 0, 2, 0, 0, "", "[]");
            run.Observe("MapComplete", 0, 3, tournament.Configuration.Rounds, 0, "", "[]");
            run.Observe("Warmup", 1, 4, 0, 0, "", "[]");
            db.Add(run);
            await db.SaveChangesAsync();
            tournamentId = tournament.Id;
            firstMap = tournament.Maps.OrderBy(m => m.Order).First().Id;
            secondMap = tournament.Maps.OrderBy(m => m.Order).Last().Id;
            runId = run.Id;
        }
        var actor = new AuthenticatedUser(operatorAccount.Id, "Host", [SystemRoles.Player]);
        var request = new CreateGameAdmissionTicket(runId, 1, newId);
        string ticket;
        try
        {
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var authentication = new TestAuthentication { Actor = administrator };
                var tournaments = services.GetRequiredService<IRepository<Tournament>>();
                var accounts = services.GetRequiredService<IRepository<ConnectedAccount>>();
                var runs = services.GetRequiredService<IRepository<TournamentRun>>();
                var names = services.GetRequiredService<IAgentPlayerNames>();
                var webDetail = await GetAgentTournamentHandler.Handle(new(tournamentId),
                    authentication, tournaments, accounts, runs, names, default);
                Assert.Equal("Joining player", webDetail!.Roster.Single(p => p.UserId == playerAccount.Id).DisplayName);
                var gameRoster = new GetAgentTournamentQuery(tournamentId, UseGameNames: true);
                var hostDetail = await GetAgentTournamentHandler.Handle(gameRoster,
                    authentication, tournaments, accounts, runs, names, default);
                Assert.Equal(playerName, hostDetail!.Roster.Single(p => p.UserId == playerAccount.Id).DisplayName);
                Assert.Equal("Joining player", hostDetail.Participants.Single(p => p.UserId == playerAccount.Id).DisplayName);

                authentication.Actor = new(outsider.Id, "Outsider", [SystemRoles.Player])
                {
                    GrantedPermissions = [Permissions.Tournaments.View]
                };
                var viewerDetail = await GetAgentTournamentHandler.Handle(gameRoster,
                    authentication, tournaments, accounts, runs, names, default);
                Assert.Equal("Joining player", viewerDetail!.Roster.Single(p => p.UserId == playerAccount.Id).DisplayName);

                var admissions = scope.ServiceProvider.GetRequiredService<IGameAdmissionService>();
                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => admissions.CreateAsync(request, administrator, default));
                await Assert.ThrowsAsync<InvalidOperationException>(() => admissions.CreateAsync(request with { GameId = knownId }, actor, default));
                ticket = (await admissions.CreateAsync(request, actor, default)).Ticket;
            }
            async Task<GameAdmissionResult> Complete(string name, string password)
            {
                using var scope = host.Services.CreateScope();
                var http = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
                http.HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = scope.ServiceProvider };
                try { return await scope.ServiceProvider.GetRequiredService<IGameAdmissionService>().CompleteAsync(new(ticket, name, password), default); }
                finally { http.HttpContext = null; }
            }
            Assert.False((await Complete(playerName, "incorrect-test-password")).Linked);
            Assert.False((await Complete(outsiderName, outsider.Password)).Linked);
            Assert.True((await Complete(playerName, playerAccount.Password)).Linked);
            Assert.False((await Complete(playerName, playerAccount.Password)).Linked);
            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var maps = await db.Set<MapMatch>().Where(m => m.TournamentId == tournamentId).ToArrayAsync();
                var snapshots = await db.Set<MatchPlayer>().Where(p => p.TournamentId == tournamentId).ToArrayAsync();
                Assert.All(snapshots.Where(p => p.UserId == operatorAccount.Id), p => Assert.Equal(knownId, p.SteamId64));
                Assert.Null(snapshots.Single(p => p.UserId == playerAccount.Id && p.MapMatchId == maps.Single(m => m.TournamentMapId == firstMap).Id).SteamId64);
                Assert.Equal(newId, snapshots.Single(p => p.UserId == playerAccount.Id && p.MapMatchId == maps.Single(m => m.TournamentMapId == secondMap).Id).SteamId64);
                Assert.Equal(newId, (await db.ConnectedAccounts.SingleAsync(a => a.UserId == playerAccount.Id && a.Provider == ConnectedAccountProvider.LanGame)).ExternalId);
                Assert.Empty(await db.Set<GameAdmissionTicket>().Where(t => t.RunId == runId).ToArrayAsync());
                var run = await db.Set<TournamentRun>().FindAsync(runId);
                run!.Observe("Live", 1, 5, 0, 0, "", "[]");
                await db.SaveChangesAsync();
                await Assert.ThrowsAsync<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<IGameAdmissionService>().CreateAsync(request, actor, default));
            }
        }
        finally
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var run = await db.Set<TournamentRun>().FindAsync(runId);
            if (run?.ActiveSlot == 1) run.Observe("Stopped", run.MapIndex, run.Sequence + 1, run.Alpha, run.Bravo, "", run.ResultsJson);
            var tournament = await db.Set<Tournament>().FindAsync(tournamentId);
            if (tournament?.Status == TournamentStatus.Ongoing) tournament.Abort(operatorAccount.Id, false);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task TelegramButtonsUseVerifiedAccountAndExistingParticipationRules()
    {
        var administrator = new AuthenticatedUser("test-administrator", "Administrator", [SystemRoles.Administrator]);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = fixture.ConnectionString,
            ["Telegram:BotToken"] = "12345:offline_test_token_1234567890",
            ["Telegram:ChatId"] = "-100123456"
        }).Build();
        var bot = new OfflineTelegramBot();
        using var host = Host.CreateDefaultBuilder().ConfigureServices(services =>
        {
            services.AddInfrastructure(configuration);
            services.AddSingleton<ITelegramBotClient>(bot);
        }).Build();
        await IdentitySetup.InitializeAsync(host.Services, configuration);
        string userId;
        Guid tournamentId;
        string code;
        TelegramConfiguration config;
        using (var scope = host.Services.CreateScope())
        {
            var service = scope.ServiceProvider;
            var account = await service.GetRequiredService<CorleonMatch.Application.Players.Interfaces.IPlayerAccountService>()
                .CreateAsync("Telegram player", $"telegram-{Guid.NewGuid():N}", null, SystemRoles.Player, administrator, default);
            userId = account.Id;
            var userManager = service.GetRequiredService<UserManager<ApplicationUser>>();
            var linkedUser = (await userManager.FindByIdAsync(userId))!;
            linkedUser.MustChangePassword = false;
            Assert.True((await userManager.UpdateAsync(linkedUser)).Succeeded);
            await service.GetRequiredService<ITelegramSettingsService>().SaveAsync(new(true, false, null, false, true, false, false), administrator, default);
            var db = service.GetRequiredService<ApplicationDbContext>();
            var tournament = Tournament.Create(userId, "Telegram readiness", "", DateOnly.FromDateTime(DateTime.UtcNow), new(12, 0), ["de_dust2"]);
            db.Add(tournament);
            await db.SaveChangesAsync();
            tournamentId = tournament.Id;
            config = scope.ServiceProvider.GetRequiredService<TelegramConnection>().Resolve((await db.Set<TelegramConfiguration>().FindAsync(TelegramConfiguration.SingletonId))!);
            var receipt = await service.GetRequiredService<ITelegramLinkService>().BeginAsync(userId, default);
            code = new Uri(receipt.Url).Query.Split('=')[1];
            Assert.Equal(48, code.Length);
            var ticket = await db.Set<TelegramLinkTicket>().FindAsync(userId);
            Assert.NotNull(ticket);
            Assert.DoesNotContain(code, ticket!.CodeHash);
        }
        try
        {
            async Task Process(object update)
            {
                using var scope = host.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(config, JsonSerializer.SerializeToElement(update), default);
            }
            using (var scope = host.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<TelegramTournamentPublisher>().PublishAsync(config, default);
            int messageId;
            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var message = await db.Set<TelegramTournamentMessage>().SingleAsync(x => x.TournamentId == tournamentId);
                messageId = Assert.IsType<int>(message.MessageId);
                Assert.Null(message.PollId);
            }
            var announcement = bot.Calls.Last(call => call.Method == "sendMessage").Payload;
            Assert.Contains("کی پایه‌ست؟", announcement.GetProperty("text").GetString());
            var buttons = announcement.GetProperty("reply_markup").GetProperty("inline_keyboard")[0];
            Assert.Equal("tournament:ready", buttons[0].GetProperty("callback_data").GetString());
            Assert.Equal("tournament:withdraw", buttons[1].GetProperty("callback_data").GetString());

            var telegramId = DateTime.UtcNow.Ticks % 1_000_000_000L + 1_000_000_000L;
            var offset = config.NextUpdateId + 100;
            Task Press(long updateId, string action, int postedId) => Process(new
            {
                update_id = updateId,
                callback_query = new
                {
                    id = updateId.ToString(),
                    data = "tournament:" + action,
                    from = new { id = telegramId },
                    message = new { message_id = postedId, chat = new { id = -100123456L } }
                }
            });

            await Press(offset, "ready", messageId);
            var rejection = bot.Calls.Last(call => call.Method == "answerCallbackQuery").Payload;
            Assert.True(rejection.GetProperty("show_alert").GetBoolean());
            Assert.Contains("وصل کن", rejection.GetProperty("text").GetString());
            using (var scope = host.Services.CreateScope())
                Assert.Empty((await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Set<Tournament>().SingleAsync(t => t.Id == tournamentId)).Participants);
            await Process(new { update_id = offset + 1, message = new { chat = new { id = telegramId, type = "private" }, from = new { id = telegramId, username = "player" }, text = "/start " + code } });
            await Press(offset + 2, "ready", messageId + 99);
            Assert.True(bot.Calls.Last(call => call.Method == "answerCallbackQuery").Payload.GetProperty("show_alert").GetBoolean());
            await Press(offset + 3, "ready", messageId);
            Assert.False(bot.Calls.Last(call => call.Method == "answerCallbackQuery").Payload.GetProperty("show_alert").GetBoolean());
            using (var scope = host.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<TelegramTournamentPublisher>().PublishAsync(config, default);
            Assert.Contains("آماده: ۱", bot.Calls.Last(call => call.Method == "editMessageText").Payload.GetProperty("text").GetString());

            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Assert.Equal(ParticipantStatus.Ready, (await db.Set<Tournament>().SingleAsync(t => t.Id == tournamentId)).Participants.Single().Status);
                Assert.Null(await db.Set<TelegramLinkTicket>().FindAsync(userId));
            }
            await Press(offset + 4, "withdraw", messageId);
            await Press(offset + 3, "ready", messageId);
            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Assert.Equal(ParticipantStatus.Withdrawn, (await db.Set<Tournament>().SingleAsync(t => t.Id == tournamentId)).Participants.Single().Status);
                await scope.ServiceProvider.GetRequiredService<ITelegramLinkService>().UnlinkAsync(userId, default);
                Assert.Empty(await db.ConnectedAccounts.Where(a => a.UserId == userId).ToArrayAsync());
            }
            using (var scope = host.Services.CreateScope())
            {
                var service = scope.ServiceProvider;
                await service.GetRequiredService<ITelegramSettingsService>().SaveAsync(new(true, false, null, true, true, true, true), administrator, default);
                var db = service.GetRequiredService<ApplicationDbContext>();
                var tournament = await db.Set<Tournament>().SingleAsync(t => t.Id == tournamentId);
                tournament.Join(userId); tournament.ConfirmParticipation(userId);
                tournament.Join("corleon-bot-01"); tournament.ConfirmParticipation("corleon-bot-01");
                tournament.Start(userId, false);
                var run = TournamentRun.Claim(Guid.NewGuid(), tournamentId, userId);
                run.Observe("Warmup", 0, 1, 0, 0, "", "[]");
                run.Observe("Live", 0, 2, 0, 0, "", "[]");
                var rounds = tournament.Configuration.Rounds;
                var scores = JsonSerializer.Serialize(new[] { new { MapIndex = 0, Alpha = rounds, Bravo = 0 } });
                run.Observe("MapComplete", 0, 3, rounds, 0, "", scores);
                run.Observe("Completed", 0, 4, rounds, 0, "", scores);
                tournament.Complete(userId, false);
                db.Add(run);
                var now = DateTime.UtcNow;
                var report = new TournamentStatisticsReport("test", [Guid.NewGuid()], [], [],
                    [new("mvp", [new(userId, "Telegram player")], new(1, "Complete", "Complete"))], [], new(1, "Complete", "Complete"),
                    [new(tournament.Maps.Single().Id, "de_dust2", [])]);
                db.Add(new TournamentStatisticsSnapshot { Id = Guid.NewGuid().ToString("N"), TournamentId = tournamentId, FormulaVersion = "test",
                    ReportJson = JsonSerializer.Serialize(report), CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now) });
                await db.SaveChangesAsync();
                config = scope.ServiceProvider.GetRequiredService<TelegramConnection>().Resolve((await db.Set<TelegramConfiguration>().FindAsync(TelegramConfiguration.SingletonId))!);
            }
            using (var scope = host.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<TelegramTournamentPublisher>().PublishAsync(config, default);
            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var message = await db.Set<TelegramTournamentMessage>().SingleAsync(m => m.TournamentId == tournamentId);
                Assert.Empty(bot.Calls.Last(call => call.Method == "editMessageText").Payload.GetProperty("reply_markup").GetProperty("inline_keyboard").EnumerateArray());
                Assert.NotNull(message.MessageId);
                Assert.NotNull(message.ResultsMessageId);
                Assert.NotNull(message.HighlightsMessageId);
            }
        }
        finally
        {
            using var scope = host.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ITelegramSettingsService>().SaveAsync(new(false, false, null, true, true, true, true), administrator, default);
        }
    }

    private sealed class OfflineTelegramBot : ITelegramBotClient
    {
        public List<(string Method, JsonElement Payload)> Calls { get; } = [];
        private int messageId = Random.Shared.Next(10_000_000, 1_000_000_000);
        public string ProtectToken(string token) => "offline-protected";
        public Task<JsonElement?> SendAsync(TelegramConfiguration config, string text, CancellationToken token) => CallAsync(config, "sendMessage", new { text }, token);
        public Task<JsonElement?> CallAsync(TelegramConfiguration config, string method, object arguments, CancellationToken token)
        {
            Calls.Add((method, JsonSerializer.SerializeToElement(arguments)));
            var id = Interlocked.Increment(ref messageId);
            object result = method switch
            {
                "getMe" => new { username = "offline_bot" },
                _ => new { message_id = id }
            };
            return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(result));
        }
    }

    [Fact]
    public async Task ProfileAndAccountOperationsUseStoredIdentitiesAndEnforcePermissions()
    {
        var administrator = new AuthenticatedUser("test-administrator", "Administrator", [SystemRoles.Administrator]);
        var authentication = new TestAuthentication { Actor = administrator };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = fixture.ConnectionString,
            ["Telegram:BotToken"] = "12345:offline_test_token_1234567890",
            ["Telegram:ChatId"] = "-100123456"
        }).Build();
        using var host = Host.CreateDefaultBuilder().AddApplication().ConfigureServices(services =>
        {
            services.AddInfrastructure(configuration);
            services.AddSingleton<IAuthenticationService>(authentication);
        }).Build();
        await IdentitySetup.InitializeAsync(host.Services, configuration);
        await host.StartAsync();
        try
        {
            async Task<T> Read<T>(object command)
            {
                using var scope = host.Services.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync<T>(command);
            }
            async Task Send(object command)
            {
                using var scope = host.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(command);
            }
            var userName = $"profile-test-{Guid.NewGuid():N}";
            var created = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Initial player", userName, null, SystemRoles.Player));
            var bot = await Read<PlayerProfile>(new GetPlayerProfileQuery("corleon-bot-01"));
            Assert.True(bot.IsBot);
            Assert.Null(bot.Account);
            Assert.Equal(userName, (await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).Account!.UserName);

            authentication.Actor = new("other-player", "Other", [SystemRoles.Player]);
            Assert.Null((await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).Account);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<PlayerPasswordReceipt>(new ResetPlayerPasswordCommand(created.Id)));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new DeletePlayerCommand(created.Id)));

            authentication.Actor = new(created.Id, "Initial player", [SystemRoles.Player]);
            Assert.Equal(created.Id, (await Read<PlayerProfile>(new GetPlayerProfileQuery("me"))).Id);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new UpdatePlayerCommand(created.Id, "Escalation", userName, null, SystemRoles.Administrator, null)));
            var replacementUserName = userName + "-renamed";
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new UpdatePlayerCommand(created.Id, "Initial player", replacementUserName, null, null, null)));
            await Send(new UpdatePlayerCommand(created.Id, "Renamed player", userName, "test@example.invalid", null, null));
            var renamed = await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id));
            Assert.Equal("Renamed player", renamed.DisplayName);
            Assert.Equal(userName, renamed.Account!.UserName);

            authentication.Actor = administrator;
            var reset = await Read<PlayerPasswordReceipt>(new ResetPlayerPasswordCommand(created.Id));
            using (var scope = host.Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var account = (await users.FindByIdAsync(created.Id))!;
                Assert.True(account.MustChangePassword);
                Assert.True(await users.CheckPasswordAsync(account, reset.Password));
                Assert.False(await users.CheckPasswordAsync(account, created.Password));
            }
            await Send(new UpdatePlayerCommand(created.Id, "Renamed player", replacementUserName, "test@example.invalid", SystemRoles.Administrator, true));
            var updated = (await Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id))).Account!;
            Assert.Equal(replacementUserName, updated.UserName);
            Assert.True(updated.IsDisabled);
            Assert.Contains(SystemRoles.Administrator, updated.Roles);
            authentication.Actor = new(created.Id, "Renamed player", [SystemRoles.Administrator]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Send(new DeletePlayerCommand(created.Id)));
            authentication.Actor = administrator;
            await Send(new DeletePlayerCommand(created.Id));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => Read<PlayerProfile>(new GetPlayerProfileQuery(created.Id)));
            var log = await Read<AuditLogPage>(new GetAuditLogsQuery(PageSize: 5, Search: "Renamed player", Action: "deleted", Resource: "player"));
            Assert.NotEmpty(log.Items);
            Assert.All(log.Items, entry =>
            {
                Assert.Equal("deleted", entry.Action);
                Assert.DoesNotContain(created.Password, entry.Before ?? "");
                Assert.DoesNotContain(reset.Password, entry.Before ?? "");
            });
            authentication.Actor = new("other-player", "Other", [SystemRoles.Player]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<AuditLogPage>(new GetAuditLogsQuery()));
            authentication.Actor = administrator;

            var roleCatalog = await Read<RoleSettingsCatalog>(new GetRoleSettings());
            var playerRole = roleCatalog.Roles.Single(r => r.Name == SystemRoles.Player);
            await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new DeleteRoleSettings(playerRole.Id)));
            var customName = $"Test-{Guid.NewGuid():N}";
            await Assert.ThrowsAsync<ArgumentException>(() => Read<RoleSettingsItem>(new SaveRoleSettings(null,
                new(customName, "", ["unknown.permission"]))));
            var custom = await Read<RoleSettingsItem>(new SaveRoleSettings(null, new(customName, "Test", [Permissions.Tournaments.View])));
            var customUser = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Custom player", userName + "-custom", null, customName));
            Assert.Equal(1, (await Read<RoleSettingsCatalog>(new GetRoleSettings())).Roles.Single(r => r.Id == custom.Id).MemberCount);
            await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new DeleteRoleSettings(custom.Id)));
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var users = services.GetRequiredService<UserManager<ApplicationUser>>();
                var account = (await users.FindByIdAsync(customUser.Id))!;
                Assert.True(account.MustChangePassword);
                account.MustChangePassword = false;
                Assert.True((await users.ChangePasswordAsync(account, customUser.Password, "Test-changed-password1!")).Succeeded);
                var claims = await services.GetRequiredService<SignInManager<ApplicationUser>>().CreateUserPrincipalAsync(account);
                var http = services.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
                http.HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { User = claims };
                try
                {
                    var identity = ActivatorUtilities.CreateInstance<IdentityService>(services);
                    authentication.Actor = await identity.CurrentUserAsync();
                    Assert.NotNull(authentication.Actor);
                    Assert.True(authentication.Actor!.HasPermission(Permissions.Tournaments.View));
                    Assert.False(authentication.Actor.HasPermission(Permissions.Players.View));
                    await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<RoleSettingsCatalog>(new GetRoleSettings()));
                    await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<IReadOnlyList<PlayerCatalogItem>>(new GetPlayerCatalogQuery()));
                }
                finally { http.HttpContext = null; }
            }
            authentication.Actor = administrator;
            var unrestricted = await Read<RoleSettingsItem>(new SaveRoleSettings(custom.Id, new(customName, "Full grants", Permissions.All)));
            Assert.Equal(Permissions.All.Order(), unrestricted.Permissions.Order());
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var users = services.GetRequiredService<UserManager<ApplicationUser>>();
                var account = (await users.FindByIdAsync(customUser.Id))!;
                var db = services.GetRequiredService<ApplicationDbContext>();
                authentication.Actor = await IdentityService.DescribeAsync(account, users, db);
                Assert.DoesNotContain(SystemRoles.Administrator, authentication.Actor.Roles);
                Assert.All(Permissions.All, p => Assert.True(authentication.Actor.HasPermission(p)));
                Assert.NotEmpty((await Read<RoleSettingsCatalog>(new GetRoleSettings())).Roles);
                await Read<AuditLogPage>(new GetAuditLogsQuery());
                await Read<PlayerPasswordReceipt>(new ResetPlayerPasswordCommand(customUser.Id));
            }
            authentication.Actor = administrator;
            await Send(new UpdatePlayerCommand(customUser.Id, "Custom player", userName + "-custom", null, SystemRoles.Player, null));
            var changedRole = await Read<RoleSettingsItem>(new SaveRoleSettings(custom.Id, new(customName, "Updated", [Permissions.Reports.View])));
            Assert.Equal(new[] { Permissions.Reports.View }, changedRole.Permissions);
            await Send(new DeleteRoleSettings(custom.Id));
            await Send(new DeletePlayerCommand(customUser.Id));
            Assert.NotEmpty((await Read<AuditLogPage>(new GetAuditLogsQuery(Search: customName, Resource: "role"))).Items);

            const string fakeBotToken = "12345:offline_test_token_1234567890";
            string? storedTelegramToken;
            using (var scope = host.Services.CreateScope())
                storedTelegramToken = (await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
                    .Set<TelegramConfiguration>().FindAsync(TelegramConfiguration.SingletonId))?.ProtectedBotToken;
            var telegram = await Read<TelegramSettingsView>(new SaveTelegramSettings(new(false, false, null, true, true, true, false)));
            Assert.True(telegram.TokenConfigured);
            Assert.False(telegram.Highlights);
            Assert.Equal("-100123456", telegram.ChatId);
            using (var scope = host.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var persisted = await context.Set<TelegramConfiguration>().FindAsync(TelegramConfiguration.SingletonId);
                Assert.NotNull(persisted);
                Assert.Equal(storedTelegramToken, persisted.ProtectedBotToken);
            }
            var telegramAudit = await Read<AuditLogPage>(new GetAuditLogsQuery(Resource: "telegram"));
            Assert.NotEmpty(telegramAudit.Items);
            Assert.All(telegramAudit.Items, entry => Assert.DoesNotContain(fakeBotToken, (entry.Before ?? "") + (entry.After ?? "")));
            authentication.Actor = new("other-player", "Other", [SystemRoles.Player]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read<TelegramSettingsView>(new GetTelegramSettings()));
            authentication.Actor = administrator;
            telegram = await Read<TelegramSettingsView>(new SaveTelegramSettings(new(false, false, null, true, true, true, true)));
            Assert.True(telegram.TokenConfigured);
            telegram = await Read<TelegramSettingsView>(new SaveTelegramSettings(new(false, false, null, true, true, true, true)));
            Assert.True(telegram.TokenConfigured);
            using (var scope = host.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var persisted = await context.Set<TelegramConfiguration>().FindAsync(TelegramConfiguration.SingletonId);
                Assert.NotNull(persisted);
                Assert.Equal(storedTelegramToken, persisted.ProtectedBotToken);
            }

            var referenced = await Read<PlayerPasswordReceipt>(new CreatePlayerCommand("Host player", userName + "-host", null, SystemRoles.Player));
            using (var scope = host.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                context.Add(Tournament.Create(referenced.Id, "Profile history", "Test", DateOnly.FromDateTime(DateTime.UtcNow), new TimeOnly(12, 0), ["de_dust2"]));
                await context.SaveChangesAsync();
            }
            await Assert.ThrowsAsync<InvalidOperationException>(() => Send(new DeletePlayerCommand(referenced.Id)));
            Assert.Equal(referenced.Id, (await Read<PlayerProfile>(new GetPlayerProfileQuery(referenced.Id))).Id);
        }
        finally { await host.StopAsync(); }
    }

    private sealed class TestAuthentication : IAuthenticationService
    {
        public AuthenticatedUser? Actor { get; set; }
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult(Actor);
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }
}
