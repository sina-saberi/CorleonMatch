$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$temp = Join-Path ([IO.Path]::GetTempPath()) ('corleon-roster-tests-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    $project = Join-Path $root 'src/CorleonMatch.GameServers/CorleonMatch.GameServers.csproj'
    $escaped = [Security.SecurityElement]::Escape($project)
    @"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup><ItemGroup><ProjectReference Include="$escaped"/></ItemGroup></Project>
"@ | Set-Content -Encoding UTF8 (Join-Path $temp 'RosterChecks.csproj')
    @'
using CorleonMatch.GameServers.CounterStrikeSource;
var passed = 0;
void Check(string name, bool condition)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("PASS " + name); passed++;
}
void Reject(string name, string input)
{
    try { CounterStrikeSourceRoster.Parse(input); }
    catch (InvalidOperationException) { Check(name, true); return; }
    throw new Exception("Accepted invalid input: " + name);
}
const string a = "76561197960265729", b = "76561197960265730";
var roster = CounterStrikeSourceRoster.Parse($"CMR1 {a} 3\r\nCMR1 {b} 2\r\nCMR1 END 2\r\n");
Check("CT/T snapshot", roster.Count == 2 && roster[0].GameId == a && roster[0].Team == 3 && roster[1].Team == 2);
Check("empty snapshot", CounterStrikeSourceRoster.Parse("CMR1 END 0\n").Count == 0);
Check("unassigned and spectator", CounterStrikeSourceRoster.Parse($"CMR1 {a} 0\nCMR1 {b} 1\nCMR1 END 2")[1].Team == 1);
Reject("missing terminator", $"CMR1 {a} 3");
Reject("wrong count", $"CMR1 {a} 3\nCMR1 END 2");
Reject("duplicate ID", $"CMR1 {a} 3\nCMR1 {a} 2\nCMR1 END 2");
Reject("invalid team", $"CMR1 {a} 4\nCMR1 END 1");
Reject("invalid identity", "CMR1 BOT 2\nCMR1 END 1");
Reject("out of range ID", "CMR1 76561202255233024 2\nCMR1 END 1");
Reject("unknown command", "Unknown command: corleon_roster");
Reject("trailing data", "CMR1 END 0\nCMR1 END 0");
var header = "players : 3 humans, 1 bots\n# userid name uniqueid connected ping loss state\n";
var status = header + "# 2 \"one\" STEAM_0:1:0 00:30 20 0 active\n# 3 \"two\" STEAM_0:0:1 00:15 10 0 active\n# 4 \"pending\" STEAM_ID_PENDING 00:01 10 0 spawning\n# 5 \"bot\" BOT active\n";
var ids = CounterStrikeSourceStatus.ActiveGameIds(status);
Check("status fallback excludes bots and pending", ids.SequenceEqual(new[]{a,b}));
Check("status fallback excludes duplicate IDs", CounterStrikeSourceStatus.ActiveGameIds(status + "# 6 \"duplicate\" STEAM_1:1:0 00:30 20 0 active\n").SequenceEqual(new[]{b}));
Console.WriteLine($"{passed} checks passed.");

'@ | Set-Content -Encoding UTF8 (Join-Path $temp 'Program.cs')
    dotnet run --project (Join-Path $temp 'RosterChecks.csproj') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Roster checks failed.' }
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
