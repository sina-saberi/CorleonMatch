using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CorleonMatch.Application;
using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Telemetry;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Wolverine;

var target = Guid.Parse(Environment.GetEnvironmentVariable("STATISTICS_TOURNAMENT_ID") ?? throw new InvalidOperationException("Target tournament required."));
var directory = Environment.GetEnvironmentVariable("STATISTICS_ACCEPTANCE_OUTPUT") ?? throw new InvalidOperationException("Output directory required.");
Directory.CreateDirectory(directory);
var requestFile = Path.Combine(directory,"request-id.txt");
var request = File.Exists(requestFile) ? Guid.Parse(File.ReadAllText(requestFile)) : Guid.NewGuid();
if (!File.Exists(requestFile)) File.WriteAllText(requestFile,request.ToString());
var builder = Host.CreateDefaultBuilder().AddApplication();
builder.ConfigureLogging(logging=>logging.ClearProviders().AddConsole().SetMinimumLevel(LogLevel.Warning));
builder.ConfigureServices((context,services)=>
{
    services.AddInfrastructure(context.Configuration);
    // Keep the existing debugger/Web/dispatcher untouched. This administrative
    // in-process host runs only the explicitly selected supported commands.
    foreach(var service in services.Where(d=>d.ServiceType==typeof(IHostedService)&&d.ImplementationType==typeof(MatchAnalysisDispatcher)).ToArray())services.Remove(service);
});
using var host=builder.Build();
await host.StartAsync();
try
{
    using var scope=host.Services.CreateScope();
    var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var manager=scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var adminRole=await db.Roles.Where(r=>r.Name==SystemRoles.Administrator).Select(r=>r.Id).SingleAsync();
    var adminIds=await db.UserRoles.Where(r=>r.RoleId==adminRole).Select(r=>r.UserId).ToArrayAsync();
    var configured=Environment.GetEnvironmentVariable("STATISTICS_ADMIN_USER");
    var user=configured is not null ? await manager.FindByNameAsync(configured) : await db.Users.Where(u=>adminIds.Contains(u.Id)&&!u.IsDisabled).SingleAsync();
    var password=Environment.GetEnvironmentVariable("STATISTICS_ADMIN_PASSWORD")??throw new InvalidOperationException("Existing administrator password required.");
    if(user is null||user.IsDisabled||await manager.IsLockedOutAsync(user)||!await manager.CheckPasswordAsync(user,password)||!await manager.IsInRoleAsync(user,SystemRoles.Administrator))throw new UnauthorizedAccessException();
    var principal=await scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>().CreateUserPrincipalAsync(user);
    scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext=new DefaultHttpContext{User=principal,RequestServices=scope.ServiceProvider};
    var bus=scope.ServiceProvider.GetRequiredService<IMessageBus>();
    var mapIds=await db.Set<MapMatch>().Where(m=>m.TournamentId==target).Select(m=>m.Id).ToArrayAsync();
    var before=await db.Set<MatchAnalysisRevision>().AsNoTracking().Where(r=>mapIds.Contains(r.MapMatchId))
        .Select(r=>new{r.Id,r.ResultObjectKey,r.StatisticsJson,r.Status}).ToArrayAsync();
    var existingIds=before.Select(r=>r.Id).ToArray();
    var originalArtifacts=await db.Set<MatchArtifact>().AsNoTracking().OrderBy(a=>a.Id).Select(a=>new{a.Id,a.ObjectKey,a.Sha256,a.Bytes}).ToArrayAsync();
    if(!scope.ServiceProvider.GetRequiredService<IMatchExtraction>().Enabled)throw new InvalidOperationException("Existing pinned extraction configuration is disabled.");
    var count=await bus.InvokeAsync<int>(new ReprocessTournament(target,request));
    var fingerprintByMap=mapIds.ToDictionary(m=>m,m=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"tournament:{target:N}:{m:N}:{request:N}"))).ToLowerInvariant());
    var fingerprints=fingerprintByMap.Values.ToArray();
    var jobs=await db.Set<MatchAnalysisRevision>().AsNoTracking().Where(r=>mapIds.Contains(r.MapMatchId)&&fingerprints.Contains(r.InputFingerprint)).Select(r=>new{r.Id,r.Status}).ToArrayAsync();
    if(jobs.Length!=count)throw new InvalidOperationException("Reprocessing job count mismatch.");
    await Task.WhenAll(jobs.Where(j=>j.Status==AnalysisStatus.Pending).Select(async job=>
    {
        using var worker=host.Services.CreateScope();
        await worker.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(new ProcessMatchAnalysis(job.Id));
    }));
    var after=await db.Set<MatchAnalysisRevision>().AsNoTracking().Where(r=>mapIds.Contains(r.MapMatchId)).ToArrayAsync();
    foreach(var prior in before)
    {
        var saved=after.Single(r=>r.Id==prior.Id);
        if(saved.ResultObjectKey!=prior.ResultObjectKey||saved.StatisticsJson!=prior.StatisticsJson||saved.Status!=prior.Status)throw new InvalidOperationException("Historical result changed.");
    }
    foreach(var job in jobs)
    {
        var saved=after.Single(r=>r.Id==job.Id);
        if(saved.Status!=AnalysisStatus.Succeeded||saved.StatisticsJson is null)throw new InvalidOperationException("Analysis did not publish advanced evidence: "+saved.DiagnosticsJson);
    }
    var artifactAfter=await db.Set<MatchArtifact>().AsNoTracking().OrderBy(a=>a.Id).Select(a=>new{a.Id,a.ObjectKey,a.Sha256,a.Bytes}).ToArrayAsync();
    if(!originalArtifacts.SequenceEqual(artifactAfter))throw new InvalidOperationException("Original evidence metadata changed.");
    var repeated=await bus.InvokeAsync<int>(new ReprocessTournament(target,request));
    var revisionCount=await db.Set<MatchAnalysisRevision>().CountAsync(r=>mapIds.Contains(r.MapMatchId));
    if(repeated!=count||revisionCount!=after.Length)throw new InvalidOperationException("Idempotent request created duplicate revisions.");
    var result=await bus.InvokeAsync<TournamentResults>(new GetTournamentResults(target));
    var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=true};
    await File.WriteAllTextAsync(Path.Combine(directory,"tournament-results.json"),JsonSerializer.Serialize(result,json));
    var snapshotCount=await db.Set<TournamentStatisticsSnapshot>().CountAsync(s=>s.TournamentId==target);
    if(snapshotCount==0)throw new InvalidOperationException("No immutable tournament statistics snapshot persisted.");
    Console.WriteLine(JsonSerializer.Serialize(new{TournamentId=target,Queued=count,PreviousRevisions=before.Length,CurrentRevisions=revisionCount,HistoricalResultsPreserved=true,OriginalArtifactsPreserved=true,RepeatedRequestDeduplicated=true,StatisticsSnapshots=snapshotCount,Formula=result.Statistics?.FormulaVersion}));
}
finally {await host.StopAsync();}
