param(
    [Parameter(Mandatory)][string]$ExtractorPath,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
    [ValidateSet('wsl', 'direct')][string]$Runtime = 'wsl',
    [string]$Distribution = 'Ubuntu'
)

$ErrorActionPreference = 'Stop'
$taskRepository = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$taskProject = Join-Path $taskRepository 'src\CorleonMatch.AppHost'
if ($ExtractorPath.Contains("`n") -or $ExtractorPath.Contains("`r")) { throw 'Invalid extractor path.' }
if ($Runtime -eq 'wsl') {
    if (-not $ExtractorPath.StartsWith('/')) { throw 'Use an absolute Linux extractor path.' }
    # Read as the actual worker account. Do not execute or compile the extractor.
    $taskHashLine = & wsl.exe --distribution $Distribution --user corleon-extractor --exec /usr/bin/sha256sum -- $ExtractorPath
    if ($LASTEXITCODE -ne 0) { throw 'The worker account cannot read the configured extractor.' }
    $taskActualHash = ($taskHashLine -split '\s+')[0]
} else {
    $ExtractorPath = (Resolve-Path -LiteralPath $ExtractorPath).Path
    $taskActualHash = (Get-FileHash -LiteralPath $ExtractorPath -Algorithm SHA256).Hash
}
if ($taskActualHash -ine $Sha256) { throw 'Extractor does not match the explicitly supplied SHA-256 pin.' }
$taskSettings = [ordered]@{
    'Telemetry:ExtractorRuntime' = $Runtime
    'Telemetry:ExtractorPath' = $ExtractorPath
    'Telemetry:ExtractorSha256' = $Sha256.ToLowerInvariant()
    'Telemetry:WslDistribution' = $Distribution
    'Telemetry:EnableTrustedDevelopmentExtraction' = 'true'
}
foreach ($taskSetting in $taskSettings.GetEnumerator()) {
    & dotnet user-secrets set $taskSetting.Key $taskSetting.Value --project $taskProject
    if ($LASTEXITCODE -ne 0) { throw 'Could not save local AppHost extractor configuration.' }
}
Write-Output 'Configured trusted development extraction. Restart Aspire/Web to load the settings. No extractor, match or test was run.'
