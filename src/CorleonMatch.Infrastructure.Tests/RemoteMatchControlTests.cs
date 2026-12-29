using System.Linq.Expressions;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Realtime.Contracts.Commands;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class RemoteMatchControlTests
{
    [Theory]
    [InlineData(SessionKind.Casual, "Live")]
    [InlineData(SessionKind.Casual, "Paused")]
    [InlineData(SessionKind.Deathmatch, "Live")]
    [InlineData(SessionKind.Deathmatch, "Paused")]
    public async Task StandaloneResetReachesTheAgentOnlyForTheOwnedPlayableRun(SessionKind kind, string phase)
    {
        var match = Match(kind);
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, "host");
        run.Observe(phase, 0, 1, 0, 0, "", "[]");
        var agent = new Agent();
        var receipt = await RemoteAgentOperationHandler.Handle(new ExecuteRemoteAgentOperation(match.Id, match.Version, "reset"),
            new Operator(), new ReadRepository<Tournament>(match), new ReadRepository<TournamentRun>(run),
            agent, new ReadRepository<AuditLog>(), new Work(), default);
        Assert.True(receipt.Succeeded);
        Assert.Equal("reset", agent.Command?.Action);
        Assert.Equal(match.Id, agent.Command?.TournamentId);
    }

    [Theory]
    [InlineData("Prepared")]
    [InlineData("Interrupted")]
    [InlineData("MapComplete")]
    public async Task ResetStillRejectsUnavailableRunPhases(string phase)
    {
        var match = Match(SessionKind.Casual);
        var run = TournamentRun.Claim(Guid.NewGuid(), match.Id, "host");
        run.Observe(phase, 0, 1, 0, 0, "", "[]");
        var agent = new Agent();
        var error = await Assert.ThrowsAsync<TournamentOperationRejectedException>(() => RemoteAgentOperationHandler.Handle(
            new ExecuteRemoteAgentOperation(match.Id, match.Version, "reset"), new Operator(),
            new ReadRepository<Tournament>(match), new ReadRepository<TournamentRun>(run),
            agent, new ReadRepository<AuditLog>(), new Work(), default));
        Assert.Equal("OperationUnavailableInPhase", error.Code);
        Assert.Null(agent.Command);
    }

    [Fact]
    public async Task StandaloneWarmupRemainsForbidden()
    {
        var match = Match(SessionKind.Casual);
        var agent = new Agent();
        await Assert.ThrowsAsync<ArgumentException>(() => RemoteAgentOperationHandler.Handle(
            new ExecuteRemoteAgentOperation(match.Id, match.Version, "warmup"), new Operator(),
            new ReadRepository<Tournament>(match), new ReadRepository<TournamentRun>(),
            agent, new ReadRepository<AuditLog>(), new Work(), default));
        Assert.Null(agent.Command);
    }

    private static Tournament Match(SessionKind kind)
    {
        var match = Tournament.CreateCasual("host", "Match", "de_dust2", kind, "", new(), 8, []);
        match.Join("one"); match.SetReady("one", true);
        match.Join("two"); match.SetReady("two", true);
        match.AssignTeams("host", true, ["one"], ["two"]);
        match.Start("host", true);
        return match;
    }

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

    private sealed class Work : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class ReadRepository<T>(params T[] items) : IRepository<T> where T : class
    {
        public Task<T?> FindAsync(object[] keyValues, CancellationToken cancellationToken = default) => Task.FromResult(items.FirstOrDefault());
        public Task<IReadOnlyList<TResult>> ListAsync<TResult>(Expression<Func<T, bool>> predicate, Expression<Func<T, TResult>> selector,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TResult>>(orderBy(items.AsQueryable().Where(predicate)).Skip(skip).Take(take).Select(selector).ToArray());
        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(T entity) => throw new NotSupportedException();
        public void Update(T entity) => throw new NotSupportedException();
        public void Remove(T entity) => throw new NotSupportedException();
    }
}
