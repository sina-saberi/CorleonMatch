using System.Linq.Expressions;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Realtime.Contracts.Commands;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class AbortedTournamentRunTests
{
    [Fact]
    public async Task DeathmatchAbortRetainsStoppedTotalsWithoutCompletingOrReactivating()
    {
        var match = Match(SessionKind.Deathmatch);
        match.Start("host", true);
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, "host");
        run.Observe("Live", 0, 1, 0, 0, "127.0.0.1:27015", "[]");
        var tournaments = Tournaments(match);
        var runs = Runs(run);
        var audit = new MemoryRepository<AuditLog>(item => item.Id);
        var work = new Work();
        await ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "abort"), new Operator(),
            tournaments, audit, runs, work, default);
        var observation = new ObserveTournamentRunCommand(run.Id, "Stopped", 0, 2, 0, 0, "",
            [new("one", 7, 3), new("two", 3, 7)]);
        await TournamentRunHandler.Handle(observation, new Operator(), tournaments, runs, audit, work, default);
        var report = run.ResultsJson;
        Assert.Contains("\"Kills\":7", report);
        Assert.Equal(TournamentStatus.Aborted, match.Status);
        Assert.Equal("Stopped", run.Phase);
        Assert.Null(run.ActiveSlot);
        Assert.Empty(run.Endpoint);
        var saves = work.Saves;
        await TournamentRunHandler.Handle(observation, new Operator(), tournaments, runs, audit, work, default);
        Assert.Equal(saves, work.Saves);
        await TournamentRunHandler.Handle(observation with { Phase = "Completed", Sequence = 3 },
            new Operator(), tournaments, runs, audit, work, default);
        Assert.Equal(report, run.ResultsJson);
        Assert.Equal(TournamentStatus.Aborted, match.Status);
        await Assert.ThrowsAsync<ArgumentException>(() => TournamentRunHandler.Handle(
            observation with { PlayerScores = [new("intruder", 4, 0)] }, new Operator(), tournaments, runs, audit, work, default));
    }

    [Theory]
    [InlineData("Starting")]
    [InlineData("Prepared")]
    [InlineData("Live")]
    [InlineData("Paused")]
    [InlineData("Interrupted")]
    [InlineData("Resetting")]
    [InlineData("MapComplete")]
    public async Task AbortReleasesAnyActivePhaseAndKeepsRecordedEvidence(string phase)
    {
        var match = Match();
        match.Start("host", true);
        var run = Run(match, phase);
        var evidence = (run.MapIndex, run.Sequence, run.Alpha, run.Bravo, run.ResultsJson);
        var work = new Work();
        var audit = new MemoryRepository<AuditLog>(item => item.Id);
        await ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "abort"), new Operator(),
            Tournaments(match), audit, Runs(run), work, default);
        Assert.Equal(TournamentStatus.Aborted, match.Status);
        Assert.Null(run.ActiveSlot);
        Assert.Empty(run.Endpoint);
        Assert.Equal("Stopped", run.Phase);
        Assert.Equal(evidence, (run.MapIndex, run.Sequence, run.Alpha, run.Bravo, run.ResultsJson));
        Assert.Single(audit.Items);
        Assert.Equal(1, work.Saves);
        var version = run.Version;
        run.ReleaseForAbort();
        Assert.Equal(version, run.Version);
    }

    [Fact]
    public async Task RemoteStartRepairsLegacyAbortedReservationBeforeCallingAgent()
    {
        var old = Match(); old.Start("host", true); old.Abort("host", true);
        var stale = Run(old, "Interrupted");
        var next = Match();
        var work = new Work();
        var agent = new Agent();
        var result = await RemoteAgentOperationHandler.Handle(new ExecuteRemoteAgentOperation(next.Id, next.Version, "start"),
            new Operator(), Tournaments(old, next), Runs(stale), agent, new MemoryRepository<AuditLog>(item => item.Id), work, default);
        Assert.True(result.Succeeded);
        Assert.Null(stale.ActiveSlot);
        Assert.Equal(1, work.Saves);
        Assert.Equal(next.Id, agent.Command?.TournamentId);
    }

    [Fact]
    public async Task NewClaimReleasesLegacyReservationBeforeTheUniqueActiveSlotIsReused()
    {
        var old = Match(); old.Start("host", true); old.Abort("host", true);
        var stale = Run(old, "Interrupted");
        var next = Match();
        var runs = Runs(stale);
        var work = new Work(() => Assert.InRange(runs.Items.Count(run => run.ActiveSlot == 1), 0, 1));
        var result = await TournamentRunHandler.Handle(new ClaimTournamentRunCommand(next.Id, Guid.NewGuid(), next.Version),
            new Operator(), Tournaments(old, next), runs, new MemoryRepository<AuditLog>(item => item.Id), work, Snapshot(), default);
        Assert.True(result.Active);
        Assert.Null(stale.ActiveSlot);
        Assert.Equal(next.Id, result.TournamentId);
        Assert.Equal(2, work.Saves);
        Assert.Single(runs.Items, run => run.ActiveSlot == 1);
    }

    [Theory]
    [InlineData("Live")]
    [InlineData("Interrupted")]
    [InlineData("Paused")]
    public async Task NonAbortedRunsStillBlockAnotherMatch(string phase)
    {
        var old = Match(); old.Start("host", true);
        var active = Run(old, phase);
        var next = Match();
        var work = new Work();
        var agent = new Agent();
        var error = await Assert.ThrowsAsync<TournamentOperationRejectedException>(() => RemoteAgentOperationHandler.Handle(
            new ExecuteRemoteAgentOperation(next.Id, next.Version, "start"), new Operator(), Tournaments(old, next), Runs(active),
            agent, new MemoryRepository<AuditLog>(item => item.Id), work, default));
        Assert.Equal("AnotherTournamentActive", error.Code);
        Assert.Equal(1, active.ActiveSlot);
        Assert.Null(agent.Command);
        Assert.Equal(0, work.Saves);
    }

    [Fact]
    public async Task RepeatedClaimCannotReactivateAnAbortedRun()
    {
        var old = Match(); old.Start("host", true); old.Abort("host", true);
        var stale = Run(old, "Interrupted");
        var result = await TournamentRunHandler.Handle(new ClaimTournamentRunCommand(old.Id, stale.Id, old.Version),
            new Operator(), Tournaments(old), Runs(stale), new MemoryRepository<AuditLog>(item => item.Id), new Work(), Snapshot(), default);
        Assert.False(result.Active);
        Assert.Null(stale.ActiveSlot);
        Assert.Equal("Stopped", result.Phase);
    }

    [Theory]
    [InlineData("Live")]
    [InlineData("Completed")]
    [InlineData("Stopped")]
    public async Task DelayedObservationsCannotReviveOrOverwriteAnAbortedRun(string phase)
    {
        var old = Match(); old.Start("host", true); old.Abort("host", true);
        var stale = Run(old, "Interrupted");
        var evidence = (stale.Sequence, stale.MapIndex, stale.Alpha, stale.Bravo, stale.ResultsJson);
        var runs = Runs(stale);
        var tournaments = Tournaments(old);
        var work = new Work();
        var command = new ObserveTournamentRunCommand(stale.Id, phase, 0, 99, 0, 0, "");
        var result = await TournamentRunHandler.Handle(command, new Operator(), tournaments, runs, new MemoryRepository<AuditLog>(item => item.Id), work, default);
        Assert.NotNull(result);
        Assert.False(result.Active);
        Assert.Equal("Stopped", result.Phase);
        Assert.Equal(evidence, (stale.Sequence, stale.MapIndex, stale.Alpha, stale.Bravo, stale.ResultsJson));
        await TournamentRunHandler.Handle(command, new Operator(), tournaments, runs, new MemoryRepository<AuditLog>(item => item.Id), work, default);
        Assert.Equal(1, work.Saves);
    }

    [Fact]
    public async Task DelayedObservationStillRequiresTheOwningOperator()
    {
        var old = Match(); old.Start("host", true); old.Abort("host", true);
        var stale = Run(old, "Interrupted", "another-host");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => TournamentRunHandler.Handle(
            new ObserveTournamentRunCommand(stale.Id, "Stopped", 0, 99, 0, 0, ""), new Operator(),
            Tournaments(old), Runs(stale), new MemoryRepository<AuditLog>(item => item.Id), new Work(), default));
        Assert.Equal(1, stale.ActiveSlot);
    }

    private static Tournament Match(SessionKind kind = SessionKind.Casual)
    {
        var match = Tournament.CreateCasual("host", "Match", "de_dust2", kind, "", new(), 8, []);
        match.Join("one"); match.SetReady("one", true);
        match.Join("two"); match.SetReady("two", true);
        match.AssignTeams("host", true, ["one"], ["two"]);
        return match;
    }

    private static TournamentRun Run(Tournament match, string phase, string owner = "host")
    {
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, owner);
        if (phase == "Starting") return run;
        run.Observe(phase == "Resetting" ? "Live" : phase, 0, 1, 0, phase == "MapComplete" ? 16 : 1, "127.0.0.1:27015",
            phase == "MapComplete" ? """[{"mapIndex":0,"alpha":0,"bravo":16}]""" : "[]");
        if (phase == "Resetting") run.Observe("Resetting", 0, 2, 0, 1, "", "[]");
        return run;
    }

    private static MemoryRepository<Tournament> Tournaments(params Tournament[] items) => new(item => item.Id, items);
    private static MemoryRepository<TournamentRun> Runs(params TournamentRun[] items) => new(item => item.Id, items);
    private static MatchRosterSnapshot Snapshot() => new(new MemoryRepository<MapMatch>(item => item.Id),
        new MemoryRepository<MatchPlayer>(item => item.Id),
        new MemoryRepository<Player>(item => item.Id, Player.Human("one", "One"), Player.Human("two", "Two")),
        new MemoryRepository<ConnectedAccount>(item => item.Id));

    private sealed class Operator : IAuthenticationService
    {
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult<AuthenticatedUser?>(new("host", "Host", [SystemRoles.Administrator]));
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }

    private sealed class Agent : IRemoteAgentOperations
    {
        public AgentOperation? Command { get; private set; }
        public int Connections(string userId) => 1;
        public Task<AgentOperationControls?> ReadControlsAsync(string userId, Guid tournamentId, CancellationToken token) => throw new NotSupportedException();
        public Task<AgentOperationReceipt> ExecuteAsync(string userId, AgentOperation operation, CancellationToken token)
        {
            Command = operation;
            return Task.FromResult(new AgentOperationReceipt(true, "OK"));
        }
    }

    private sealed class Work(Action? validate = null) : IUnitOfWork
    {
        public int Saves { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            validate?.Invoke();
            Saves++;
            return Task.FromResult(1);
        }
    }

    private sealed class MemoryRepository<T>(Func<T, object> key, params T[] items) : IRepository<T> where T : class
    {
        public List<T> Items { get; } = [.. items];
        public Task<T?> FindAsync(object[] keyValues, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(item => key(item).Equals(keyValues.Single())));
        public Task<IReadOnlyList<TResult>> ListAsync<TResult>(Expression<Func<T, bool>> predicate, Expression<Func<T, TResult>> selector,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TResult>>(orderBy(Items.AsQueryable().Where(predicate)).Skip(skip).Take(take).Select(selector).ToArray());
        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.AsQueryable().Count(predicate));
        public void Add(T entity) => Items.Add(entity);
        public void Update(T entity) { }
        public void Remove(T entity) => Items.Remove(entity);
    }
}
