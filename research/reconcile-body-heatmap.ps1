param([string]$EvidenceRoot, [string]$ReportPath)
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
if (!$EvidenceRoot) { $EvidenceRoot = Join-Path $taskRoot 'artifacts/flash-evidence' }
if (!$ReportPath) { $ReportPath = Join-Path $taskRoot 'artifacts/statistics-v4-final/tournament-results.json' }
$taskOutputDirectory = Join-Path $taskRoot 'artifacts/body-heatmap-reconciliation'
$null = New-Item -ItemType Directory -Force -Path $taskOutputDirectory
$taskSource = [System.Security.SecurityElement]::Escape((Join-Path $PSScriptRoot 'BodyHeatmapReconciliation.cs'))
$taskReference = [System.Security.SecurityElement]::Escape((Join-Path $taskRoot 'src/CorleonMatch.Infrastructure/CorleonMatch.Infrastructure.csproj'))
$taskProject = Join-Path $taskOutputDirectory 'BodyHeatmapReconciliation.csproj'
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
  <ItemGroup><Compile Include="$taskSource"/><ProjectReference Include="$taskReference"/></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $taskProject -Encoding utf8
$taskApplicationOutput = Join-Path $taskOutputDirectory 'application.json'
dotnet run --project $taskProject --configuration HeatmapReconciliation -- $ReportPath $EvidenceRoot $taskApplicationOutput
if ($LASTEXITCODE -ne 0) { throw 'Application offline body replay failed.' }
$taskReconciliation = & python (Join-Path $PSScriptRoot 'reconcile-body-heatmap.py') $EvidenceRoot $taskApplicationOutput
if ($LASTEXITCODE -ne 0) { throw 'Independent native body reconciliation failed.' }
$taskReconciliation | Set-Content -LiteralPath (Join-Path $taskOutputDirectory 'independent.json') -Encoding utf8
$taskReconciliation
