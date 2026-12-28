using System.Linq.Expressions;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.CasualMatches;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class CasualMatchManagementTests
{
    [Theory]
    [InlineData(SessionKind.Casual)]
    [InlineData(SessionKind.Deathmatch)]
    public async Task HostCanEditBeforeStartWithoutChangingIdentityModeOrRoster(SessionKind kind)
    {
        var match = Match(kind);
        var mapId = match.Maps.Single().Id;
        var roster = match.TeamMembers.Select(m => (m.ParticipantId, m.TeamId)).ToArray();
        var command = Edit(match);
        var work = new Work();
        var audit = new Memory<AuditLog>(a => a.Id);
        await UpdateCasualMatchHandler.Handle(command, Host(), new Memory<Tournament>(m => m.Id, match), new Memory<TournamentRun>(r => r.Id), audit, work, default);
        Assert.Equal(command.Id, match.Id);
        Assert.Equal(kind, match.Kind);
        Assert.Equal("host", match.HostUserId);
        Assert.Equal(mapId, match.Maps.Single().Id);
        Assert.Equal("de_inferno", match.Maps.Single().MapName);
        Assert.Equal(roster, match.TeamMembers.Select(m => (m.ParticipantId, m.TeamId)));
        Assert.Equal(["awp"], match.RestrictedWeapons);
        Assert.False(match.Warmup.Enabled);
        Assert.Equal(kind == SessionKind.Deathmatch ? 10 : (int?)null, match.DeathmatchMinutes);
        Assert.Single(audit.Items);
        Assert.Equal(1, work.Saves);
        await Assert.ThrowsAsync<InvalidOperationException>(() => UpdateCasualMatchHandler.Handle(command,
            Host(), new Memory<Tournament>(m => m.Id, match), new Memory<TournamentRun>(r => r.Id), audit, work, default));
    }

    [Theory]
    [InlineData("stranger", true)]
    [InlineData("host", false)]
    public async Task ManagementRequiresOwnershipAndPermission(string actor, bool permission)
    {
        var match = Match();
        var user = new AuthenticatedUser(actor, actor, []) { GrantedPermissions = permission ? [Permissions.Tournaments.ManageOwn] : [] };
        var auth = new Auth(user);
        var version = match.Version;
        var work = new Work();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => UpdateCasualMatchHandler.Handle(Edit(match), auth,
            new Memory<Tournament>(m => m.Id, match), new Memory<TournamentRun>(r => r.Id), new Memory<AuditLog>(a => a.Id), work, default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApplyTournamentActionHandler.Handle(new(match.Id, version, "archive"), auth,
            new Memory<Tournament>(m => m.Id, match), new Memory<AuditLog>(a => a.Id), new Memory<TournamentRun>(r => r.Id), work, default));
        Assert.Equal(version, match.Version);
        Assert.Equal(0, work.Saves);
    }

    [Theory]
    [InlineData(SessionKind.Casual)]
    [InlineData(SessionKind.Deathmatch)]
    public async Task AbortAndArchiveReuseReservationReleaseAndPreserveEvidence(SessionKind kind)
    {
        var match = Match(kind);
        match.Start("host", false);
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, "host");
        run.Observe("Live", 0, 1, 0, 0, "127.0.0.1:27015", "[]");
        var evidence = (run.ResultsJson, run.Sequence, run.Alpha, run.Bravo, run.MapIndex);
        var roster = match.TeamMembers.ToArray();
        var matches = new Memory<Tournament>(m => m.Id, match);
        var runs = new Memory<TournamentRun>(r => r.Id, run);
        var log = new Memory<AuditLog>(a => a.Id);
        var work = new Work();
        await Assert.ThrowsAsync<InvalidOperationException>(() => ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "archive"), Host(), matches, log, runs, work, default));
        await ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "abort"), Host(), matches, log, runs, work, default);
        Assert.Equal(TournamentStatus.Aborted, match.Status);
        Assert.Null(run.ActiveSlot);
        Assert.Equal("Stopped", run.Phase);
        Assert.Empty(run.Endpoint);
        await ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "archive"), Host(), matches, log, runs, work, default);
        Assert.True(match.IsArchived);
        Assert.Equal(evidence, (run.ResultsJson, run.Sequence, run.Alpha, run.Bravo, run.MapIndex));
        Assert.Equal(roster, match.TeamMembers);
        Assert.Equal(2, log.Items.Count);
        await Assert.ThrowsAsync<InvalidOperationException>(() => UpdateCasualMatchHandler.Handle(Edit(match), Host(), matches, runs, log, work, default));
    }

    [Fact]
    public async Task ActiveAndPreviouslyStartedMatchesCannotBeReconfigured()
    {
        var match = Match();
        var matches = new Memory<Tournament>(m => m.Id, match);
        var runs = new Memory<TournamentRun>(r => r.Id, TournamentRun.Claim(Guid.NewGuid(), match.Id, "host"));
        Task EditNow() => UpdateCasualMatchHandler.Handle(Edit(match), Host(), matches, runs, new Memory<AuditLog>(a => a.Id), new Work(), default);
        await Assert.ThrowsAsync<InvalidOperationException>(EditNow);
        match.Start("host", false);
        await Assert.ThrowsAsync<InvalidOperationException>(EditNow);
        match.Complete("host", false);
        await Assert.ThrowsAsync<InvalidOperationException>(EditNow);
    }

    [Fact]
    public async Task InvalidCapacityAndDurationLeaveExistingConfigurationAndRosterIntact()
    {
        var match = Match(SessionKind.Deathmatch);
        match.Join("three"); match.SetReady("three", true);
        match.AssignTeams("host", false, ["one", "three"], ["two"]);
        var version = match.Version;
        var command = Edit(match);
        Task Save(UpdateCasualMatchCommand edit) => UpdateCasualMatchHandler.Handle(edit, Host(), new Memory<Tournament>(m => m.Id, match), new Memory<TournamentRun>(r => r.Id), new Memory<AuditLog>(a => a.Id), new Work(), default);
        await Assert.ThrowsAsync<ArgumentException>(() => Save(command with { Capacity = 2 }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Save(command with { DeathmatchMinutes = 61 }));
        Assert.Equal(version, match.Version);
        Assert.Equal("de_dust2", match.Maps.Single().MapName);
        Assert.Equal(3, match.TeamMembers.Count);
    }

    [Fact]
    public async Task StaleLifecycleRequestsCannotAbortOrArchiveTheCurrentMatch()
    {
        var match = Match();
        var version = match.Version;
        match.Start("host", false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ApplyTournamentActionHandler.Handle(new(match.Id, version, "abort"), Host(),
            new Memory<Tournament>(m => m.Id, match), new Memory<AuditLog>(a => a.Id), new Memory<TournamentRun>(r => r.Id), new Work(), default));
        Assert.Equal(TournamentStatus.Ongoing, match.Status);
    }

    [Theory]
    [InlineData(Permissions.Tournaments.ManageAll)]
    [InlineData(Permissions.Administration.ManageAgents)]
    public async Task GlobalManagersCanManageAnotherHostsCasualMatch(string permission)
    {
        var match = Match();
        var auth = new Auth(new("operator", "Operator", []) { GrantedPermissions = [permission] });
        await UpdateCasualMatchHandler.Handle(Edit(match), auth, new Memory<Tournament>(m => m.Id, match),
            new Memory<TournamentRun>(r => r.Id), new Memory<AuditLog>(a => a.Id), new Work(), default);
        await ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "archive"), auth,
            new Memory<Tournament>(m => m.Id, match), new Memory<AuditLog>(a => a.Id), new Memory<TournamentRun>(r => r.Id), new Work(), default);
        Assert.True(match.IsArchived);
    }

    [Fact]
    public async Task AnonymousUsersCannotUpdateOrApplyLifecycleActions()
    {
        var match = Match();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => UpdateCasualMatchHandler.Handle(Edit(match), new Auth(null),
            new Memory<Tournament>(m => m.Id, match), new Memory<TournamentRun>(r => r.Id), new Memory<AuditLog>(a => a.Id), new Work(), default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApplyTournamentActionHandler.Handle(new(match.Id, match.Version, "archive"), new Auth(null),
            new Memory<Tournament>(m => m.Id, match), new Memory<AuditLog>(a => a.Id), new Memory<TournamentRun>(r => r.Id), new Work(), default));
    }

    [Fact]
    public async Task TournamentAdministrationStillRequiresManageAll()
    {
        var tournament = Tournament.Create("host", "Tournament", "", new(2026, 12, 28), new(18, 0), ["de_dust2"]);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ApplyTournamentActionHandler.Handle(new(tournament.Id, tournament.Version, "archive"), Host(),
            new Memory<Tournament>(m => m.Id, tournament), new Memory<AuditLog>(a => a.Id), new Memory<TournamentRun>(r => r.Id), new Work(), default));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => UpdateCasualMatchHandler.Handle(Edit(tournament), Host(),
            new Memory<Tournament>(m => m.Id, tournament), new Memory<TournamentRun>(r => r.Id), new Memory<AuditLog>(a => a.Id), new Work(), default));
    }

    private static Tournament Match(SessionKind kind = SessionKind.Casual)
    {
        var match = Tournament.CreateCasual("host", "Original", "de_dust2", kind, "", new(), 8, []);
        match.Join("one"); match.SetReady("one", true);
        match.Join("two"); match.SetReady("two", true);
        match.AssignTeams("host", false, ["one"], ["two"]);
        return match;
    }
    private static UpdateCasualMatchCommand Edit(Tournament match) => new(match.Id, match.Version, "Edited", "de_inferno", "Description", 8, ["awp"], false, DeathmatchMinutes: 10);
    private static Auth Host() => new(new("host", "Host", []) { GrantedPermissions = [Permissions.Tournaments.ManageOwn] });
    private sealed class Auth(AuthenticatedUser? user) : IAuthenticationService
    {
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult(user);
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }
    private sealed class Work : IUnitOfWork
    {
        public int Saves { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { Saves++; return Task.FromResult(1); }
    }
    private sealed class Memory<T>(Func<T, Guid> key, params T[] initial) : IRepository<T> where T : class
    {
        public List<T> Items { get; } = [.. initial];
        public Task<T?> FindAsync(object[] keys, CancellationToken cancellationToken = default) => Task.FromResult(Items.SingleOrDefault(x => key(x) == (Guid)keys[0]));
        public Task<IReadOnlyList<TResult>> ListAsync<TResult>(Expression<Func<T, bool>> predicate, Expression<Func<T, TResult>> selector,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TResult>>(orderBy(Items.AsQueryable().Where(predicate)).Skip(skip).Take(take).Select(selector).ToArray());
        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(Items.AsQueryable().Count(predicate));
        public void Add(T entity) => Items.Add(entity);
        public void Update(T entity) { }
        public void Remove(T entity) => Items.Remove(entity);
    }
}
