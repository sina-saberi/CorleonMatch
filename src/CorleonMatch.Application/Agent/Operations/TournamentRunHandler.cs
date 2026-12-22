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
        var admin=user.CanManageAllAgentTournaments();
        if (!user.CanManageAgentTournament(t.HostUserId)) throw new UnauthorizedAccessException();
        if(c.RunId==Guid.Empty) throw new ArgumentException("Run identifier is required.");
        var previous=await runs.FindAsync([c.RunId],token);
        if(previous!=null) { if(previous.TournamentId!=t.Id || previous.OwnerUserId!=user.Id) throw new UnauthorizedAccessException(); return State(previous); }
        if(await runs.CountAsync(r=>r.ActiveSlot==1,token)>0)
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
        if (t is null) return null;
        if(r.OwnerUserId!=user.Id || !user.CanManageAgentTournament(t.HostUserId)) throw new UnauthorizedAccessException();
        if(c.Sequence==r.Sequence && c.Phase==r.Phase && c.MapIndex==r.MapIndex && c.Alpha==r.Alpha &&
            c.Bravo==r.Bravo && (c.Endpoint ?? "")==r.Endpoint) return State(r);
        if(r.ActiveSlot==null) throw new InvalidOperationException("Run has ended.");
        if(c.MapIndex<0||c.MapIndex>=t.Maps.Count || c.Alpha+c.Bravo>t.Configuration.Rounds) throw new ArgumentException("Invalid map score.");
        // Prepared official maps also use Warmup as the pre-start readiness phase;
        // they do not run deathmatch when no practice session is configured.
        if(c.Phase=="MapComplete" && c.Alpha+c.Bravo!=t.Configuration.Rounds) throw new ArgumentException("Incomplete map result.");
        if(c.Phase=="Completed" && (r.Phase!="MapComplete" || r.MapIndex!=t.Maps.Count-1 || c.Alpha!=r.Alpha || c.Bravo!=r.Bravo)) throw new InvalidOperationException("All maps must finish before completion.");
        if(!string.IsNullOrEmpty(c.Endpoint) && (!Uri.TryCreate("tcp://"+c.Endpoint,UriKind.Absolute,out var endpoint)||endpoint.Port is <1 or >65535||endpoint.AbsolutePath!="/"||endpoint.Query.Length!=0||endpoint.Fragment.Length!=0||!System.Net.IPAddress.TryParse(endpoint.Host.Trim('[',']'),out _)||!string.IsNullOrEmpty(endpoint.UserInfo))) throw new ArgumentException("Invalid endpoint.");
        if (c.MapIndex > r.MapIndex && r.Phase != "MapComplete")
            throw new InvalidOperationException("Complete the current map before advancing.");
        var results=JsonSerializer.Deserialize<List<MapScore>>(r.ResultsJson)!;
        if (c.Phase == "Completed" && (results.Count != t.Maps.Count ||
            !results.Select(x => x.MapIndex).Order().SequenceEqual(Enumerable.Range(0, t.Maps.Count)) ||
            results.Any(x => x.Alpha < 0 || x.Bravo < 0 || x.Alpha + x.Bravo != t.Configuration.Rounds)))
            throw new InvalidOperationException("Every map requires a completed score.");
        if(c.Phase=="MapComplete") { results.RemoveAll(x=>x.MapIndex==c.MapIndex); results.Add(new(c.MapIndex,c.Alpha,c.Bravo)); }
        r.Observe(c.Phase,c.MapIndex,c.Sequence,c.Alpha,c.Bravo,c.Endpoint ?? "",JsonSerializer.Serialize(results));
        if(c.Phase=="Stopped"&&t.Status==TournamentStatus.Ongoing) { var before=TournamentAudit.Snapshot(t); t.Abort(user.Id,user.CanManageAllAgentTournaments()); audit.Add(TournamentAudit.Record(user,t,AuditAction.Aborted,before)); }
        if(c.Phase=="Completed") { var before=TournamentAudit.Snapshot(t); t.Complete(user.Id,user.CanManageAllAgentTournaments()); audit.Add(TournamentAudit.Record(user,t,AuditAction.Completed,before)); }
        await work.SaveChangesAsync(token); return State(r);
    }
    private sealed record MapScore(int MapIndex,int Alpha,int Bravo);
}
