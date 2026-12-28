using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Operations;

public static class TournamentRunReservations
{
    public static async Task<TournamentRun?> FindActiveAsync(IRepository<Tournament> tournaments,
        IRepository<TournamentRun> runs, IUnitOfWork work, CancellationToken token)
    {
        var id = (await runs.ListAsync(run => run.ActiveSlot == 1, run => run.Id,
            query => query.OrderBy(run => run.Id), 0, 1, token)).SingleOrDefault();
        if (id == Guid.Empty) return null;
        var active = await runs.FindAsync([id], token);
        if (active?.ActiveSlot != 1) return null;
        var tournament = await tournaments.FindAsync([active.TournamentId], token);
        if (tournament?.Status != TournamentStatus.Aborted) return active;

        active.ReleaseForAbort();
        // Persist legacy reservation repair before an Agent can claim a new run.
        // The global unique index continues to serialize competing claims.
        await work.SaveChangesAsync(token);
        return null;
    }

    public static async Task ReleaseForAbortAsync(Guid tournamentId,
        IRepository<TournamentRun> runs, CancellationToken token)
    {
        var id = (await runs.ListAsync(run => run.TournamentId == tournamentId && run.ActiveSlot == 1,
            run => run.Id, query => query.OrderBy(run => run.Id), 0, 1, token)).SingleOrDefault();
        if (id == Guid.Empty) return;
        var run = await runs.FindAsync([id], token);
        run?.ReleaseForAbort();
    }
}
