using System.Text.Json;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Matches.Results;

public sealed record GetTournamentResults(Guid TournamentId, bool Historical = false);
public sealed record TournamentResults(Guid TournamentId, bool AnalysisEnabled, string Publication,
    IReadOnlyList<TournamentMapResult> Maps, TournamentStatisticsReport? Statistics = null);
public sealed record TournamentMapResult(Guid TournamentMapId, Guid? MapMatchId, string Name, int MapIndex,
    bool Completed, int? AlphaScore, int? BravoScore, string AnalysisStatus, AnalysisSummary? Analysis,
    IReadOnlyList<TournamentPlayerResult> Players, IReadOnlyList<AnalysisRound> Rounds, ExtractedStatistics? Statistics = null);
public sealed record TournamentPlayerResult(string UserId, string Name, bool IsBot, string Team,
    int? Rounds, int? Kills, int? Deaths, int? Assists, int? Headshots, int? EffectiveEnemyDamage,
    int? Shots, int? Hits, string CoverageJson, PlayerCombatBreakdown? CombatBreakdown, Guid MatchPlayerId);

public static class GetTournamentResultsHandler
{
    public static async Task<TournamentResults> Handle(GetTournamentResults query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IRepository<TournamentRun> runs,
        IRepository<MapMatch> matches, IRepository<MatchAnalysisRevision> revisions, IRepository<MatchPlayer> players,
        IRepository<MatchPlayerResult> results, IRepository<MatchRound> rounds, IMatchExtraction extraction, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!user.HasPermission(Permissions.Reports.View)) throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([query.TournamentId], token) ?? throw new KeyNotFoundException();
        if (tournament.IsArchived) throw new KeyNotFoundException();
        if (!user.CanViewTournament(tournament.HostUserId) &&
            !(tournament.Kind != SessionKind.Tournament && user.CanViewOwnTournaments() &&
              tournament.Participants.Any(p => p.UserId == user.Id && p.Status != ParticipantStatus.Withdrawn)))
            throw new UnauthorizedAccessException();
        return await ReadAsync(tournament, runs, matches, revisions, players, results, rounds, extraction, token);
    }

    public static async Task<TournamentResults> ReadAsync(Tournament tournament, IRepository<TournamentRun> runs,
        IRepository<MapMatch> matches, IRepository<MatchAnalysisRevision> revisions, IRepository<MatchPlayer> players,
        IRepository<MatchPlayerResult> results, IRepository<MatchRound> rounds, IMatchExtraction extraction, CancellationToken token)
    {
        var run = (await runs.ListAsync(x => x.TournamentId == tournament.Id, x => x,
            q => q.OrderByDescending(x => x.ActiveSlot != null).ThenByDescending(x => x.UpdatedDate).ThenByDescending(x => x.UpdatedTime),
            0, 1, token)).FirstOrDefault();
        StoredMapScore[] scores = [];
        if (run is not null)
        {
            try { scores = JsonSerializer.Deserialize<StoredMapScore[]>(run.ResultsJson) ?? []; }
            catch (JsonException) { /* A missing/corrupt historical score is unknown, never zero. */ }
        }
        var mapRows = await matches.ListAsync(x => x.TournamentId == tournament.Id, x => x,
            q => q.OrderBy(x => x.Id), 0, 256, token);
        var output = new List<TournamentMapResult>();
        var index = 0;
        foreach (var map in tournament.Maps.OrderBy(x => x.Order))
        {
            var mapIndex = index++;
            var match = mapRows.SingleOrDefault(x => x.TournamentMapId == map.Id);
            var score = scores.SingleOrDefault(x => x.MapIndex == mapIndex && x.Alpha >= 0 && x.Bravo >= 0 &&
                x.Alpha + x.Bravo == (tournament.Kind == SessionKind.Deathmatch ? 0 : tournament.Configuration.Rounds));
            var current = run?.MapIndex == mapIndex && run.Phase is "Live" or "Paused" or "MapComplete" or "Completed";
            MatchAnalysisRevision? revision = null;
            string? processingStatus = null;
            IReadOnlyList<TournamentPlayerResult> stats = [];
            IReadOnlyList<AnalysisRound> roundRows = [];
            if (match is not null)
            {
                // Keep the last successful report available while exposing an active retry.
                var latest = (await revisions.ListAsync(x => x.MapMatchId == match.Id, x => x,
                    q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenByDescending(x => x.Id), 0, 1, token)).FirstOrDefault();
                if (latest?.Status is AnalysisStatus.Pending or AnalysisStatus.Processing)
                    processingStatus = latest.Status.ToString();
                revision = (await revisions.ListAsync(x => x.MapMatchId == match.Id && x.Status == AnalysisStatus.Succeeded, x => x,
                    q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenByDescending(x => x.Id), 0, 1, token)).FirstOrDefault();
                revision ??= (await revisions.ListAsync(x => x.MapMatchId == match.Id, x => x,
                    q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.CreatedTime).ThenByDescending(x => x.Id), 0, 1, token)).FirstOrDefault();
                var roster = await players.ListAsync(x => x.MapMatchId == match.Id, x => x,
                    q => q.OrderBy(x => x.Id), 0, 64, token);
                var revisionId = revision?.Status == AnalysisStatus.Succeeded ? revision.Id : Guid.Empty;
                var playerRows = await results.ListAsync(x => x.AnalysisRevisionId == revisionId, x => x,
                    q => q.OrderBy(x => x.MatchPlayerId), 0, 64, token);
                var byPlayer = playerRows.ToDictionary(x => x.MatchPlayerId);
                stats = roster.Select(p =>
                {
                    byPlayer.TryGetValue(p.Id, out var r);
                    var team = tournament.Teams.Single(x => x.Id == p.TournamentTeamId).Side.ToString();
                    return new TournamentPlayerResult(p.UserId, p.DisplayName, p.IsBot, team,
                        r?.EligibleRounds, r?.Kills, r?.Deaths, r?.Assists, r?.Headshots, r?.EffectiveEnemyDamage,
                        r?.EligibleShots, r?.EnemyHitShots, r?.CoverageJson ?? "{}", ReadBreakdown(r?.CombatBreakdownJson), p.Id);
                }).ToArray();
                roundRows = await rounds.ListAsync(x => x.AnalysisRevisionId == revisionId,
                    x => new AnalysisRound(x.Sequence, x.Eligible, x.Winner == null ? null : x.Winner.ToString(),
                        x.CounterTerroristTeam == null ? null : x.CounterTerroristTeam.ToString()),
                    q => q.OrderBy(x => x.Sequence), 0, 256, token);
            }
            var summary = revision is null ? null : new AnalysisSummary(revision.Id, revision.MapMatchId, revision.Version,
                revision.Status.ToString(), "Draft", revision.Status == AnalysisStatus.Failed ? "AnalysisFailed" : "None",
                revision.ExtractorVersion, revision.PolicyVersion, revision.AttemptCount, revision.CreatedDate, revision.CreatedTime);
            output.Add(new(map.Id, match?.Id, map.MapName, mapIndex, score is not null,
                score?.Alpha ?? (current ? run!.Alpha : null), score?.Bravo ?? (current ? run!.Bravo : null),
                processingStatus ?? revision?.Status.ToString() ?? (score is not null ? "AwaitingUpload" : "NotCaptured"), summary, stats, roundRows, ReadStatistics(revision?.StatisticsJson)));
        }
        // Server scores are operational results. Extraction is always draft, never ranking publication.
        return new(tournament.Id, extraction.Enabled, "Draft", output, TournamentStatisticsCalculator.Build(output, tournament.Kind == SessionKind.Deathmatch));
    }

    private static ExtractedStatistics? ReadStatistics(string? json)
    {
        if (json is null) return null;
        try { return JsonSerializer.Deserialize<ExtractedStatistics>(json); }
        catch (JsonException) { return null; }
    }

    private static PlayerCombatBreakdown? ReadBreakdown(string? json)
    {
        if (json is null) return null;
        try { return JsonSerializer.Deserialize<PlayerCombatBreakdown>(json); }
        catch (JsonException) { return null; }
    }

    private sealed record StoredMapScore(int MapIndex, int Alpha, int Bravo);
}
