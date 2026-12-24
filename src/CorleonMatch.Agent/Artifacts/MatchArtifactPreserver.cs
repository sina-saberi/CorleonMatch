using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameServer;
using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Artifacts;

/// <summary>Preserves local match evidence without owning server lifecycle or upload scheduling.</summary>
internal sealed class MatchArtifactPreserver(Func<string> storage, AgentLog log)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Copies and validates finalized evidence, publishing the manifest only after durable artifact writes.</summary>
    internal async Task PreserveAsync(OperationCheckpoint checkpoint, ServerEvidence? evidence, string outcome, Func<Task<string>> readRoster, CancellationToken token)
    {
        var folder=Path.Combine(storage(),"artifacts",checkpoint.RunId.ToString("N"),"map-"+(evidence?.MapIndex??0),outcome == "MapComplete" ? "official" : Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        // A committed map snapshot is immutable across checkpoint replay after a crash.
        if (outcome == "MapComplete" && File.Exists(Path.Combine(folder, "manifest.json")))
        {

            return;
        }
        var sources=new List<string>();var game=Path.Combine(checkpoint.Installation,"cstrike");
        var demo=Path.Combine(game,$"corleon_{checkpoint.RunId}_{evidence?.MapIndex??0}.dem");if(File.Exists(demo))sources.Add(demo);
        var logs=Path.Combine(game,"logs",DedicatedServerSession.LogDirectory(checkpoint.Detail.Tournament.Id,checkpoint.LogAttemptId));if(Directory.Exists(logs))sources.AddRange(Directory.GetFiles(logs,"*.log"));
        var artifacts=new List<object>();
        foreach(var source in sources) {
            var destination=Path.Combine(folder,Path.GetFileName(source));
            var before = new FileInfo(source); var sourceBytes = before.Length; var sourceWrite = before.LastWriteTimeUtc;
            await using(var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
            await using(var output=new FileStream(destination + ".partial",FileMode.Create,FileAccess.Write,FileShare.None)) { await input.CopyToAsync(output,token);await output.FlushAsync(token);output.Flush(true); }
            var after = new FileInfo(source);
            if(after.Length != sourceBytes || after.LastWriteTimeUtc != sourceWrite) throw new IOException("Capture changed during preservation; retry after finalization.");
            File.Move(destination + ".partial", destination, true);
            await using var verify=File.OpenRead(destination);var hash=Convert.ToHexString(await SHA256.HashDataAsync(verify,token)).ToLowerInvariant();
            artifacts.Add(new{File=Path.GetFileName(destination),Bytes=verify.Length,Sha256=hash});
        }
        var rosterEvidence = await readRoster();
        // Publish the commit marker atomically only after every artifact has been flushed.
        var manifestPath = Path.Combine(folder, "manifest.json");
        var manifestTemp = Path.Combine(folder, "manifest.json.tmp");
        var preservedDemo = Path.Combine(folder, Path.GetFileName(demo));
        var demoComplete = false;
        if(File.Exists(preservedDemo)) { using var framed = File.OpenRead(preservedDemo); demoComplete = CaptureIntegrityValidator.HasCompleteDemoFraming(framed); }
        var rawLines = Directory.EnumerateFiles(folder,"*.log").Where(p=>!Path.GetFileName(p).Equals("console.log",StringComparison.OrdinalIgnoreCase)).SelectMany(File.ReadLines);
        var certification = CaptureIntegrityValidator.Validate(checkpoint.RunId,evidence?.MapIndex??0,(evidence?.Alpha??0)+(evidence?.Bravo??0),demoComplete,rawLines);
        await File.WriteAllTextAsync(Path.Combine(folder,"capture-validation.json"),JsonSerializer.Serialize(certification,Json),token);
        log.Info($"Capture validation: {certification.Status}; {certification.OfficialRounds} official rounds; {certification.Problems.Count} integrity problems. Accuracy: {certification.Capabilities["firearmAccuracy"].Status}.");
        var manifestBytes = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{SchemaVersion=1,checkpoint.RunId,checkpoint.Detail,Outcome=outcome,State=evidence,CaptureIntegrity="Unverified",Certification=certification,RosterEvidence=rosterEvidence,Artifacts=artifacts},Json));
        await using (var marker = new FileStream(manifestTemp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await marker.WriteAsync(manifestBytes, token);
            await marker.FlushAsync(token);
            marker.Flush(true);
        }
        File.Move(manifestTemp, manifestPath, true);
        log.Success("Match evidence preserved locally. Structural demo verification remains pending.");

    }
}
