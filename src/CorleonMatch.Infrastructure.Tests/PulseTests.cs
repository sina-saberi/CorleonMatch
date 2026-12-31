using System.Text.Json;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Pulse.Models;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Application.Pulse;
using CorleonMatch.Domain.Pulse.Entities;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Infrastructure.Persistence.Migrations;
using CorleonMatch.Infrastructure.Pulse;
using CorleonMatch.Infrastructure.Telegram;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class PulseTests
{
    private static PulsePost Poll(DateTime now, bool changes = true) => PulsePost.Draft("a", "poll", "Question?", PulseContent.Plain("Summary").Json, "Summary", true, true, true, changes, ["Yes", "No"], null, null, now);

    [Fact]
    public async Task RealWolverineHandlersEnforcePermissionsAndPersistLifecycleAndVotes()
    {
        await using var fixture = await PulseDatabase.CreateAsync();
        var auth = new PulseAuthentication();
        using var host = Host.CreateDefaultBuilder().AddApplication().ConfigureServices(services => {
            services.AddScoped<ApplicationDbContext>(_ => fixture.Context());
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
            services.AddScoped<IPulseQueries, PulseQueries>(); services.AddSingleton<IAuthenticationService>(auth);
        }).Build();
        await host.StartAsync();
        try
        {
            async Task<T> Call<T>(object message) { using var scope = host.Services.CreateScope(); return await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync<T>(message); }
            var editor = new PulseEditor("poll", "Handler poll", PulseContent.Plain("Rich summary").Json, true, false, true, false, ["Yes", "No"], null, null, null);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Call<PulseViewerPage>(new GetPulseViewers(Guid.NewGuid())));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Call<int>(new MarkAllPulsesRead()));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Call<Guid>(new SavePulse(null, editor)));
            auth.Actor = new("a", "Admin", [SystemRoles.Administrator]);
            var id = await Call<Guid>(new SavePulse(null, editor));
            var draft = await Call<PulseView>(new GetPulse(id, true)); Assert.Equal("draft", draft.Status);
            await Call<Guid>(new ManagePulse(id, draft.Version, "publish"));
            auth.Actor = new("b", "Player", [SystemRoles.Player]);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Call<PulseViewerPage>(new GetPulseViewers(id)));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Call<PulseView>(new GetPulse(id, true)));
            var inbox = await Call<PulseInbox>(new GetPulseInbox()); Assert.Single(inbox.Items); Assert.Single(inbox.Automatic);
            Assert.Equal(1, await Call<int>(new MarkAllPulsesRead()));
            Assert.Equal(0, (await Call<PulseInbox>(new GetPulseInbox())).Unseen);
            Assert.Equal(0, await Call<int>(new MarkAllPulsesRead()));
            await Call<Guid>(new ObservePulse(id, true));
            await Call<Guid>(new VotePulse(id, inbox.Items[0].Answers[0].Id));
            await Assert.ThrowsAsync<InvalidOperationException>(() => Call<Guid>(new VotePulse(id, inbox.Items[0].Answers[1].Id)));
            var saved = await Call<PulseView>(new GetPulse(id)); Assert.True(saved.Dismissed); Assert.Equal(1, saved.Votes);
            Assert.Empty((await Call<PulseInbox>(new GetPulseInbox())).Automatic);
            auth.Actor = new("a", "Admin", [SystemRoles.Administrator]);
            Assert.Single((await Call<PulseViewerPage>(new GetPulseViewers(id))).Items);
            await Assert.ThrowsAsync<ArgumentException>(() => Call<PulseViewerPage>(new GetPulseViewers(id, -1)));
            await Assert.ThrowsAsync<ArgumentException>(() => Call<PulseViewerPage>(new GetPulseViewers(id, PageSize: 51)));
            await Call<Guid>(new ManagePulse(id, saved.Version, "archive"));
            var archived = await Call<PulseView>(new GetPulse(id, true));
            await Assert.ThrowsAsync<InvalidOperationException>(() => Call<Guid>(new ManagePulse(id, archived.Version, "restore")));
        }
        finally { await host.StopAsync(); }
    }

    [Fact]
    public void PollLifecycleProtectsOptionsAndVersionAndExpiresVoting()
    {
        var now = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
        var post = Poll(now);
        var oldVersion = post.Version;
        post.Publish(DateOnly.FromDateTime(now.AddHours(1)), TimeOnly.FromDateTime(now.AddHours(1)), now);
        Assert.Equal("scheduled", post.Status); Assert.False(post.CanVote(now));
        Assert.Throws<InvalidOperationException>(() => post.RequireVersion(oldVersion));
        post.Advance(now.AddHours(1)); Assert.True(post.CanVote(now.AddHours(1)));
        Assert.Throws<InvalidOperationException>(() => post.Edit("poll", "Changed", "{}", "", true, false, false, false, ["A", "B"], null, null, now));
        post.Transition("close", now.AddHours(2)); Assert.False(post.CanVote(now.AddHours(2))); Assert.True(post.IsVisible(now.AddHours(2)));
        post.Transition("archive", now.AddHours(2)); Assert.False(post.IsVisible(now.AddHours(2)));
    }

    [Theory]
    [InlineData("Yes", "yes")]
    [InlineData("", "No")]
    public void PollAnswersMustBeDistinctAndNonempty(string first, string second) => Assert.Throws<ArgumentException>(() =>
        PulsePost.Draft("a", "poll", "Question", "{}", "", true, false, false, false, [first, second], null, null, DateTime.UtcNow));

    [Fact]
    public void RichTextRejectsExecutableMarkupAndLinksAndPreservesFormatting()
    {
        var content = PulseContent.Parse("{\"type\":\"doc\",\"content\":[{\"type\":\"paragraph\",\"content\":[{\"type\":\"text\",\"text\":\"Hello\",\"marks\":[{\"type\":\"bold\"}]}]}]}");
        Assert.Equal("Hello", content.Text); Assert.Contains("bold", content.Json);
        Assert.Equal(2000, PulseContent.Plain(new string('x', 2000)).Text.Length);
        Assert.Throws<ArgumentException>(() => PulseContent.Parse("{\"type\":\"doc\",\"content\":[{\"type\":\"script\"}]}"));
        Assert.Throws<ArgumentException>(() => PulseContent.Parse("{\"type\":\"doc\",\"content\":[{\"type\":\"paragraph\",\"content\":[{\"type\":\"text\",\"text\":\"X\",\"marks\":[false]}]}]}"));
        Assert.Throws<ArgumentException>(() => PulseContent.Parse("{\"type\":\"doc\",\"content\":[{\"type\":\"paragraph\",\"content\":[{\"type\":\"text\",\"text\":\"X\",\"marks\":[{\"type\":\"link\",\"attrs\":{\"href\":\"javascript:alert(1)\"}}]}]}]}"));
    }

    [Fact]
    public async Task NewMigrationRunsOnSqliteAndVotesAndReadStateSharePersistentIdentity()
    {
        await using var fixture = await PulseDatabase.CreateAsync();
        await using var db = fixture.Context();
        var post = Poll(DateTime.UtcNow.AddMinutes(-1)); post.Publish(null, null, DateTime.UtcNow.AddMinutes(-1));
        db.Add(post); await db.SaveChangesAsync();
        var actor = new AuthenticatedUser("a", "A", []);
        var posts = new Repository<PulsePost>(db); var votes = new Repository<PulseVote>(db);
        await VotePulseHandler.ApplyAsync(new(post.Id, post.Options[0].Id), actor, "website", posts, votes, db, default);
        await VotePulseHandler.ApplyAsync(new(post.Id, post.Options[0].Id), actor, "telegram", posts, votes, db, default);
        Assert.Equal(1, await db.Set<PulseVote>().CountAsync());
        await VotePulseHandler.ApplyAsync(new(post.Id, post.Options[1].Id), actor, "telegram", posts, votes, db, default);
        Assert.Equal(1, await db.Set<PulseVote>().CountAsync());
        var state = PulseUserState.Create(post.Id, "a"); state.Observe(true, DateTime.UtcNow); db.Add(state); await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var queries = new PulseQueries(db);
        var detail = await queries.DetailAsync(post.Id, "a", true, default);
        Assert.True(detail.Seen); Assert.True(detail.Dismissed); Assert.Equal(post.Options[1].Id, detail.AnswerId);
        Assert.Equal(1, detail.Votes); Assert.Equal(1, detail.Views); Assert.Equal(1, detail.WebsiteVotes); Assert.Equal(0, detail.TelegramVotes);
        Assert.Empty((await queries.InboxAsync("a", default)).Automatic);
        Assert.Single((await queries.InboxAsync("b", default)).Automatic);
        Assert.Equal(1, (await queries.CatalogAsync("a", true, "Question", "poll", "live", false, 0, 8, default)).Total);
        var wrong = PulseVote.Create(post.Id, "b", Guid.NewGuid(), "website", DateTime.UtcNow);
        db.Add(wrong); await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task ConcurrentFirstVotesRollbackAndClosingPreventsLateVotes()
    {
        await using var fixture = await PulseDatabase.CreateAsync();
        await using var first = fixture.Context(); await using var second = fixture.Context();
        var post = Poll(DateTime.UtcNow); post.Publish(null, null, DateTime.UtcNow); first.Add(post); await first.SaveChangesAsync();
        var competing = await second.Set<PulsePost>().SingleAsync(p => p.Id == post.Id);
        post.SerializeVote(); first.Add(PulseVote.Create(post.Id, "a", post.Options[0].Id, "website", DateTime.UtcNow)); await first.SaveChangesAsync();
        competing.SerializeVote(); second.Add(PulseVote.Create(post.Id, "b", post.Options[1].Id, "telegram", DateTime.UtcNow));
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
        Assert.Equal(1, await first.Set<PulseVote>().CountAsync());
        post.Transition("close", DateTime.UtcNow); await first.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => VotePulseHandler.ApplyAsync(new(post.Id, post.Options[0].Id), new("b", "B", []), "website", new Repository<PulsePost>(first), new Repository<PulseVote>(first), first, default));
    }

    [Fact]
    public async Task SystemBroadcastsAreRecordedAndEditExistingMessagesWithoutResending()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var bot = new OfflinePulseBot(); var service = Publisher(db, bot); var config = Configuration();
        var tournament = Guid.NewGuid(); var key = $"tournament:{tournament:N}:announcement";
        Assert.Equal(41, await service.PublishSystemAsync(config, key, tournament, "Tournament", "Ready?", "{\"inline_keyboard\":[]}", 41, default));
        await service.PublishSystemAsync(config, key, tournament, "Tournament", "Ready?", "{\"inline_keyboard\":[]}", 41, default);
        Assert.Single(bot.Calls); Assert.Equal("editMessageText", bot.Calls[0].Method);
        await service.PublishSystemAsync(config, key, tournament, "Tournament", "Ready count changed", "{\"inline_keyboard\":[]}", 41, default);
        Assert.Equal(2, bot.Calls.Count); Assert.DoesNotContain(bot.Calls, c => c.Method == "sendMessage"); Assert.Equal(1, await db.Set<PulsePost>().CountAsync());
        config.SetProtectedBotToken("reprotected", "offline_bot");
        await service.DispatchAsync(config, default); Assert.Equal(2, bot.Calls.Count);
        config.ConfigureDestination(-456, null);
        await service.DispatchAsync(config, default); Assert.Equal(2, bot.Calls.Count);
        await service.PublishSystemAsync(config, key, tournament, "Tournament", "Ready count changed", "{\"inline_keyboard\":[]}", null, default);
        Assert.Equal("sendMessage", bot.Calls[^1].Method); Assert.Equal(-456, bot.Calls[^1].Payload.GetProperty("chat_id").GetInt64());
        Assert.Equal(2, await db.Set<PulseDelivery>().CountAsync());
    }

    [Fact]
    public async Task AmbiguousSendDoesNotRetryWithoutConfirmationAndCallbackFitsTelegramLimit()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var post = Poll(DateTime.UtcNow); post.Publish(null, null, DateTime.UtcNow); db.Add(post); await db.SaveChangesAsync();
        var bot = new OfflinePulseBot { Uncertain = true }; var service = Publisher(db, bot); var config = Configuration();
        await service.DispatchAsync(config, default); await service.DispatchAsync(config, default);
        Assert.Single(bot.Calls);
        var delivery = await db.Set<PulseDelivery>().SingleAsync(); Assert.Equal("uncertain", delivery.Status);
        Assert.Throws<InvalidOperationException>(() => delivery.Retry(false, DateTime.UtcNow));
        Assert.Equal("live", post.Status); Assert.True(post.IsVisible(DateTime.UtcNow));
        var callback = bot.Calls[0].Payload.GetProperty("reply_markup").GetProperty("inline_keyboard")[0][0].GetProperty("callback_data").GetString()!;
        Assert.InRange(System.Text.Encoding.UTF8.GetByteCount(callback), 1, 64);
        Assert.StartsWith("pulse:vote:", callback);
        delivery.Retry(true, DateTime.UtcNow); await db.SaveChangesAsync(); bot.Uncertain = false;
        await service.DispatchAsync(config, default); Assert.Equal("sent", delivery.Status); Assert.Equal(2, bot.Calls.Count);
    }

    private static PulsePublicationService Publisher(ApplicationDbContext db, ITelegramBotClient bot, TimeProvider? clock = null) => new(db, bot, new ConfigurationBuilder().Build(), NullLogger<PulsePublicationService>.Instance, clock);

    [Fact]
    public async Task ViewerListUsesUniqueReadStatesAndReturnsOnlyNamesAndFirstReadTimes()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var now = DateTime.UtcNow.AddHours(-1);
        var post = Poll(now); post.Publish(null, null, now);
        var other = Poll(now); other.Publish(null, null, now);
        db.AddRange(post, other); await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("INSERT INTO \"AspNetUsers\" (\"Id\", \"DisplayName\") VALUES ('c', 'Unread user'); UPDATE \"AspNetUsers\" SET \"DisplayName\"='سینا' WHERE \"Id\"='a';");
        var first = PulseUserState.Create(post.Id, "a"); first.Observe(false, now);
        var second = PulseUserState.Create(post.Id, "b"); second.Observe(true, now.AddMinutes(5));
        var unread = PulseUserState.Create(post.Id, "c");
        var otherRead = PulseUserState.Create(other.Id, "c"); otherRead.Observe(false, now);
        db.AddRange(first, second, unread, otherRead); await db.SaveChangesAsync();
        first.Observe(false, now.AddMinutes(10)); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        var queries = new PulseQueries(db);
        var page = await queries.ViewersAsync(post.Id, 0, 1, default);
        Assert.Equal(2, page.Total); Assert.Equal("b", Assert.Single(page.Items).UserId);
        var last = await queries.ViewersAsync(post.Id, int.MaxValue, 1, default);
        Assert.Equal(1, last.Page); var viewer = Assert.Single(last.Items);
        Assert.Equal("a", viewer.UserId); Assert.Equal("سینا", viewer.Name);
        Assert.Equal(now, viewer.ReadDate.ToDateTime(viewer.ReadTime));
        Assert.DoesNotContain((await queries.ViewersAsync(post.Id, 0, 50, default)).Items, row => row.UserId == "c");
        var empty = Poll(now); db.Add(empty); await db.SaveChangesAsync();
        Assert.Empty((await queries.ViewersAsync(empty.Id, 0, 10, default)).Items);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => queries.ViewersAsync(Guid.NewGuid(), 0, 10, default));
    }

    [Fact]
    public async Task MarkAllReadIncludesOlderPagesAndExcludesHiddenAndOtherAccounts()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var now = DateTime.UtcNow.AddMinutes(-1);
        var posts = Enumerable.Range(0, 105).Select(_ => { var post = Poll(now); post.Publish(null, null, now); return post; }).ToArray();
        db.AddRange(posts);
        var draft = Poll(now);
        var scheduled = Poll(now); scheduled.Publish(DateOnly.FromDateTime(now.AddDays(2)), TimeOnly.FromDateTime(now), now);
        var archived = Poll(now); archived.Publish(null, null, now); archived.Transition("archive", now);
        var telegramOnly = PulsePost.Draft("a", "announcement", "Telegram only", PulseContent.Plain("Private").Json, "Private", false, true, false, false, [], null, null, now);
        telegramOnly.Publish(null, null, now);
        db.AddRange(draft, scheduled, archived, telegramOnly);
        var alreadyRead = PulseUserState.Create(posts[0].Id, "b"); alreadyRead.Observe(false, now); db.Add(alreadyRead);
        await db.SaveChangesAsync();
        var actor = new PulseAuthentication { Actor = new("b", "Player", [SystemRoles.Player]) };
        var queries = new PulseQueries(db); var states = new Repository<PulseUserState>(db);
        Assert.Equal(104, (await queries.InboxAsync("b", default)).Unseen);
        Assert.Equal(104, await MarkAllPulsesReadHandler.Handle(new(), actor, queries, states, db, default));
        Assert.Equal(0, await MarkAllPulsesReadHandler.Handle(new(), actor, queries, states, db, default));
        db.ChangeTracker.Clear();
        var inbox = await new PulseQueries(db).InboxAsync("b", default);
        Assert.Equal(5, inbox.Items.Count); Assert.All(inbox.Items, item => Assert.True(item.Seen));
        Assert.Equal(0, inbox.Unseen); Assert.Empty(inbox.Automatic);
        Assert.Equal(105, (await new PulseQueries(db).InboxAsync("a", default)).Unseen);
        Assert.Equal(105, await db.Set<PulseUserState>().CountAsync());
        var preserved = await db.Set<PulseUserState>().SingleAsync(state => state.PulseId == posts[0].Id && state.UserId == "b");
        Assert.Equal(now, preserved.SeenDate!.Value.ToDateTime(preserved.SeenTime!.Value));
        Assert.Null(preserved.DismissedDate); Assert.Equal(0, await db.Set<PulseVote>().CountAsync());
        var fresh = Poll(DateTime.UtcNow); fresh.Publish(null, null, DateTime.UtcNow); db.Add(fresh); await db.SaveChangesAsync();
        Assert.Equal(1, (await new PulseQueries(db).InboxAsync("b", default)).Unseen);
    }

    [Fact]
    public void DeliveryDeadlineUsesPublicationInsteadOfCreationOrContentUpdates()
    {
        var now = DateTime.UtcNow;
        var post = Poll(now.AddDays(-5));
        post.Publish(DateOnly.FromDateTime(now), TimeOnly.FromDateTime(now), now.AddMinutes(-1));
        Assert.False(post.TelegramDeliveryExpired(now.AddDays(1).AddTicks(-1)));
        Assert.True(post.TelegramDeliveryExpired(now.AddDays(1)));
        post.Advance(now); post.SerializeVote();
        Assert.True(post.TelegramDeliveryExpired(now.AddDays(2)));
    }

    [Fact]
    public async Task FailedSendExpiresAfter24HoursAndCannotBeManuallyRevived()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var published = DateTime.UtcNow.AddDays(-2);
        var clock = new PulseClock(published.AddHours(23));
        var post = Poll(published); post.Publish(null, null, published); db.Add(post); await db.SaveChangesAsync();
        var bot = new OfflinePulseBot { Rejected = true };
        await Publisher(db, bot, clock).DispatchAsync(Configuration(), default);
        var delivery = await db.Set<PulseDelivery>().SingleAsync(); Assert.Equal("failed", delivery.Status);
        Assert.Single(bot.Calls);
        clock.Now = published.AddDays(1);
        // Simulate restarting the worker after the deadline.
        var restarted = Publisher(db, bot, clock);
        await restarted.AdvanceAsync(default);
        Assert.Equal("expired", delivery.Status); Assert.Equal("publication_expired", delivery.ErrorCode);
        await restarted.DispatchAsync(Configuration(), default); Assert.Single(bot.Calls);
        Assert.Throws<InvalidOperationException>(() => delivery.Retry(true, clock.Now));
        var actor = new PulseAuthentication { Actor = new("a", "Admin", [SystemRoles.Administrator]) };
        await Assert.ThrowsAsync<InvalidOperationException>(() => RetryPulseDeliveryHandler.Handle(new(post.Id, true), actor,
            new Repository<PulsePost>(db), new Repository<PulseDelivery>(db), new Repository<CorleonMatch.Domain.Audit.Entities.AuditLog>(db), db, default));
    }

    [Fact]
    public async Task OldPublicationIsNotFirstSentToANewDestinationAndRemainsVisibleOnWebsite()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var now = DateTime.UtcNow; var post = Poll(now.AddDays(-2)); post.Publish(null, null, now.AddDays(-2));
        db.Add(post); await db.SaveChangesAsync();
        var bot = new OfflinePulseBot();
        await Publisher(db, bot).DispatchAsync(Configuration(), default);
        Assert.Empty(bot.Calls); Assert.Equal("expired", (await db.Set<PulseDelivery>().SingleAsync()).Status);
        Assert.True(post.IsVisible(now));
    }

    [Fact]
    public async Task OldTournamentSourceDoesNotBecomeFreshWhenItIsFirstDiscoveredOrUpdated()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var bot = new OfflinePulseBot(); var service = Publisher(db, bot); var tournament = Guid.NewGuid();
        var source = $"tournament:{tournament:N}:results"; var publication = DateTime.UtcNow.AddDays(-2);
        Assert.Null(await service.PublishSystemAsync(Configuration(), source, tournament, "Results", "Old results", "{\"inline_keyboard\":[]}", null, default, publication));
        Assert.Null(await service.PublishSystemAsync(Configuration(), source, tournament, "Results", "Updated results", "{\"inline_keyboard\":[]}", null, default, DateTime.UtcNow));
        Assert.Empty(bot.Calls);
        var post = await db.Set<PulsePost>().SingleAsync();
        Assert.Equal(publication, post.PublicationDate!.Value.ToDateTime(post.PublicationTime!.Value));
        Assert.Equal("expired", (await db.Set<PulseDelivery>().SingleAsync()).Status);
    }

    [Fact]
    public async Task DeliveredPollCanStillRemoveVotingButtonsAfterDeadlineWithoutANewSend()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var published = DateTime.UtcNow.AddDays(-2); var clock = new PulseClock(published);
        var post = Poll(published); post.Publish(null, null, published); db.Add(post); await db.SaveChangesAsync();
        var bot = new OfflinePulseBot(); var service = Publisher(db, bot, clock);
        await service.DispatchAsync(Configuration(), default); Assert.Single(bot.Calls);
        clock.Now = published.AddDays(2); post.Transition("close", clock.Now); await db.SaveChangesAsync();
        await service.AdvanceAsync(default); await service.DispatchAsync(Configuration(), default);
        Assert.Equal(2, bot.Calls.Count); Assert.Equal("editMessageText", bot.Calls[1].Method);
        Assert.Empty(bot.Calls[1].Payload.GetProperty("reply_markup").GetProperty("inline_keyboard").EnumerateArray());
        Assert.Equal("sent", (await db.Set<PulseDelivery>().SingleAsync()).Status);
    }

    private sealed class PulseClock(DateTime now) : TimeProvider
    {
        public DateTime Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
    }

    [Fact]
    public async Task DeliveryIncludesFormattingEntitiesAndKeepsPollButtonsAndReceipts()
    {
        await using var fixture = await PulseDatabase.CreateAsync(); await using var db = fixture.Context();
        var summary = PulseContent.Parse("""
            {"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"Pick 🎯 one","marks":[{"type":"italic"}]}]}]}
            """);
        var post = PulsePost.Draft("a", "poll", "Question", summary.Json, summary.Text, true, true, false, false, ["Yes", "No"], null, null, DateTime.UtcNow);
        post.Publish(null, null, DateTime.UtcNow); db.Add(post); await db.SaveChangesAsync();
        var bot = new OfflinePulseBot(); var publisher = Publisher(db, bot);
        await publisher.DispatchAsync(Configuration(), default);
        var payload = Assert.Single(bot.Calls).Payload;
        Assert.Equal("Question\n\nPick 🎯 one", payload.GetProperty("text").GetString());
        Assert.Contains(payload.GetProperty("entities").EnumerateArray(), e => e.GetProperty("type").GetString() == "italic");
        Assert.False(payload.TryGetProperty("parse_mode", out _));
        Assert.Equal(2, payload.GetProperty("reply_markup").GetProperty("inline_keyboard").GetArrayLength());
        Assert.Equal("sent", (await db.Set<PulseDelivery>().SingleAsync()).Status);
        await publisher.DispatchAsync(Configuration(), default); Assert.Single(bot.Calls);
    }
    private static TelegramConfiguration Configuration()
    {
        var config = TelegramConfiguration.Create(); config.ConfigureDestination(-123, null); config.SetProtectedBotToken("offline", "offline_bot"); config.SetEnabled(true); return config;
    }
    private sealed class OfflinePulseBot : ITelegramBotClient
    {
        public bool Uncertain { get; set; }
        public bool Rejected { get; set; }
        public List<(string Method, JsonElement Payload)> Calls { get; } = [];
        public string ProtectToken(string token) => "offline";
        public Task<JsonElement?> SendAsync(TelegramConfiguration config, string text, CancellationToken token) => CallAsync(config, "sendMessage", new { text }, token);
        public Task<JsonElement?> CallAsync(TelegramConfiguration config, string method, object arguments, CancellationToken token)
        {
            var payload = JsonSerializer.SerializeToElement(arguments); Calls.Add((method, payload));
            return Task.FromResult<JsonElement?>(Uncertain || Rejected ? null : JsonSerializer.SerializeToElement(new { message_id = payload.TryGetProperty("message_id", out var id) ? id.GetInt32() : 100 + Calls.Count }));
        }
        public async Task<TelegramCallOutcome> CallWithOutcomeAsync(TelegramConfiguration config, string method, object arguments, CancellationToken token) =>
            new(await CallAsync(config, method, arguments, token), Uncertain, Rejected ? "telegram_403" : Uncertain ? "timeout" : null);
    }
    private sealed class PulseDatabase(SqliteConnection connection) : IAsyncDisposable
    {
        public ApplicationDbContext Context() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        public static async Task<PulseDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
            var fixture = new PulseDatabase(connection); await using var db = fixture.Context();
            // Supply only the predecessor identity key table; apply the actual new migration, not EnsureCreated.
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE \"AspNetUsers\" (\"Id\" TEXT NOT NULL PRIMARY KEY, \"DisplayName\" TEXT NOT NULL DEFAULT ''); INSERT INTO \"AspNetUsers\" (\"Id\", \"DisplayName\") VALUES ('a', 'Admin'), ('b', 'Player');");
            foreach (Migration migration in new Migration[] { new AuditFoundation(), new PulseFoundation() })
            {
                migration.ActiveProvider = db.Database.ProviderName!;
                foreach (var command in db.GetService<IMigrationsSqlGenerator>().Generate(migration.UpOperations, db.Model))
                    await db.Database.ExecuteSqlRawAsync(command.CommandText);
            }
            return fixture;
        }
        public ValueTask DisposeAsync() => connection.DisposeAsync();
    }
    public sealed class PulseAuthentication : IAuthenticationService
    {
        public AuthenticatedUser? Actor { get; set; }
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult(Actor);
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }
}
