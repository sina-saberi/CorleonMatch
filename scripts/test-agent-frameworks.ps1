$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$temp = Join-Path ([IO.Path]::GetTempPath()) ('corleon-framework-tests-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    $source = Join-Path $root 'src/CorleonMatch.Agent/Services/FrameworkArchive.cs'
    $escaped = [Security.SecurityElement]::Escape($source)
    @"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup><ItemGroup><Compile Include="$escaped" Link="FrameworkArchive.cs"/></ItemGroup></Project>
"@ | Set-Content -Encoding UTF8 (Join-Path $temp 'FrameworkChecks.csproj')
    @'
using System.IO.Compression;
using CorleonMatch.Agent.Services;

var packages = args[0];
var root = args[1];
Directory.CreateDirectory(root);
var count = 0;
void Check(string name, bool value)
{
    if (!value) throw new Exception(name);
    Console.WriteLine("PASS " + name); count++;
}
byte[] Zip(params (string Path, string Content)[] entries)
{
    using var stream = new MemoryStream();
    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        foreach (var item in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(item.Path).Open());
            writer.Write(item.Content);
        }
    return stream.ToArray();
}
async Task Reject(string name, byte[] bytes, string framework = "metamod")
{
    try { await FrameworkArchive.InstallMissingAsync(root, framework, bytes, default); }
    catch (InvalidOperationException) { Check(name, true); return; }
    throw new Exception("Unsafe archive accepted: " + name);
}
var mm = File.ReadAllBytes(Path.Combine(packages, "metamod.zip"));
var sm = File.ReadAllBytes(Path.Combine(packages, "sourcemod.zip"));
await FrameworkArchive.InstallMissingAsync(root, "metamod", mm, default);
Check("official MetaMod x86", FrameworkArchive.IsInstalled(root, "metamod", false));
Check("official MetaMod x64", FrameworkArchive.IsInstalled(root, "metamod", true));
await FrameworkArchive.InstallMissingAsync(root, "sourcemod", sm, default);
Check("official SourceMod x86", FrameworkArchive.IsInstalled(root, "sourcemod", false));
Check("official SourceMod x64", FrameworkArchive.IsInstalled(root, "sourcemod", true));
var config = Path.Combine(root, "addons/sourcemod/configs/admins.cfg");
File.WriteAllText(config, "preserve custom configuration");
var thirdParty = Path.Combine(root, "addons/sourcemod/plugins/custom.smx");
File.WriteAllText(thirdParty, "third-party fixture");
await FrameworkArchive.InstallMissingAsync(root, "sourcemod", sm, default);
Check("preserves configuration", File.ReadAllText(config) == "preserve custom configuration");
Check("preserves third-party plugins", File.ReadAllText(thirdParty) == "third-party fixture");
var core = Path.Combine(root, "addons/metamod/bin/server.dll");
var original = File.ReadAllBytes(core);
File.WriteAllText(core, "conflict");
await Reject("rejects mixed native binaries", mm);
Check("preserves conflicting file", File.ReadAllText(core) == "conflict");
File.WriteAllBytes(core, original);
await Reject("rejects traversal", Zip(("addons/metamod/../../escape.dll", "test")));
await Reject("rejects unrelated paths", Zip(("cfg/server.cfg", "test")));
await Reject("rejects alternate data streams", Zip(("addons/metamod/test.dll:payload", "test")));
await Reject("rejects reserved Windows names", Zip(("addons/metamod/CON.txt", "test")));
await Reject("rejects case-insensitive duplicates", Zip(("addons/metamod/a.txt","1"), ("addons/metamod/A.txt","2")));
var repaired = Path.Combine(root, "addons/metamod/bin/win64/server.dll");
File.Delete(repaired);
await FrameworkArchive.InstallMissingAsync(root, "metamod", mm, default);
Check("repairs missing matching native file", File.Exists(repaired));
Console.WriteLine($"{count} checks passed.");
namespace CorleonMatch.Agent.Services
{
    // Tests exercise the actual archive implementation in a temporary directory, never a game installation.
    internal static class GameDependencyInstaller
    {
        internal static void EnsureServerStopped() { }
    }
}

'@ | Set-Content -Encoding UTF8 (Join-Path $temp 'Program.cs')
    $packages = Join-Path $root 'src/CorleonMatch.Web/wwwroot/game-dependencies/counter-strike-source/frameworks'
    dotnet run --project (Join-Path $temp 'FrameworkChecks.csproj') -c Release -- $packages (Join-Path $temp 'cstrike')
    if ($LASTEXITCODE -ne 0) { throw 'Framework checks failed.' }
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
