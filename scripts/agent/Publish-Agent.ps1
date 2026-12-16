param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '../../artifacts/agent/win-x64'),
    [string]$SourceModCompiler = $env:CORLEONMATCH_SPCOMP_PATH
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/CorleonMatch.Agent.csproj'
$pluginSource = Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/ServerPlugin/corleon_match.sp'
$pluginBinary = [IO.Path]::ChangeExtension($pluginSource, '.smx')
if ($SourceModCompiler) {
    $compiler = (Resolve-Path -LiteralPath $SourceModCompiler).Path
    $includes = Join-Path (Split-Path $compiler) 'include'
    & $compiler $pluginSource "-i$includes" "-o$pluginBinary"
    if ($LASTEXITCODE -ne 0) { throw 'Corleon server plugin compilation failed.' }
}
if (!(Test-Path -LiteralPath $pluginBinary) -or (Get-Item -LiteralPath $pluginSource).LastWriteTimeUtc -gt (Get-Item -LiteralPath $pluginBinary).LastWriteTimeUtc) {
    throw 'Compile the current server plugin first, or pass -SourceModCompiler with the installed SourceMod spcomp64.exe path.'
}

dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $OutputPath
if ($LASTEXITCODE -ne 0) { throw 'Agent publish failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-Agent.ps1') -Destination $OutputPath
Write-Host "Published Agent to $OutputPath"
