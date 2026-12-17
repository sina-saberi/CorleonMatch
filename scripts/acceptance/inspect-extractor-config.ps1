$ErrorActionPreference = 'Stop'
$values = @{}
$taskRepository = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
dotnet user-secrets list --project (Join-Path $taskRepository 'src\CorleonMatch.AppHost') | ForEach-Object {
  if ($_ -match '^([^=]+) = (.*)$') { $values[$matches[1].Trim()] = $matches[2].Trim() }
}
$path = $values['Telemetry:ExtractorPath']
$runtime = $values['Telemetry:ExtractorRuntime']
$launcher = $values['Telemetry:WslExecutable']
[pscustomobject]@{
  TrustedDevelopmentExtractionEnabled = ($values['Telemetry:EnableTrustedDevelopmentExtraction'] -eq 'true')
  Runtime = if ($runtime) { $runtime } else { 'direct (default)' }
  ExtractorPathConfigured = [bool]$path
  DirectExtractorExists = if ($path -and ($runtime -ne 'wsl')) { Test-Path -LiteralPath $path -PathType Leaf } else { $null }
  DirectExtractorSha256 = if ($path -and ($runtime -ne 'wsl') -and (Test-Path -LiteralPath $path -PathType Leaf)) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() } else { $null }
  WslLauncherExists = if ($runtime -eq 'wsl') { if ($launcher) { Test-Path -LiteralPath $launcher -PathType Leaf } else { Test-Path (Join-Path $env:SystemRoot 'System32\wsl.exe') } } else { $null }
  ExtractorSha256PinConfigured = [bool]$values['Telemetry:ExtractorSha256']
  ExtractorVersion = if ($values['Telemetry:ExtractorVersion']) { $values['Telemetry:ExtractorVersion'] } else { 'revision defaults to 1.0.0' }
  WslDistributionConfigured = [bool]$values['Telemetry:WslDistribution']
} | Format-List
