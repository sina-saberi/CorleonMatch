using System.Text.Json;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Players;

public sealed class PlayerCareerQuery(ApplicationDbContext db) : IPlayerCareerQuery
{
    public async Task<IReadOnlyDictionary<string, PlayerCareerSummary>> ReadAsync(string[] playerIds, string? hostUserId, CancellationToken token)
    {
        var accumulator = new PlayerCareerAccumulator();
        if (playerIds.Length == 0) return accumulator.Summaries();
        const int batchSize = 128;
        for (var skip = 0; ; skip += batchSize)
        {
            var maps = await MapQuery(playerIds, hostUserId).Skip(skip).Take(batchSize).ToArrayAsync(token);
            if (maps.Length == 0) break;
            var completed = maps.Where(m => PlayerCareerAccumulator.Score(m) != null).ToArray();
            if (completed.Length > 0)
            {
                var ids = completed.Select(m => m.MapMatchId).ToArray();
                var revisions = completed.Where(m => m.RevisionId != null).Select(m => m.RevisionId!.Value).ToArray();
                var players = (await PlayerQuery(ids, playerIds, revisions).ToArrayAsync(token)).ToLookup(p => p.MapMatchId);
                foreach (var map in completed) accumulator.Add(map, players[map.MapMatchId]);
            }
            if (maps.Length < batchSize) break;
        }
        return accumulator.Summaries();
    }

    internal IQueryable<PlayerCareerMap> MapQuery(string[] playerIds, string? hostUserId) =>
        from match in db.Set<MapMatch>().AsNoTracking()
        join tournament in db.Set<Tournament>() on match.TournamentId equals tournament.Id
        join map in db.Set<TournamentMap>() on match.TournamentMapId equals map.Id
        where !tournament.IsArchived && tournament.Kind == SessionKind.Tournament && (hostUserId == null || tournament.HostUserId == hostUserId) &&
            db.Set<MatchPlayer>().Any(p => p.MapMatchId == match.Id && playerIds.Contains(p.UserId))
        orderby match.Id
        select new PlayerCareerMap(match.Id,
            db.Set<MatchAnalysisRevision>().Where(r => r.MapMatchId == match.Id && r.Status == AnalysisStatus.Succeeded)
                .OrderByDescending(r => r.CreatedDate).ThenByDescending(r => r.CreatedTime).ThenByDescending(r => r.Id)
                .Select(r => (Guid?)r.Id).FirstOrDefault(),
            db.Set<TournamentMap>().Count(m => m.TournamentId == tournament.Id && m.Order < map.Order), tournament.Configuration.Rounds,
            db.Set<TournamentRun>().Where(r => r.TournamentId == tournament.Id).OrderByDescending(r => r.ActiveSlot != null)
                .ThenByDescending(r => r.UpdatedDate).ThenByDescending(r => r.UpdatedTime).ThenByDescending(r => r.Id)
                .Select(r => r.ResultsJson).FirstOrDefault(),
            db.Set<MatchAnalysisRevision>().Where(r => r.MapMatchId == match.Id && r.Status == AnalysisStatus.Succeeded)
                .OrderByDescending(r => r.CreatedDate).ThenByDescending(r => r.CreatedTime).ThenByDescending(r => r.Id)
                .Select(r => r.StatisticsJson).FirstOrDefault());

    internal IQueryable<PlayerCareerEntry> PlayerQuery(Guid[] mapIds, string[] playerIds, Guid[] revisionIds) =>
        from player in db.Set<MatchPlayer>().AsNoTracking()
        join team in db.Set<TournamentTeam>() on player.TournamentTeamId equals team.Id
        join result in db.Set<MatchPlayerResult>().Where(r => revisionIds.Contains(r.AnalysisRevisionId))
            on player.Id equals result.MatchPlayerId into results
        from result in results.DefaultIfEmpty()
        where mapIds.Contains(player.MapMatchId) && playerIds.Contains(player.UserId)
        select new PlayerCareerEntry(player.MapMatchId, player.Id, player.UserId, team.Side,
            result == null ? null : result.EligibleRounds, result == null ? null : result.Kills, result == null ? null : result.Deaths);
}

internal sealed record PlayerCareerMap(Guid MapMatchId, Guid? RevisionId, int MapIndex, int Rounds, string? ResultsJson, string? StatisticsJson);
internal sealed record PlayerCareerEntry(Guid MapMatchId, Guid MatchPlayerId, string UserId, TeamSide Team, int? Rounds, int? Kills, int? Deaths);

internal sealed class PlayerCareerAccumulator
{
    private const string Formula = "corleon-rating-v1";
    private readonly Dictionary<string, Totals> totals = [];

    internal static MapScore? Score(PlayerCareerMap map)
    {
        if (map.ResultsJson is null) return null;
        try
        {
            var scores = JsonSerializer.Deserialize<MapScore?[]>(map.ResultsJson) ?? [];
            var valid = scores.Where(s => s != null && s.MapIndex == map.MapIndex && s.Alpha >= 0 && s.Bravo >= 0 &&
                (long)s.Alpha + s.Bravo == map.Rounds).ToArray();
            return valid.Length == 1 ? valid[0] : null;
        }
        catch (JsonException) { return null; }
    }

    public void Add(PlayerCareerMap map, IEnumerable<PlayerCareerEntry> players)
    {
        var score = Score(map);
        if (score is null) return;
        RatingEvidence? evidence = null;
        if (map.StatisticsJson is not null)
        {
            try { evidence = JsonSerializer.Deserialize<RatingEvidence>(map.StatisticsJson); }
            catch (JsonException) { /* Missing rating evidence must not hide operational results. */ }
        }
        var ratings = evidence?.FormulaVersion == Formula ? evidence.Players : null;
        foreach (var player in players.Where(p => p.Rounds != 0))
        {
            if (!totals.TryGetValue(player.UserId, out var total)) totals[player.UserId] = total = new();
            total.Matches++;
            if (player.Team == TeamSide.Alpha ? score.Alpha > score.Bravo : score.Bravo > score.Alpha) total.Wins++;
            if (player.Kills is { } kills && player.Deaths is { } deaths) { total.Kills += kills; total.Deaths += deaths; }
            var rating = ratings?.FirstOrDefault(r => r.MatchPlayerId == player.MatchPlayerId && r.FormulaVersion == Formula)?.Rating;
            if (rating != null && player.Rounds is > 0)
            {
                total.WeightedRating += rating.Value * player.Rounds.Value;
                total.RatedRounds += player.Rounds.Value;
            }
        }
    }

    public IReadOnlyDictionary<string, PlayerCareerSummary> Summaries() => totals.ToDictionary(p => p.Key, p =>
        new PlayerCareerSummary(p.Value.Matches, p.Value.Deaths == 0 ? null : (double)p.Value.Kills / p.Value.Deaths,
            (double)p.Value.Wins / p.Value.Matches, p.Value.RatedRounds == 0 ? null : p.Value.WeightedRating / p.Value.RatedRounds));

    internal sealed record MapScore(int MapIndex, int Alpha, int Bravo);
    private sealed record RatingEvidence(string FormulaVersion, RatingPlayer[]? Players);
    private sealed record RatingPlayer(Guid MatchPlayerId, decimal? Rating, string FormulaVersion);
    private sealed class Totals
    {
        public int Matches, Wins;
        public long Kills, Deaths, RatedRounds;
        public decimal WeightedRating;
    }
}
