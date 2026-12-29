using System.Linq.Expressions;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class TournamentCatalogTests
{
    [Theory]
    [InlineData("[]", 0, true, null)]
    [InlineData("broken", 0, false, null)]
    [InlineData("[null]", 0, true, null)]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":16,\"Bravo\":14}]", 1, true, "Alpha")]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":15,\"Bravo\":15}]", 1, true, "Draw")]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":14,\"Bravo\":16}]", 1, true, "Bravo")]
    [InlineData("[{\"MapIndex\":1,\"Alpha\":16,\"Bravo\":14}]", 0, true, null)]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":2,\"Bravo\":1}]", 0, true, null)]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":16,\"Bravo\":14},{\"MapIndex\":0,\"Alpha\":16,\"Bravo\":14}]", 0, true, null)]
    public async Task CatalogSummariesUseStoredScoresAndBoundedTranslatableQueries(string json, int completed, bool available, string? winner)
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=unused;Username=unused").Options);
        var tournament = Tournament.Create("host", "Cup", "", new(2026, 12, 29), new(18, 0), ["de_dust2"], new(rounds: 30, switchAfter: 15));
        var run = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, "host");
        run.Observe("Live", 0, 1, 0, 0, "", json);
        var tournaments = new QueryRepository<Tournament>(db, [tournament]);
        var runs = new QueryRepository<TournamentRun>(db, [run]);
        var item = Assert.Single(await GetTournamentCatalogHandler.Handle(new(), new Auth(), tournaments, runs, default));
        Assert.Equal(completed, item.CompletedMatches);
        Assert.Equal(available, item.MapProgressAvailable);
        Assert.Equal(winner, item.Winner);
        Assert.Equal(1, tournaments.Reads);
        Assert.Equal(1, runs.Reads);
        Assert.Contains("LIMIT 1", runs.Sql);
    }

    [Fact]
    public async Task CatalogKeepsMissingRunUnknownAndDoesNotReadRunsForEmptyCatalog()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=unused;Username=unused").Options);
        var tournament = Tournament.Create("host", "Cup", "", new(2026, 12, 29), new(18, 0), ["de_dust2"]);
        var runs = new QueryRepository<TournamentRun>(db, []);
        var item = Assert.Single(await GetTournamentCatalogHandler.Handle(new(), new Auth(),
            new QueryRepository<Tournament>(db, [tournament]), runs, default));
        Assert.False(item.MapProgressAvailable);
        Assert.Null(item.Winner);
        var emptyRuns = new QueryRepository<TournamentRun>(db, []);
        Assert.Empty(await GetTournamentCatalogHandler.Handle(new(), new Auth(),
            new QueryRepository<Tournament>(db, []), emptyRuns, default));
        Assert.Equal(0, emptyRuns.Reads);
    }

    [Fact]
    public async Task CatalogUsesActiveRunAndRequiresEveryMapBeforeDeclaringWinner()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=unused;Username=unused").Options);
        var tournament = Tournament.Create("host", "Cup", "", new(2026, 12, 29), new(18, 0), ["de_dust2", "de_inferno"]);
        var active = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, "host");
        active.Observe("Live", 0, 1, 0, 0, "", "[{\"MapIndex\":0,\"Alpha\":10,\"Bravo\":6}]");
        var historical = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, "host");
        historical.Observe("Stopped", 0, 1, 0, 0, "", "[]");
        var hidden = Tournament.Create("another-host", "Hidden", "", new(2026, 12, 29), new(18, 0), ["de_dust2"]);
        var tournaments = new QueryRepository<Tournament>(db, [tournament, hidden]);
        var runs = new QueryRepository<TournamentRun>(db, [historical, active]);
        var partial = Assert.Single(await GetTournamentCatalogHandler.Handle(new(), new Auth(), tournaments, runs, default));
        Assert.Equal(tournament.Id, partial.Id);
        Assert.Equal(1, partial.CompletedMatches);
        Assert.Null(partial.Winner);
        active.Observe("Completed", 1, 2, 0, 0, "", "[{\"MapIndex\":0,\"Alpha\":10,\"Bravo\":6},{\"MapIndex\":1,\"Alpha\":6,\"Bravo\":10}]");
        var complete = Assert.Single(await GetTournamentCatalogHandler.Handle(new(), new Auth(), tournaments, runs, default));
        Assert.Equal(2, complete.CompletedMatches);
        Assert.Equal("Draw", complete.Winner);
    }

    private sealed class Auth : IAuthenticationService
    {
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult<AuthenticatedUser?>(new("host", "host", [])
            { GrantedPermissions = [Permissions.Tournaments.Create] });
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }

    // Validate the actual handler expressions with the PostgreSQL provider, without connecting or mutating data.
    private sealed class QueryRepository<T>(ApplicationDbContext db, T[] rows) : IRepository<T> where T : class
    {
        public int Reads { get; private set; }
        public string Sql { get; private set; } = "";
        public Task<IReadOnlyList<R>> ListAsync<R>(Expression<Func<T, bool>> predicate, Expression<Func<T, R>> selector,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy, int skip, int take, CancellationToken cancellationToken = default)
        {
            Reads++;
            Sql = orderBy(db.Set<T>().AsNoTracking().Where(predicate)).Skip(skip).Take(take).Select(selector).ToQueryString();
            return Task.FromResult<IReadOnlyList<R>>(orderBy(rows.AsQueryable().Where(predicate)).Skip(skip).Take(take).Select(selector).ToArray());
        }
        public Task<T?> FindAsync(object[] keyValues, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(T entity) => throw new NotSupportedException();
        public void Update(T entity) => throw new NotSupportedException();
        public void Remove(T entity) => throw new NotSupportedException();
    }
}
