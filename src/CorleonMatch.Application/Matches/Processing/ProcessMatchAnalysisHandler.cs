using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Application.Matches.Results;

namespace CorleonMatch.Application.Matches.Processing;

public sealed record ProcessMatchAnalysis(Guid RevisionId);

public sealed record ExtractionResult(string ObjectKey, string DiagnosticsJson, IReadOnlyList<ExtractedRound> Rounds, IReadOnlyList<ExtractedPlayerResult> PlayerResults,
    ExtractedStatistics? Statistics = null);

public interface IMatchExtraction
{
    bool Enabled { get; }
    Task<ExtractionResult> ExtractAsync(MatchAnalysisRevision revision, MatchArtifact demo, MatchArtifact manifest, IReadOnlyList<MatchArtifact> logs, IReadOnlyList<MatchPlayer> players, string settingsJson, CancellationToken token);
}

public static class ProcessMatchAnalysisHandler
{
    public static async Task Handle(ProcessMatchAnalysis command,
        IRepository<MatchAnalysisRevision> revisions, IRepository<MatchArtifact> artifacts,
        IRepository<MatchPlayer> players, IRepository<MapMatch> mapMatches, IRepository<MatchRound> rounds, IRepository<MatchPlayerResult> playerResults,
        IUnitOfWork work, IMatchExtraction extraction, CancellationToken token, TournamentStatisticsPublisher? publisher = null)
    {
        if (!extraction.Enabled) return;
        var revision = await revisions.FindAsync([command.RevisionId], token);
        if (revision is null || revision.Status != AnalysisStatus.Pending) return;
        revision.Begin(DateTime.UtcNow);
        // The concurrency token prevents two handlers from claiming the same job.
        await work.SaveChangesAsync(token);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromMinutes(10));
        try
        {
            var demos = await artifacts.ListAsync(x => x.MatchCaptureId == revision.MatchCaptureId &&
                x.Role == MatchArtifactRole.Demo, x => x, q => q.OrderBy(x => x.Ordinal), 0, 2, limit.Token);
            if (demos.Count != 1) throw new InvalidOperationException("Exactly one demo is required.");
            var manifests = await artifacts.ListAsync(x => x.MatchCaptureId == revision.MatchCaptureId &&
                x.Role == MatchArtifactRole.Manifest, x => x, q => q.OrderBy(x => x.Ordinal), 0, 2, limit.Token);
            if (manifests.Count != 1) throw new InvalidOperationException("Exactly one manifest is required.");
            var logs = await artifacts.ListAsync(x => x.MatchCaptureId == revision.MatchCaptureId &&
                (x.Role == MatchArtifactRole.ConsoleLog || x.Role == MatchArtifactRole.NativeLog),
                x => x, q => q.OrderBy(x => x.Ordinal), 0, 64, limit.Token);
            var roster = await players.ListAsync(x => x.MapMatchId == revision.MapMatchId,
                x => x, q => q.OrderBy(x => x.Id), 0, 64, limit.Token);
            var mapMatch = await mapMatches.FindAsync([revision.MapMatchId], limit.Token)
                ?? throw new InvalidOperationException("Map match snapshot is missing.");
            var result = await extraction.ExtractAsync(revision, demos[0], manifests[0], logs, roster, mapMatch.SettingsJson, limit.Token);
            using var settings = JsonDocument.Parse(mapMatch.SettingsJson);
            if (settings.RootElement.TryGetProperty("kind", out var kind) && kind.GetString() == "Deathmatch")
                DeathmatchAnalysisPolicy.Validate(result, roster);
            else
                ExtractedAnalysisPolicy.Validate(result, roster);
            foreach (var item in result.Rounds)
                rounds.Add(new MatchRound { AnalysisRevisionId = revision.Id, Sequence = item.Sequence,
                    Segment = item.Segment, StartTick = item.StartTick, EndTick = item.EndTick,
                    Eligible = item.Eligible,
                    CounterTerroristTeam = Enum.TryParse<CorleonMatch.Domain.Tournaments.Enums.TeamSide>(item.CounterTerroristTeam, out var ct) ? ct : null,
                    Winner = Enum.TryParse<CorleonMatch.Domain.Tournaments.Enums.TeamSide>(item.Winner, out var winner) ? winner : null,
                    Reason = item.Reason, ProvenanceJson = item.ProvenanceJson });
            foreach (var item in result.PlayerResults)
                playerResults.Add(new MatchPlayerResult { AnalysisRevisionId = revision.Id, MapMatchId = revision.MapMatchId,
                    MatchPlayerId = item.MatchPlayerId, EligibleRounds = item.EligibleRounds, Kills = item.Kills,
                    Deaths = item.Deaths, Assists = item.Assists, Headshots = item.Headshots,
                    EffectiveEnemyDamage = item.EffectiveEnemyDamage, EligibleShots = item.EligibleShots,
                    EnemyHitShots = item.EnemyHitShots, CoverageJson = item.CoverageJson,
                    CombatBreakdownJson = item.CombatBreakdown is null ? null : JsonSerializer.Serialize(item.CombatBreakdown) });
            revision.Finish(DateTime.UtcNow, result.ObjectKey, result.DiagnosticsJson,
                result.Statistics is null ? null : JsonSerializer.Serialize(result.Statistics));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            // Do not persist exception messages which may include infrastructure details.
            revision.Fail(DateTime.UtcNow, JsonSerializer.Serialize(new { reason = error.GetType().Name }));
        }
        await work.SaveChangesAsync(token);
        if (revision.Status == AnalysisStatus.Succeeded && publisher is not null)
            await publisher.PublishAsync(revision.MapMatchId, token);
        else if (publisher is not null)
            await publisher.NotifyAsync(revision.MapMatchId, token);
    }
}
