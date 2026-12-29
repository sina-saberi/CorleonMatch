param(
    [string]$OutputPath,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [uri]$ApiUrl,
    [string]$SourceModCompiler = $env:CORLEONMATCH_SPCOMP_PATH
)
$ErrorActionPreference = 'Stop'
if (!$OutputPath) { $OutputPath = Join-Path $PSScriptRoot "../../artifacts/agent/releases/$Version/win-x64" }
if ($ApiUrl -and (($ApiUrl.Scheme -ne 'https' -and !($ApiUrl.Scheme -eq 'http' -and $ApiUrl.IsLoopback)) -or $ApiUrl.UserInfo -or $ApiUrl.AbsolutePath -ne '/' -or $ApiUrl.Query -or $ApiUrl.Fragment)) {
    throw 'Use an HTTPS backend origin (HTTP allowed only on loopback).'
}
$project = Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/CorleonMatch.Agent.csproj'
$dependencies = Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/ServerDependencies/server-dependencies.zip'
$dependencyHash = $dependencies + '.sha256'
if (!(Test-Path -LiteralPath $dependencies) -or !(Test-Path -LiteralPath $dependencyHash) -or
    (Get-FileHash -LiteralPath $dependencies).Hash -ne (Get-Content -LiteralPath $dependencyHash -Raw).Trim()) {
    throw 'Bundled server dependencies are missing or changed. Rebuild them with scripts/agent/Prepare-ServerDependencies.ps1.'
}
$pluginSource = Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp'
$pluginBinary = [IO.Path]::ChangeExtension($pluginSource, '.smx')
$pluginIncludes = @('game_link_hash.inc', 'warmup-spawns.inc', 'warmup-navigation.inc', 'bot-free-for-all.inc') | ForEach-Object { Join-Path (Split-Path $pluginSource) $_ }
if ($SourceModCompiler) {
    $compiler = (Resolve-Path -LiteralPath $SourceModCompiler).Path
    $includes = Join-Path (Split-Path $compiler) 'include'
    & $compiler $pluginSource "-i$includes" "-o$pluginBinary"
    if ($LASTEXITCODE -ne 0) { throw 'Corleon server plugin compilation failed.' }
}
if (!(Test-Path -LiteralPath $pluginBinary) -or @(@($pluginSource) + $pluginIncludes | Where-Object { (Get-Item -LiteralPath $_).LastWriteTimeUtc -gt (Get-Item -LiteralPath $pluginBinary).LastWriteTimeUtc }).Count -gt 0) {
    throw 'Compile the current server plugin first, or pass -SourceModCompiler with the installed SourceMod spcomp64.exe path.'
}
if (Test-Path -LiteralPath $OutputPath) { throw 'Choose a new release output folder.' }
$publish = @('publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:PortableAgent=true', '-p:DebugType=embedded', "-p:Version=$Version", "-p:AgentApiUrl=$($ApiUrl.AbsoluteUri)", '-o', $OutputPath)
& dotnet @publish
if ($LASTEXITCODE -ne 0) { throw 'Agent publish failed.' }
$exe = Join-Path $OutputPath 'CorleonMatch.Agent.exe'
if (!(Test-Path -LiteralPath $exe)) { throw 'Portable Agent executable missing.' }
if (@(Get-ChildItem -LiteralPath $OutputPath -File -Recurse).Count -ne 1) { throw 'Portable release unexpectedly contains additional files.' }
Write-Host "Portable Agent $Version published to $exe. Upload this executable in Administration > Agent releases."
