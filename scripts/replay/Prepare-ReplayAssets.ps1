[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameRoot,
    [Parameter(Mandatory)][string]$ConverterRoot,
    [string[]]$Maps = @('de_dust2', 'de_inferno', 'de_mirage', 'de_nuke', 'de_train', 'de_aztec', 'de_cache', 'de_overpass'),
    [string]$Blender,
    [string]$Plumber,
    [string]$SourceIO,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '../../src/CorleonMatch.Web/ClientApp/.local/replay-assets')
)

$ErrorActionPreference = 'Stop'
$GameRoot = (Resolve-Path -LiteralPath $GameRoot).ProviderPath
$ConverterRoot = (Resolve-Path -LiteralPath $ConverterRoot).ProviderPath
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$mapExporter = Join-Path $ConverterRoot 'tools/map.mjs'
$playerExporter = Join-Path $PSScriptRoot '../../research/demo-player-fidelity/export-players.py'
$toolsDirectory = Join-Path $ConverterRoot '.tools'
$teamPacks = @('t.glb', 'ct.glb', 'gear.glb')

foreach ($folder in 'cstrike', 'hl2') {
    if (-not (Test-Path -LiteralPath (Join-Path $GameRoot $folder) -PathType Container)) {
        throw "Missing $folder in game root: $GameRoot"
    }
}
foreach ($map in $Maps) {
    if ($map -notmatch '^[a-zA-Z0-9_-]+$') { throw "Invalid map filename: $map" }
}

$existingPacks = @($teamPacks | Where-Object { Test-Path -LiteralPath (Join-Path $output $_) -PathType Leaf })
if (-not (Test-Path -LiteralPath $mapExporter -PathType Leaf)) { throw "Map exporter unavailable: $mapExporter" }
$output = [IO.Directory]::CreateDirectory($output).FullName
$staging = [IO.Directory]::CreateDirectory((Join-Path $output ('.export-' + [guid]::NewGuid()))).FullName
$failures = [Collections.Generic.List[string]]::new()

try {
    foreach ($map in ($Maps | Select-Object -Unique)) {
        $filename = "$map.glb"
        $destination = Join-Path $output $filename
        $source = Join-Path $staging $filename
        if (Test-Path -LiteralPath $destination -PathType Leaf) {
            Write-Host "Keeping $filename"
            continue
        }
        if (-not (Test-Path -LiteralPath (Join-Path $GameRoot "cstrike/maps/$map.bsp") -PathType Leaf)) {
            $failures.Add("Missing cstrike/maps/$map.bsp")
            continue
        }
        try {
            & node --max-old-space-size=6144 $mapExporter $GameRoot $map $staging
            if ($LASTEXITCODE -ne 0) { throw "Map exporter exited with code $LASTEXITCODE" }
            [IO.File]::Move($source, $destination)
            Write-Host "Installed $filename"
        }
        catch {
            $failures.Add("${map}: $_")
        }
    }

    if ($existingPacks.Count -eq $teamPacks.Count) {
        Write-Host 'Keeping the existing team and equipment packs'
    }
    elseif ($existingPacks.Count -gt 0) {
        $failures.Add('The existing team/equipment packs are incomplete. Back up the existing packs together and rerun to build a matching set.')
    }
    else {
        try {
            if (-not $Blender) {
                $bundledBlender = @(Get-ChildItem (Join-Path $toolsDirectory 'blender-4.5*/blender.exe') -File -ErrorAction SilentlyContinue)
                if ($bundledBlender.Count -ne 1) { throw 'Pass -Blender with the path to Blender 4.5.' }
                $Blender = $bundledBlender[0].FullName
            }
            if (-not $Plumber) { $Plumber = Join-Path $toolsDirectory 'plumber' }
            if (-not $SourceIO) { $SourceIO = Join-Path $toolsDirectory 'SourceIO-3dad0b1e3242fb4065809c43103c238b07b85c94' }
            $Blender = (Resolve-Path -LiteralPath $Blender).ProviderPath
            $Plumber = (Resolve-Path -LiteralPath $Plumber).ProviderPath
            $SourceIO = (Resolve-Path -LiteralPath $SourceIO).ProviderPath
            & $Blender --background --factory-startup --python-exit-code 1 --python $playerExporter -- $GameRoot --plumber $Plumber --sourceio $SourceIO --output $staging
            if ($LASTEXITCODE -ne 0) { throw "Blender exited with code $LASTEXITCODE" }
            foreach ($pack in $teamPacks) {
                if (-not (Test-Path -LiteralPath (Join-Path $staging $pack) -PathType Leaf)) { throw "Missing exported $pack" }
            }
            foreach ($pack in $teamPacks) {
                [IO.File]::Move((Join-Path $staging $pack), (Join-Path $output $pack))
                Write-Host "Installed $pack"
            }
        }
        catch {
            $failures.Add("Team/equipment export: $_")
        }
    }
}
finally {
    if (-not (Get-ChildItem -LiteralPath $staging -Force)) { [IO.Directory]::Delete($staging) }
    else { Write-Warning "Remaining staged files are in $staging" }
}

Write-Host "Replay assets: $output"
if ($failures.Count) { throw ($failures -join [Environment]::NewLine) }
