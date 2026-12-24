using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Defines startup recovery decisions.</summary>
public static class StartupRecoveryPolicy
{
    public static bool CanRestartFirstStartup(ServerEvidence interrupted, bool launchAttempted,
        int? officialStartMapIndex, bool demoExists, ServerEvidence? previous, IEnumerable<string> nativeLines)
    {
        if(interrupted.RunId==Guid.Empty || interrupted.Phase!="Interrupted" || interrupted.MapIndex!=0 ||
            interrupted.Alpha!=0 || interrupted.Bravo!=0 || interrupted.Recording || !launchAttempted || officialStartMapIndex is not null ||
            demoExists || previous is not null)return false;
        foreach(var line in nativeLines)
        {
            var marker=Regex.Match(line,@"\b(?<kind>CMCAP|CORLEON|CORLEON_ROUND|CORLEON_ID)\s+");
            if(!marker.Success)continue;
            var run=Regex.Match(line,@"\brun=(\S+)");
            if(!Guid.TryParse(run.Groups[1].Value,out var id))return false;
            if(id!=interrupted.RunId)continue;
            if(marker.Groups["kind"].Value is "CMCAP" or "CORLEON_ROUND")return false;
            var map=Regex.Match(line,@"\bmap=(\d+)");
            if(marker.Groups["kind"].Value=="CORLEON_ID")continue;
            var phase=Regex.Match(line,@"\bphase=(\S+)");
            if(!map.Success || map.Groups[1].Value!="0" || phase.Groups[1].Value is not ("Prepared" or "Warmup"))return false;
        }
        return true;
    }
}
