using System.Linq.Expressions;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class StandaloneResultsTests
{
    [Theory]
    [InlineData(SessionKind.Casual)]
    [InlineData(SessionKind.Deathmatch)]
    public async Task HostCanReadStandaloneReportsButTheyStayOutsideGlobalHistory(SessionKind kind)
    {
        var standalone = Tournament.CreateCasual("host", "Standalone", "de_mirage", kind, "", new(), 10, []);
        var tournament = Tournament.Create("host", "Cup", "", new(2026, 12, 28), new(18, 0), ["de_dust2"]);
        var source = new[] { standalone, tournament };
        var runs = source.Select(t =>
        {
            var run = TournamentRun.Claim(Guid.NewGuid(), t.Id, "host");
            var score = t.Kind == SessionKind.Deathmatch ? 0 : t.Configuration.Rounds;
            run.Observe("Prepared", 0, 1, 0, 0, "", "[]");
            run.Observe("Live", 0, 2, 0, 0, "", "[]");
            run.Observe("MapComplete", 0, 3, score, 0, "", $"[{{\"MapIndex\":0,\"Alpha\":{score},\"Bravo\":0}}]");
            return run;
        }).ToArray();
        var maps = source.Select(t => new MapMatch
        {
            TournamentId = t.Id, TournamentMapId = t.Maps.Single().Id, MapName = t.Maps.Single().MapName, SettingsJson = "{}"
        }).ToArray();
        var tournaments = new Memory<Tournament>(x => x.Id, source);
        var runRepo = new Memory<TournamentRun>(x => x.Id, runs);
        var mapRepo = new Memory<MapMatch>(x => x.Id, maps);
        var revisions = new Memory<MatchAnalysisRevision>(x => x.Id);
        var players = new Memory<MatchPlayer>(x => x.Id);
        var results = new Memory<MatchPlayerResult>(x => x.MatchPlayerId);
        var rounds = new Memory<MatchRound>(x => x.Id);
        var auth = new Auth("host");
        Task<TournamentResults> Read(Auth caller) => GetTournamentResultsHandler.Handle(new(standalone.Id), caller,
            tournaments, runRepo, mapRepo, revisions, players, results, rounds, new Extraction(), default);
        var report = await Read(auth);
        Assert.True(Assert.Single(report.Maps).Completed);
        Assert.Equal(kind == SessionKind.Deathmatch ? DeathmatchAnalysisPolicy.Version : CorleonMatch.Domain.Matches.Statistics.CorleonRating.Version, report.Statistics!.FormulaVersion);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read(new Auth("outsider")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Read(new Auth("host", reports: false)));
        var history = await GetHistoricalResultsHandler.Handle(new(), auth, tournaments, runRepo, mapRepo, revisions,
            players, results, rounds, new Memory<MatchCapture>(x => x.Id), new Extraction(), default);
        Assert.Equal(tournament.Id, Assert.Single(history.Matches).TournamentId);

        standalone.Archive("host", true);
        tournament.Archive("host", true);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Read(auth));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => GetTournamentResultsHandler.Handle(new(tournament.Id),
            auth, tournaments, runRepo, mapRepo, revisions, players, results, rounds, new Extraction(), default));
        var hidden = await GetHistoricalResultsHandler.Handle(new(), auth, tournaments, runRepo, mapRepo, revisions,
            players, results, rounds, new Memory<MatchCapture>(x => x.Id), new Extraction(), default);
        Assert.Empty(hidden.Matches);
        Assert.Null(hidden.NextSkip);

        tournament.Restore("host", true);
        var restored = await GetHistoricalResultsHandler.Handle(new(), auth, tournaments, runRepo, mapRepo, revisions,
            players, results, rounds, new Memory<MatchCapture>(x => x.Id), new Extraction(), default);
        Assert.Equal(tournament.Id, Assert.Single(restored.Matches).TournamentId);
    }

    private sealed class Auth(string id, bool reports = true) : IAuthenticationService
    {
        public Task<AuthenticatedUser?> CurrentUserAsync() => Task.FromResult<AuthenticatedUser?>(new(id, id, [])
        { GrantedPermissions = reports ? [Permissions.Reports.View, Permissions.Tournaments.Create] : [Permissions.Tournaments.Create] });
        public Task<bool> LoginAsync(string userName, string password) => throw new NotSupportedException();
        public Task LogoutAsync() => throw new NotSupportedException();
        public Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword) => throw new NotSupportedException();
    }
    private sealed class Extraction : IMatchExtraction
    {
        public bool Enabled => true;
        public Task<ExtractionResult> ExtractAsync(MatchAnalysisRevision revision, MatchArtifact demo, MatchArtifact manifest,
            IReadOnlyList<MatchArtifact> logs, IReadOnlyList<MatchPlayer> players, string settingsJson, CancellationToken token) => throw new NotSupportedException();
    }
    private sealed class Memory<T>(Func<T, Guid> key, params T[] items) : IRepository<T> where T : class
    {
        public Task<T?> FindAsync(object[] keys, CancellationToken cancellationToken = default) => Task.FromResult(items.SingleOrDefault(x => key(x) == (Guid)keys[0]));
        public Task<IReadOnlyList<R>> ListAsync<R>(Expression<Func<T, bool>> predicate, Expression<Func<T, R>> selector,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<R>>(orderBy(items.AsQueryable().Where(predicate)).Skip(skip).Take(take).Select(selector).ToArray());
        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(items.AsQueryable().Count(predicate));
        public void Add(T entity) => throw new NotSupportedException();
        public void Update(T entity) => throw new NotSupportedException();
        public void Remove(T entity) => throw new NotSupportedException();
    }
}
