using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using Wolverine;

namespace CorleonMatch.Application.Matches.Processing;

public sealed record DispatchMatchAnalysis;

public static class DispatchMatchAnalysisHandler
{
    public static async Task Handle(DispatchMatchAnalysis command,
        IRepository<MatchAnalysisRevision> revisions, IUnitOfWork work,
        IMatchExtraction extraction, IMessageBus bus, CancellationToken token)
    {
        if (!extraction.Enabled) return;
        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(-15);
        var date = DateOnly.FromDateTime(cutoff);
        var time = TimeOnly.FromDateTime(cutoff);
        var expired = await revisions.ListAsync(x => x.Status == AnalysisStatus.Processing &&
            x.StartedDate != null && x.StartedTime != null &&
            (x.StartedDate < date || (x.StartedDate == date && x.StartedTime <= time)),
            x => x.Id, q => q.OrderBy(x => x.StartedDate).ThenBy(x => x.StartedTime), 0, 16, token);
        foreach (var id in expired)
        {
            var revision = await revisions.FindAsync([id], token);
            if (revision is null || revision.Status != AnalysisStatus.Processing) continue;
            revision.Recover(now);
        }
        if (expired.Count > 0) await work.SaveChangesAsync(token);
        var pending = await revisions.ListAsync(x => x.Status == AnalysisStatus.Pending,
            x => x.Id, q => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.CreatedTime), 0, 1, token);
        foreach (var id in pending)
            await bus.InvokeAsync(new ProcessMatchAnalysis(id), token);
    }
}
