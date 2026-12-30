using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.Policies;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Application.Tournaments;
using System.Text.Json;
namespace CorleonMatch.Application.Agent.Operations;
public static class TournamentRunHandler
{
    public static TournamentRunState State(TournamentRun r) => new(r.Id,r.TournamentId,r.Phase,r.MapIndex,r.Sequence,r.Alpha,r.Bravo,r.Endpoint,r.ActiveSlot!=null,r.ResultsJson);
    public static async Task<TournamentRunState> Handle(ClaimTournamentRunCommand c,IAuthenticationService auth,IRepository<Tournament> tournaments,IRepository<TournamentRun> runs,IRepository<AuditLog> audit,IUnitOfWork work,MatchRosterSnapshot snapshot,CancellationToken token)
    {
        var user=await auth.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var t=await tournaments.FindAsync([c.TournamentId],token) ?? throw new KeyNotFoundException();
        if (t.IsArchived) throw new KeyNotFoundException();
        var admin=user.CanManageAllAgentTournaments();
        if (!user.CanManageAgentTournament(t.HostUserId)) throw new UnauthorizedAccessException();
        if(c.RunId==Guid.Empty) throw new ArgumentException("Run identifier is required.");
        var previous=await runs.FindAsync([c.RunId],token);
        if(previous!=null)
        {
            if(previous.TournamentId!=t.Id || previous.OwnerUserId!=user.Id) throw new UnauthorizedAccessException();
            if (t.Status == TournamentStatus.Aborted && previous.ActiveSlot is not null)
            {
                previous.ReleaseForAbort();
                await work.SaveChangesAsync(token);
            }
            return State(previous);
        }
        if(await TournamentRunReservations.FindActiveAsync(tournaments,runs,work,token) is not null)
            throw new TournamentOperationRejectedException("AnotherTournamentActive", "Another tournament is active. Complete or explicitly stop its owned server first.");
        if(t.Version!=c.ExpectedVersion)
            throw new TournamentOperationRejectedException("TournamentChanged", "Tournament configuration changed; refresh it.");
        var before = TournamentAudit.Snapshot(t);
        try { t.Start(user.Id,admin); }
        catch (TournamentRosterNotReadyException error)
        { throw new TournamentOperationRejectedException("RosterNotReady", error.Message); }
        audit.Add(TournamentAudit.Record(user,t,AuditAction.Started,before));
        await snapshot.FreezeAsync(t,token);
        var run=TournamentRun.Claim(c.RunId,t.Id,user.Id); runs.Add(run);
        await work.SaveChangesAsync(token); return State(run);
    }
    public static async Task<TournamentRunState?> Handle(GetTournamentRunQuery c,IAuthenticationService auth,IRepository<Tournament> tournaments,IRepository<TournamentRun> runs,CancellationToken token)
    {
        var user=await auth.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var t=await tournaments.FindAsync([c.TournamentId],token) ?? throw new KeyNotFoundException();
        if (t.IsArchived) throw new KeyNotFoundException();
        if(!(user.HasPermission(Permissions.Tournaments.View) || user.HasPermission(Permissions.Tournaments.Create) || user.HasPermission(Permissions.Tournaments.ManageOwn) || user.CanManageAllAgentTournaments()) || (!user.CanManageAllAgentTournaments()&&t.HostUserId!=user.Id&&!t.Participants.Any(p=>p.UserId==user.Id&&p.Status!=ParticipantStatus.Withdrawn))) throw new UnauthorizedAccessException();
        var run=(await runs.ListAsync(r=>r.TournamentId==t.Id,r=>r,q=>q.OrderByDescending(r=>r.ActiveSlot!=null).ThenByDescending(r=>r.UpdatedDate).ThenByDescending(r=>r.UpdatedTime),0,1,token)).FirstOrDefault();
        return run==null?null:State(run);
    }
    public static async Task<TournamentRunState?> Handle(ObserveTournamentRunCommand c,IAuthenticationService auth,IRepository<Tournament> tournaments,IRepository<TournamentRun> runs,IRepository<AuditLog> audit,IUnitOfWork work,CancellationToken token)
    {
        var user=await auth.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var r = await runs.FindAsync([c.RunId], token);
        if (r is null) return null;
        var t = await tournaments.FindAsync([r.TournamentId], token);
        if (t is null || t.IsArchived) return null;
        if(r.OwnerUserId!=user.Id || !user.CanManageAgentTournament(t.HostUserId)) throw new UnauthorizedAccessException();
        if (t.Status == TournamentStatus.Aborted)
        {
            // Only a stopped Deathmatch snapshot may supplement an aborted run.
            // Never accept delayed completion evidence or reactivate its reservation.
            if (t.Kind == SessionKind.Deathmatch && c.Phase == "Stopped" && c.PlayerScores is { } stoppedScores)
            {
                if (c.MapIndex != r.MapIndex || c.Alpha != r.Alpha || c.Bravo != r.Bravo ||
                    !string.IsNullOrEmpty(c.Endpoint) || stoppedScores.Count > 32 ||
                    stoppedScores.Any(p => p is null || p.Kills < 0 || p.Deaths < 0 ||
                        !t.Participants.Any(member => member.UserId == p.UserId)) ||
                    stoppedScores.Select(p => p.UserId).Distinct(StringComparer.Ordinal).Count() != stoppedScores.Count)
                    throw new ArgumentException("Invalid stopped Deathmatch scores.");
                var existing = JsonSerializer.Deserialize<OperationalMapScore[]>(r.ResultsJson)!;
                if (existing.Length == 0 && c.Sequence > r.Sequence)
                {
                    r.Observe("Stopped", r.MapIndex, c.Sequence, r.Alpha, r.Bravo, "",
                        JsonSerializer.Serialize(new[] { new OperationalMapScore(r.MapIndex, r.Alpha, r.Bravo, stoppedScores) }));
                    await work.SaveChangesAsync(token);
                }
                else if (c.Sequence == r.Sequence && existing.SingleOrDefault()?.Players is { } savedScores &&
                    !savedScores.SequenceEqual(stoppedScores))
                    throw new InvalidOperationException("The saved Deathmatch report differs from the retry.");
            }
            if (r.ActiveSlot is not null)
            {
                r.ReleaseForAbort();
                await work.SaveChangesAsync(token);
            }
            // Delayed Agent observations cannot resume or overwrite an aborted run.
            return State(r);
        }
        if(c.Sequence==r.Sequence && c.Phase==r.Phase && c.MapIndex==r.MapIndex && c.Alpha==r.Alpha &&
            c.Bravo==r.Bravo && (c.Endpoint ?? "")==r.Endpoint)
        {
            if (t.Kind != SessionKind.Tournament && c.Phase == "MapComplete")
            {
                var final = JsonSerializer.Deserialize<OperationalMapScore[]>(r.ResultsJson)?.SingleOrDefault();
                if (final?.Players is null || c.PlayerScores is null || !final.Players.SequenceEqual(c.PlayerScores))
                    throw new InvalidOperationException("The saved match report differs from the retry.");
            }
            return State(r);
        }
        if(r.ActiveSlot==null) throw new InvalidOperationException("Run has ended.");
        var expectedRounds = t.Kind == SessionKind.Deathmatch ? 0 : t.Configuration.Rounds;
        if (c.MapIndex < 0 || c.MapIndex >= t.Maps.Count || c.Alpha < 0 || c.Bravo < 0 ||
            (long)c.Alpha + c.Bravo > expectedRounds) throw new ArgumentException("Invalid map score.");
        if (t.Kind != SessionKind.Tournament && c.Phase == "Warmup")
            throw new ArgumentException("Standalone matches have no warmup.");
        if (r.Phase == "Resetting" && c.Phase is "Prepared" or "Warmup" &&
            c.Phase != (t.Kind == SessionKind.Tournament ? "Warmup" : "Prepared"))
            throw new ArgumentException("The reset must return to the session's initial phase.");
        if (c.PlayerScores is { } scores)
        {
            var stoppedDeathmatch = t.Kind == SessionKind.Deathmatch && c.Phase == "Stopped";
            if (t.Kind == SessionKind.Tournament || (c.Phase != "MapComplete" && !stoppedDeathmatch) ||
                scores.Count > 32 || (!stoppedDeathmatch && scores.Count == 0) ||
                scores.Any(p => p is null || p.Kills < 0 || p.Deaths < 0 ||
                    !t.Participants.Any(member => member.UserId == p.UserId && member.Status == ParticipantStatus.Ready)) ||
                scores.Select(p => p.UserId).Distinct(StringComparer.Ordinal).Count() != scores.Count)
                throw new ArgumentException("Invalid match player scores.");
        }
        else if (t.Kind != SessionKind.Tournament && c.Phase == "MapComplete")
            throw new ArgumentException("Completed standalone matches require player scores.");
        if(c.Phase=="MapComplete" && c.Alpha+c.Bravo!=expectedRounds) throw new ArgumentException("Incomplete map result.");
        if(c.Phase=="Completed" && (r.Phase!="MapComplete" || r.MapIndex!=t.Maps.Count-1 || c.Alpha!=r.Alpha || c.Bravo!=r.Bravo)) throw new InvalidOperationException("All maps must finish before completion.");
        if(!string.IsNullOrEmpty(c.Endpoint) && (!Uri.TryCreate("tcp://"+c.Endpoint,UriKind.Absolute,out var endpoint)||endpoint.Port is <1 or >65535||endpoint.AbsolutePath!="/"||endpoint.Query.Length!=0||endpoint.Fragment.Length!=0||!System.Net.IPAddress.TryParse(endpoint.Host.Trim('[',']'),out _)||!string.IsNullOrEmpty(endpoint.UserInfo))) throw new ArgumentException("Invalid endpoint.");
        if (c.MapIndex > r.MapIndex && r.Phase != "MapComplete")
            throw new InvalidOperationException("Complete the current map before advancing.");
        var results=JsonSerializer.Deserialize<List<OperationalMapScore>>(r.ResultsJson)!;
        if (c.Phase == "Completed" && (results.Count != t.Maps.Count ||
            !results.Select(x => x.MapIndex).Order().SequenceEqual(Enumerable.Range(0, t.Maps.Count)) ||
            results.Any(x => x.Alpha < 0 || x.Bravo < 0 || x.Alpha + x.Bravo != expectedRounds)))
            throw new InvalidOperationException("Every map requires a completed score.");
        if (t.Kind != SessionKind.Tournament && r.Phase == "MapComplete" && c.Phase is not ("Completed" or "Stopped" or "Interrupted"))
            throw new InvalidOperationException("The standalone result is already final.");
        if(c.Phase=="MapComplete") { results.RemoveAll(x=>x.MapIndex==c.MapIndex); results.Add(new(c.MapIndex,c.Alpha,c.Bravo,c.PlayerScores)); }
        if (t.Kind == SessionKind.Deathmatch && c.Phase == "Stopped" && c.PlayerScores is not null && results.Count == 0)
            results.Add(new(c.MapIndex, c.Alpha, c.Bravo, c.PlayerScores));
        r.Observe(c.Phase,c.MapIndex,c.Sequence,c.Alpha,c.Bravo,c.Endpoint ?? "",JsonSerializer.Serialize(results));
        if(c.Phase=="Stopped"&&t.Status==TournamentStatus.Ongoing) { var before=TournamentAudit.Snapshot(t); t.Abort(user.Id,user.CanManageAllAgentTournaments()); audit.Add(TournamentAudit.Record(user,t,AuditAction.Aborted,before)); }
        if(c.Phase=="Completed") { var before=TournamentAudit.Snapshot(t); t.Complete(user.Id,user.CanManageAllAgentTournaments()); audit.Add(TournamentAudit.Record(user,t,AuditAction.Completed,before)); }
        await work.SaveChangesAsync(token); return State(r);
    }
}
