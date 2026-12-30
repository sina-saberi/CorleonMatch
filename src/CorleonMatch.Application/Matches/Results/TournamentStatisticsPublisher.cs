using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Application.Tournaments;

namespace CorleonMatch.Application.Matches.Results;

public sealed class TournamentStatisticsPublisher(IRepository<MapMatch> maps, IRepository<Tournament> tournaments,
    IRepository<TournamentRun> runs, IRepository<MatchAnalysisRevision> revisions, IRepository<MatchPlayer> players,
    IRepository<MatchPlayerResult> results, IRepository<MatchRound> rounds, IMatchExtraction extraction,
    IRepository<TournamentStatisticsSnapshot> snapshots, IUnitOfWork work, IEnumerable<ITournamentChangeNotification> notifications)
{
    public async Task NotifyAsync(Guid mapId, CancellationToken token)
    {
        var map = await maps.FindAsync([mapId], token) ?? throw new InvalidOperationException("Map snapshot missing.");
        foreach (var notification in notifications)
            await notification.ChangedAsync(map.TournamentId, operational: true);
    }

    public async Task PublishAsync(Guid mapId, CancellationToken token)
    {
        var map = await maps.FindAsync([mapId], token) ?? throw new InvalidOperationException("Map snapshot missing.");
        var tournament = await tournaments.FindAsync([map.TournamentId], token) ?? throw new InvalidOperationException("Tournament missing.");
        if (tournament.IsArchived) return;
        if (tournament.Kind != CorleonMatch.Domain.Tournaments.Enums.SessionKind.Tournament)
        {
            foreach (var notification in notifications)
                await notification.ChangedAsync(tournament.Id, operational: true);
            return;
        }
        var report = await GetTournamentResultsHandler.ReadAsync(tournament, runs, maps, revisions, players, results, rounds, extraction, token);
        var statistics = report.Statistics!;
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tournament.Id + ":" + statistics.FormulaVersion + ":" +
            string.Join(',', report.Maps.Select(m => $"{m.TournamentMapId}:{m.Completed}:{m.Analysis?.Id}"))))).ToLowerInvariant();
        if (await snapshots.FindAsync([fingerprint], token) != null) return;
        var now = DateTime.UtcNow;
        snapshots.Add(new() { Id = fingerprint, TournamentId = tournament.Id, FormulaVersion = statistics.FormulaVersion,
            ReportJson = JsonSerializer.Serialize(statistics), CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now) });
        await work.SaveChangesAsync(token);
        foreach (var notification in notifications)
            await notification.ChangedAsync(tournament.Id, operational: true);
    }
}
