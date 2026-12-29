param([string]$CachePath = (Join-Path $PSScriptRoot '../../artifacts/dependency-research'))
$ErrorActionPreference = 'Stop'
$CachePath = [IO.Path]::GetFullPath($CachePath)
$output = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/ServerDependencies'))
New-Item -ItemType Directory -Force $CachePath, $output | Out-Null
# These are reviewed pins, not mutable latest-build URLs. Publishing consumes the
# checked-in bundle; only maintainers rebuilding it need network access and git.
$packages = @(
    @{ Name='metamod'; Url='https://github.com/alliedmodders/metamod-source/releases/download/1.12.0.1231/mmsource-1.12.0-git1231-windows.zip'; Sha256='9EA0DF1022E49AF680A0ABFD037F91FFC331F6BDA113E161D2C460E3A76FCE32' },
    @{ Name='sourcemod'; Url='https://github.com/alliedmodders/sourcemod/releases/download/1.12.0.7265/sourcemod-1.12.0-git7265-windows.zip'; Sha256='63DBF5DA2557C10B3986791FD29E5B95E9282777837769EF29378BB0E1FC7784' },
    @{ Name='cssdm'; Url='https://github.com/alliedmodders/cssdm/releases/download/v2.1.6-git328/cssdm-2.1.6-git328-sm1.12-windows.zip'; Sha256='DF7668B300479641B3F76CA3CA3EA00E667E377044B24FDE060CF7A49043B7F8' }
)
foreach ($package in $packages) {
    $file = Join-Path $CachePath ($package.Name + '.zip')
    if (!(Test-Path -LiteralPath $file)) { Invoke-WebRequest $package.Url -OutFile $file }
    if ((Get-FileHash -LiteralPath $file).Hash -ne $package.Sha256) { throw "Invalid $($package.Name) archive. Remove only this cached archive and retry." }
}
$gameDataUrl = 'https://raw.githubusercontent.com/alliedmodders/sourcemod/b1761f4405394c7e92bfe8734b48e03953e13ba4/gamedata/sm-cstrike.games/game.css.txt'
$gameData = Join-Path $CachePath 'game.css.txt'
if (!(Test-Path -LiteralPath $gameData)) { Invoke-WebRequest $gameDataUrl -OutFile $gameData }
if ((Get-FileHash -LiteralPath $gameData).Hash -ne '15651DED10BE31BFEED87D3AE7B55864B4D6F78F8FE095E35099BE2EEA0A52D7') { throw 'Invalid CS:S gamedata.' }

$cssdmBuild = Join-Path $CachePath ('cssdm-build-' + [guid]::NewGuid().ToString('N'))
[IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $CachePath 'sourcemod.zip'), $cssdmBuild)
[IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $CachePath 'cssdm.zip'), $cssdmBuild, $true)
$scripting = Join-Path $cssdmBuild 'addons/sourcemod/scripting'
$patchedPlugins = @{
    'dm_equipment' = 'cssdm-equipment.patch'
    'dm_spawn_protection' = 'cssdm-spawn-protection.patch'
}
foreach ($plugin in $patchedPlugins.Keys) {
    $patch = Join-Path $PSScriptRoot $patchedPlugins[$plugin]
    & git -C $scripting -c core.autocrlf=false apply --ignore-space-change $patch
    if ($LASTEXITCODE -ne 0) { throw "CSS:DM patch failed for $plugin." }
    & (Join-Path $scripting 'spcomp64.exe') (Join-Path $scripting "$plugin.sp") "-i$scripting/include" "-o$scripting/$plugin.smx"
    if ($LASTEXITCODE -ne 0) { throw "CSS:DM compilation failed for $plugin." }
}

# Accompany GPL binaries with their matching upstream source, pinned submodules,
# build scripts and notices. Metamod uses zlib; its notice is included as well.
$sources = @(
    @{ Name='sourcemod'; Repository='https://github.com/alliedmodders/sourcemod.git'; Tag='1.12.0.7265'; Commit='334baf647fea57a94a5619083124704227074f70' },
    @{ Name='cssdm'; Repository='https://github.com/alliedmodders/cssdm.git'; Tag='v2.1.6-git328'; Commit='111c84bd15b926b3ea8ab0b1dd6d97f4a3f785f7' },
    @{ Name='metamod'; Repository='https://github.com/alliedmodders/metamod-source.git'; Tag='1.12.0.1231'; Commit='a78d0292e9682f2821ae6fea95760f83260f0e9b' }
)
$sourceZipPath = Join-Path $CachePath ('sources-' + [guid]::NewGuid().ToString('N') + '.zip')
$sourceZip = [IO.Compression.ZipFile]::Open($sourceZipPath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($source in $sources) {
        $directory = Join-Path $CachePath ($source.Name + '-source')
        if (!(Test-Path -LiteralPath $directory)) {
            & git clone --quiet --depth 1 --branch $source.Tag --recurse-submodules --shallow-submodules $source.Repository $directory
            if ($LASTEXITCODE -ne 0) { throw 'Source checkout failed.' }
        }
        $commit = & git -C $directory rev-parse HEAD
        if ($LASTEXITCODE -ne 0 -or ($source.Commit -and $commit -ne $source.Commit)) { throw 'Source revision differs from the reviewed pin.' }
        if (& git -C $directory status --porcelain) { throw 'Source checkout has local changes.' }
        $submodules = & git -C $directory submodule status --recursive
        if ($LASTEXITCODE -ne 0 -or @($submodules | Where-Object { $_ -match '^[-+U]' }).Count) { throw 'Source submodules are incomplete or changed.' }
        $files = & git -C $directory ls-files --recurse-submodules
        if ($LASTEXITCODE -ne 0) { throw 'Could not enumerate source.' }
        foreach ($file in $files) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($sourceZip, (Join-Path $directory $file), "$($source.Name)/$file") | Out-Null
        }
    }
} finally { $sourceZip.Dispose() }

$bundlePath = Join-Path $output 'server-dependencies.zip'
$temporary = $bundlePath + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
$bundle = [IO.Compression.ZipFile]::Open($temporary, [IO.Compression.ZipArchiveMode]::Create)
$entries = [Collections.Generic.SortedDictionary[string,object]]::new([StringComparer]::Ordinal)
function Add-Bytes([string]$path, [byte[]]$bytes, [bool]$preserve = $false) {
    $entry = $bundle.CreateEntry($path, [IO.Compression.CompressionLevel]::Optimal)
    $entry.LastWriteTime = [DateTimeOffset]::new(2026,12,28,0,0,0,[TimeSpan]::Zero)
    $stream = $entry.Open()
    try { $stream.Write($bytes) } finally { $stream.Dispose() }
    $entries.Add($path, @{ Path=$path; Sha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)); PreserveExisting=$preserve })
}
try {
    foreach ($package in $packages) {
        $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $CachePath ($package.Name + '.zip')))
        try {
            foreach ($entry in $archive.Entries) {
                $path = $entry.FullName.Replace('\','/')
                if ($path.EndsWith('/') -or $path.EndsWith('.pdb') -or $path -match '\.2\.(?!css\.)[^/]+\.dll$') { continue }
                # Optional GeoIP/MySQL/cURL features are not match dependencies.
                # In particular, do not redistribute MaxMind's separate database.
                if ($path.StartsWith('addons/sourcemod/configs/geoip/') -or $path -match '/extensions/(x64/)?(geoip|dbi\.mysql|curl)\.') { continue }
                if ($package.Name -eq 'cssdm') { $path = $path.Replace('plugins/cssdm/', 'plugins/disabled/cssdm/') }
                if ($path -eq 'addons/sourcemod/gamedata/sm-cstrike.games/game.css.txt') { continue }
                $plugin = [IO.Path]::GetFileNameWithoutExtension($path)
                if ($package.Name -eq 'cssdm' -and $path -match '\.(sp|smx)$' -and $patchedPlugins.ContainsKey($plugin)) {
                    Add-Bytes $path ([IO.File]::ReadAllBytes((Join-Path $scripting ([IO.Path]::GetFileName($path)))))
                    continue
                }
                $stream = $entry.Open(); $bytes = [IO.MemoryStream]::new()
                try { $stream.CopyTo($bytes); Add-Bytes $path $bytes.ToArray() ($path.StartsWith('cfg/') -or $path.StartsWith('addons/sourcemod/configs/') -or $path.EndsWith('.ini') -or $path.EndsWith('.vdf')) }
                finally { $stream.Dispose(); $bytes.Dispose() }
            }
        } finally { $archive.Dispose() }
    }
    Add-Bytes 'addons/sourcemod/gamedata/sm-cstrike.games/game.css.txt' ([IO.File]::ReadAllBytes($gameData))
    Add-Bytes 'addons/corleon-dependencies/sources.zip' ([IO.File]::ReadAllBytes($sourceZipPath))
    Add-Bytes 'addons/corleon-dependencies/NOTICE.txt' ([IO.File]::ReadAllBytes((Join-Path $output 'NOTICE.txt')))
    foreach ($patch in $patchedPlugins.Values) {
        Add-Bytes "addons/corleon-dependencies/$patch" ([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot $patch)))
    }
    $manifest = @{ Version='cssdm-328-cm1-sm-7265-gamedata-7268-mm-1231'; Packages=$packages; GameDataSource=$gameDataUrl; Files=@($entries.Values) } | ConvertTo-Json -Depth 6
    $entry = $bundle.CreateEntry('manifest.json'); $stream = $entry.Open()
    try { $bytes=[Text.Encoding]::UTF8.GetBytes($manifest); $stream.Write($bytes) } finally { $stream.Dispose() }
} finally { $bundle.Dispose() }
Move-Item -LiteralPath $temporary -Destination $bundlePath -Force
[IO.File]::WriteAllText($bundlePath + '.sha256', (Get-FileHash -LiteralPath $bundlePath).Hash + "`n")
Write-Host "Prepared bundled server dependencies: $bundlePath"
