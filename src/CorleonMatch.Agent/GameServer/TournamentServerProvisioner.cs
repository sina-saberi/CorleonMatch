using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.Persistence;
using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Agent.Updates;
using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.GameServer;

/// <summary>Prepares the local dedicated server installation and writes tournament plugin configuration.</summary>
internal sealed class TournamentServerProvisioner(Func<string> game, Func<string> storage, AgentLog log)
{
    internal static readonly string[] DeathmatchPlugins = ["dm_basics", "dm_equipment", "dm_spawn_protection", "dm_preset_spawns"];

    /// <summary>Validates installation, storage, plugin prerequisites and all configured maps.</summary>
    internal void ValidateInstallation(AgentTournamentDetail detail, string? installation = null)
    {
        if(!AgentWarmupFlow.IsStandalone(detail) && !AgentWarmupFlow.IsConfigured(detail))throw new TournamentOperationException(AgentWarmupFlow.ConfigurationError);
        installation ??= game();
        if(!GameInstallation.IsValid(installation)||!LocalStorage.Check(storage(),installation).IsValid)throw new TournamentOperationException("Validate installation and storage first.");
        if(!File.Exists(Path.Combine(installation,"cstrike","addons","sourcemod","bin","sourcemod_mm.dll")) && !Directory.Exists(Path.Combine(installation,"cstrike","addons","sourcemod","plugins")))throw new TournamentOperationException("This CS:S installation requires MetaMod and SourceMod with cstrike/sdktools/sdkhooks extensions.");
        if (detail.Tournament.Kind == "Deathmatch")
        {
            var plugins = Path.Combine(installation, "cstrike", "addons", "sourcemod", "plugins", "disabled", "cssdm");
            if (DeathmatchPlugins.Any(plugin => !File.Exists(Path.Combine(plugins, plugin + ".smx"))))
                throw new TournamentOperationException("Install CSS:DM in the Agent-managed disabled/cssdm plugin folder before starting Deathmatch.");
        }
        foreach (var name in detail.Maps.SelectMany(map => new[] { map.Name, AgentWarmupFlow.PracticeMap(map) }).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Regex.IsMatch(name, "^[A-Za-z0-9_-]{1,128}$")) throw new TournamentOperationException("Invalid tournament map name.");
            var file = Path.Combine(installation, "cstrike", "maps", name + ".bsp");
            if (!File.Exists(file)) throw new TournamentOperationException(
                $"Missing tournament map on the host: {name}. Install it on the host before starting warmup.",
                new FileNotFoundException($"Tournament map file was not found: {file}", file));
        }
    }
    /// <summary>Installs the bundled plugin or compiles a cached version before server startup.</summary>
    internal async Task InstallPluginAsync(string installation, CancellationToken token)
    {
        foreach(var name in new[]{"srcds","srcds_win64"})foreach(var process in Process.GetProcessesByName(name))using(process)if(!process.HasExited)throw new TournamentOperationException("A dedicated server already exists. Reconcile ownership first.");
        if (PortableAgent.IsPortable)
        {
            var pluginTarget = Path.Combine(installation, "cstrike", "addons", "sourcemod", "plugins", "corleon_match.smx");
            var gameDataTarget = Path.Combine(installation, "cstrike", "addons", "sourcemod", "gamedata", "corleon_match.games.txt");
            await PortableAgent.CopyResourceAsync("CorleonMatch.Plugin.smx", pluginTarget, token);
            await PortableAgent.CopyResourceAsync("CorleonMatch.Plugin.games.txt", gameDataTarget, token);
            return;
        }
        var source=Path.Combine(AppContext.BaseDirectory,"ServerPlugin","corleon_match.smx");
        var script=Path.Combine(AppContext.BaseDirectory,"ServerPlugin","corleon_match.sp");
        var sourceFiles = new[] { script, Path.Combine(AppContext.BaseDirectory,"ServerPlugin","game_link_hash.inc"), Path.Combine(AppContext.BaseDirectory,"ServerPlugin","warmup-spawns.inc"), Path.Combine(AppContext.BaseDirectory,"ServerPlugin","warmup-navigation.inc") };
        if(!File.Exists(source)||sourceFiles.Any(file=>File.GetLastWriteTimeUtc(file)>File.GetLastWriteTimeUtc(source))) {
            var compilerRoot=Path.Combine(installation,"cstrike","addons","sourcemod","scripting");
            var compiler=new[]{"spcomp64.exe","spcomp.exe"}.Select(n=>Path.Combine(compilerRoot,n)).FirstOrDefault(File.Exists) ?? throw new TournamentOperationException("Publish with the compiled Corleon plugin, or provide the SourceMod scripting compiler in the selected installation.");
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach(var file in sourceFiles)hash.AppendData(await File.ReadAllBytesAsync(file,token));
            var digest=Convert.ToHexString(hash.GetHashAndReset());
            source=Path.Combine(storage(),"operations","runtime",digest+".smx");Directory.CreateDirectory(Path.GetDirectoryName(source)!);
            if(!File.Exists(source)) {
                var temporary=source+"."+Guid.NewGuid().ToString("N")+".smx";
                var start=new ProcessStartInfo(compiler){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                foreach(var argument in new[]{script,"-i"+Path.Combine(compilerRoot,"include"),"-o"+temporary})start.ArgumentList.Add(argument);
                using var build=Process.Start(start) ?? throw new IOException("Could not start the SourceMod compiler.");
                var output=build.StandardOutput.ReadToEndAsync();var errors=build.StandardError.ReadToEndAsync();
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(15));
                try { await build.WaitForExitAsync(timeout.Token); }
                catch(OperationCanceledException) { if(!build.HasExited) { build.Kill(true);await build.WaitForExitAsync(CancellationToken.None); }throw; }
                var diagnostics=await output+await errors;
                if(build.ExitCode!=0||!File.Exists(temporary))throw new TournamentOperationException("The Corleon server plugin could not be compiled.", new InvalidOperationException(diagnostics[..Math.Min(diagnostics.Length,1500)]));
                File.Move(temporary,source,true);
                log.Success("Corleon server plugin compiled from bundled source.");
            }
        }
        var target=Path.Combine(installation,"cstrike","addons","sourcemod","plugins","corleon_match.smx");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(source,target,true);
        File.Copy(Path.Combine(AppContext.BaseDirectory,"ServerPlugin","corleon_match.games.txt"),Path.Combine(installation,"cstrike","addons","sourcemod","gamedata","corleon_match.games.txt"),true);
    }

    /// <summary>Writes the existing SourceMod KeyValues configuration and returns its load key.</summary>
    internal static async Task<string> WriteMapConfigurationAsync(OperationCheckpoint checkpoint, int index, int sequence, CancellationToken token)
    {
        var detail=checkpoint.Detail;var c=detail.Configuration;var w=detail.Warmup;
        static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","").Replace("\n","")+"\"";
        var text=new StringBuilder("\"CorleonMatch\"\n{\n");
        void Field(string key,object value)=>text.AppendLine(Quote(key)+" "+Quote(Convert.ToString(value,CultureInfo.InvariantCulture)!));
        Field("run",checkpoint.RunId.ToString());Field("mapIndex",index);Field("sequence",sequence);
        Field("rounds",c.Rounds);Field("switchAfter",c.SwitchAfter);Field("roundTime",c.RoundTime);Field("buyTime",c.BuyTime);Field("freezeTime",c.FreezeTime);Field("bombTime",c.BombTime);Field("startMoney",c.StartMoney);
        Field("kind", detail.Tournament.Kind);
        if (detail.Tournament.Kind == "Deathmatch") Field("deathmatchMinutes", c.DeathmatchMinutes ?? 5);
        Field("warmupEnabled", AgentWarmupFlow.IsStandalone(detail) ? 0 : 1);
        Field("warmupCombat",detail.Maps.OrderBy(m=>m.Order).ElementAt(index).WarmupEnabled&&checkpoint.OfficialMapIndex!=index&&checkpoint.PendingOfficialMapIndex!=index?1:0);
        Field("friendlyFire",c.FriendlyFire?1:0);Field("warmupFriendlyFire",w.FriendlyFire?1:0);
        var weapons=detail.WarmupWeapons.Except(detail.RestrictedWeapons).ToArray();if(w.Enabled&&weapons.Length==0)throw new TournamentOperationException("Warmup has no unrestricted weapons.");
        Field("allowed",string.Join(',',weapons));Field("banned",string.Join(',',detail.RestrictedWeapons));
        text.AppendLine("\"roster\"\n{");
        for(int i=0;i<detail.Roster.Count;i++)
        {
            var p=detail.Roster[i];
            text.AppendLine(Quote(i.ToString(CultureInfo.InvariantCulture))+"\n{");
            Field("id",p.UserId);Field("name",p.DisplayName);Field("gameId",p.GameId??"");
            Field("bot",p.IsBot?1:0);Field("team",p.Team=="Alpha"?3:2);
            Field("absent",checkpoint.AbsentPlayers?.Contains(p.UserId)==true?1:0);
            if(p.IsBot)Field("difficulty",TournamentBotDifficulty.ForPlayer(p.UserId));
            text.AppendLine("}");
        }
        text.AppendLine("}\n}");
        var key=$"{checkpoint.RunId:N}_{index}";
        var path=Path.Combine(checkpoint.Installation,"cstrike","addons","sourcemod","configs","corleon",key+".cfg");Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path,text.ToString(),token);
        return key;
    }
}
