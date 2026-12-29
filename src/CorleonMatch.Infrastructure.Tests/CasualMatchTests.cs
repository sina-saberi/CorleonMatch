using CorleonMatch.Agent.GameServer;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.CasualMatches;
using CorleonMatch.Application.Dashboard;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Persistence;
using CorleonMatch.Realtime.Contracts.Commands;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class CasualMatchTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task DeathmatchMenuFiltersBothSlotsAndBotsAndPreservesCustomOverrides()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = await DeathmatchEquipment.WriteMenuAsync(root.FullName, "de_dust2", ["awp", "usp"], default);
            Assert.NotNull(path);
            var contents = await File.ReadAllTextAsync(path);
            Assert.DoesNotContain("awp", contents);
            Assert.DoesNotContain("usp", contents);
            Assert.Equal(2, contents.Split("deagle").Length - 1);
            Assert.Equal(2, contents.Split("m4a1").Length - 1);
            Assert.Null(await DeathmatchEquipment.WriteMenuAsync(root.FullName, "de_dust2", ["deagle"], default));
            Assert.Equal(contents, await File.ReadAllTextAsync(path));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void DeathmatchTimeLimitDefaultsToFiveAndRejectsInvalidDurations()
    {
        Tournament Create(int minutes) => Tournament.CreateCasual("host", "Timed", "de_dust2",
            SessionKind.Deathmatch, "", new(), 10, [], minutes);
        Assert.Equal(5, Tournament.CreateCasual("host", "Default", "de_dust2",
            SessionKind.Deathmatch, "", new(), 10, []).DeathmatchMinutes);
        Assert.Equal(1, Create(1).DeathmatchMinutes);
        Assert.Equal(60, Create(60).DeathmatchMinutes);
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(61));
    }

    [Theory]
    [InlineData(SessionKind.Casual)]
    [InlineData(SessionKind.Deathmatch)]
    public async Task OfflineAbortReleasesTheSlotAndPreservesTheRun(SessionKind kind)
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var host = Guid.NewGuid().ToString("N");
        db.Users.Add(new ApplicationUser { Id = host, UserName = host, NormalizedUserName = host.ToUpperInvariant(), DisplayName = "Test operator" });
        db.Set<Player>().AddRange(Player.Human("one", "One"), Player.Human("two", "Two"));
        var match = Tournament.CreateCasual(host, "Offline match", "de_dust2", kind, "", new(), 10, []);
        foreach (var id in new[] { "one", "two" }) { match.Join(id); match.SetReady(id, true); }
        match.AssignTeams(host, false, ["one"], ["two"]);
        match.Start(host, false);
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, host);
        var alpha = kind == SessionKind.Casual ? 2 : 0;
        run.Observe("Live", 0, 1, alpha, 0, "127.0.0.1:27015", "[]");
        db.AddRange(match, run);
        await db.SaveChangesAsync();

        var receipt = await RemoteAgentOperationHandler.Handle(new ExecuteRemoteAgentOperation(match.Id, match.Version, "abort"),
            new Operator(host, SystemRoles.Player), new Repository<Tournament>(db), new Repository<TournamentRun>(db), new OfflineAgent(),
            new Repository<AuditLog>(db), db, default);
        Assert.True(receipt.Succeeded);
        await db.Entry(match).ReloadAsync();
        await db.Entry(run).ReloadAsync();
        Assert.Equal(TournamentStatus.Aborted, match.Status);
        Assert.Equal("Stopped", run.Phase);
        Assert.Empty(run.Endpoint);
        Assert.Null(run.ActiveSlot);
        Assert.Equal(alpha, run.Alpha);

        db.Add(TournamentRun.Claim(Guid.NewGuid(), match.Id, host));
        await db.SaveChangesAsync();
    }

    [Theory]
    [InlineData(SessionKind.Casual, 16)]
    [InlineData(SessionKind.Deathmatch, 0)]
    public async Task StandaloneScoreStaysInMatchHistoryOnly(SessionKind kind, int rounds)
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var host = Guid.NewGuid().ToString("N");
        db.Users.Add(new ApplicationUser { Id = host, UserName = host, NormalizedUserName = host.ToUpperInvariant(), DisplayName = "Test operator" });
        db.Set<Player>().AddRange(Player.Human("one", "One"), Player.Human("two", "Two"));
        var match = Tournament.CreateCasual(host, "Standalone", "de_dust2", kind, "", new(), 10, ["awp"], 10);
        Assert.Empty(match.Participants);
        Assert.ThrowsAny<InvalidOperationException>(() => match.Start(host, true));
        db.Add(match);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var auth = new Operator(host);
        var matches = new Repository<Tournament>(db);
        var roster = new SetCasualMatchRosterCommand(match.Id, match.Version, ["one"], ["two"]);
        Task SaveRoster() => SetCasualMatchRosterHandler.Handle(roster, auth, new Repository<Player>(db),
            matches, new Repository<AuditLog>(db), db, default);
        await SaveRoster();
        await Assert.ThrowsAsync<InvalidOperationException>(SaveRoster);
        match = (await matches.FindAsync([match.Id], default))!;
        Assert.Equal(kind == SessionKind.Deathmatch ? 10 : (int?)null, match.DeathmatchMinutes);
        Assert.Equal(["awp"], match.RestrictedWeapons);
        Assert.False(match.Warmup.Enabled);
        Assert.False(match.Maps.Single().WarmupEnabled);
        Assert.Null(match.Maps.Single().WarmupMapName);
        match.Start(host, true);
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, host);
        db.Add(run);
        await db.SaveChangesAsync();

        var runs = new Repository<TournamentRun>(db);
        var log = new Repository<AuditLog>(db);
        var dashboard = await GetDashboardHandler.Handle(new(), auth, new Repository<Player>(db), matches, runs,
            new Repository<MatchPlayer>(db), new Repository<MapMatch>(db), default);
        Assert.NotEqual(match.Id, dashboard.NextTournament?.Id);
        Assert.DoesNotContain(dashboard.RecentMatches, item => item.TournamentId == match.Id);
        var observe = new ObserveTournamentRunCommand(run.Id, "Prepared", 0, 1, 0, 0, "");
        Task Submit(ObserveTournamentRunCommand state) =>
            TournamentRunHandler.Handle(state, auth, matches, runs, log, db, default);
        await Submit(observe);
        await Assert.ThrowsAsync<ArgumentException>(() => Submit(observe with { Phase = "Warmup", Sequence = 2 }));
        await Submit(observe with { Phase = "Live", Sequence = 2 });
        await Submit(observe with { Phase = "Live", Sequence = 3, Alpha = rounds / 2 });
        if (rounds > 0)
            await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(observe with { Sequence = 4 }));
        await Submit(observe with { Phase = "Resetting", Sequence = 4, Alpha = rounds / 2 });
        await Assert.ThrowsAsync<ArgumentException>(() => Submit(observe with { Phase = "Warmup", Sequence = 5 }));
        await Submit(observe with { Sequence = 5 });
        Assert.Equal(0, run.Alpha);
        Assert.Equal("[]", run.ResultsJson);
        await Submit(observe with { Phase = "Live", Sequence = 6 });
        var complete = observe with { Phase = "MapComplete", Sequence = 7, Alpha = rounds };
        await Assert.ThrowsAsync<ArgumentException>(() => Submit(complete));
        await Assert.ThrowsAsync<ArgumentException>(() => Submit(complete with { PlayerScores = [new("stranger", 1, 0)] }));
        await Assert.ThrowsAsync<ArgumentException>(() => Submit(complete with { PlayerScores = [new("one", 1, 0), new("one", 0, 1)] }));
        await Assert.ThrowsAsync<ArgumentException>(() => Submit(complete with { PlayerScores = [] }));
        var final = complete with { PlayerScores = [new("one", 3, 1), new("two", 1, 3)] };
        await Submit(final);
        await Submit(final);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(final with { PlayerScores = [new("one", 8, 1)] }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(final with { Sequence = 8 }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Submit(final with { Phase = "Resetting", Sequence = 8, PlayerScores = null }));
        await Submit(complete with { Phase = "Completed", Sequence = 8 });
        db.ChangeTracker.Clear();
        var stored = await runs.FindAsync([run.Id], default);
        Assert.Contains("\"Kills\":3", stored!.ResultsJson);
        var list = await GetCasualMatchesHandler.Handle(new(), auth, matches, default);
        Assert.Contains(list, item => item.Id == match.Id && item.Status == "Completed" && item.Kind == kind);
        var tournaments = await GetTournamentCatalogHandler.Handle(new(), auth, matches, default);
        Assert.DoesNotContain(tournaments, item => item.Id == match.Id);
        var after = await GetDashboardHandler.Handle(new(), auth, new Repository<Player>(db), matches, runs,
            new Repository<MatchPlayer>(db), new Repository<MapMatch>(db), default);
        Assert.DoesNotContain(after.RecentMatches, item => item.TournamentId == match.Id);
    }

    [Theory]
    [InlineData(SessionKind.Casual)]
    [InlineData(SessionKind.Deathmatch)]
    public void StandaloneAllowsLateIdentityAdmissionOnlyWhilePlayable(SessionKind kind)
    {
        var run = TournamentRun.Claim(Guid.NewGuid(), Guid.NewGuid(), "operator");
        run.Observe("Live", 0, 1, 0, 0, "", "[]");
        Assert.True(GameAdmissionService.CanLink(run, 0, kind));
        Assert.False(GameAdmissionService.CanLink(run, 1, kind));
        Assert.False(GameAdmissionService.CanLink(run, 0));
        Assert.Throws<InvalidOperationException>(() => run.ConfirmGameAdmission(0));
        run.ConfirmGameAdmission(0, kind);
        run.Observe("Paused", 0, 2, 0, 0, "", "[]");
        Assert.True(GameAdmissionService.CanLink(run, 0, kind));
        run.ConfirmGameAdmission(0, kind);
        run.Observe("Resetting", 0, 3, 0, 0, "", "[]");
        Assert.False(GameAdmissionService.CanLink(run, 0, kind));
        Assert.Throws<InvalidOperationException>(() => run.ConfirmGameAdmission(0, kind));
        run.Observe("Prepared", 0, 4, 0, 0, "", "[]");
        run.Observe("Stopped", 0, 5, 0, 0, "", "[]");
        Assert.False(GameAdmissionService.CanLink(run, 0, kind));
    }

    private sealed class Operator(string id, string role = SystemRoles.Administrator) : IAuthenticationService
    {
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult<AuthenticatedUser?>(new(id, "Operator", [role]));
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }

    private sealed class OfflineAgent : IRemoteAgentOperations
    {
        public int Connections(string userId) => 0;
        public Task<AgentOperationReceipt> ExecuteAsync(string userId, AgentOperation operation, CancellationToken token) =>
            throw new InvalidOperationException("The abort must work without the Agent.");
        public Task<AgentOperationControls?> ReadControlsAsync(string userId, Guid tournamentId, CancellationToken token) =>
            Task.FromResult<AgentOperationControls?>(null);
    }
}
