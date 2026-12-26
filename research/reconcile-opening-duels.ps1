param([string]$EvidenceRoot, [string]$ReportPath)
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
if (!$EvidenceRoot) { $EvidenceRoot = Join-Path $taskRoot 'artifacts/fresh-validation-20261219/first-evidence' }
if (!$ReportPath) { $ReportPath = Join-Path $taskRoot 'artifacts/fresh-validation-20261219/first-tournament-v13.json' }
$taskOutputDirectory = Join-Path $taskRoot 'artifacts/opening-duel-reconciliation'
$null = New-Item -ItemType Directory -Force -Path $taskOutputDirectory
$taskSource = [System.Security.SecurityElement]::Escape((Join-Path $PSScriptRoot 'OpeningDuelReconciliation.cs'))
$taskReference = [System.Security.SecurityElement]::Escape((Join-Path $taskRoot 'src/CorleonMatch.Infrastructure/CorleonMatch.Infrastructure.csproj'))
$taskProject = Join-Path $taskOutputDirectory 'OpeningDuelReconciliation.csproj'
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
  <ItemGroup><Compile Include="$taskSource"/><ProjectReference Include="$taskReference"/></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $taskProject -Encoding utf8
$taskApplicationOutput = Join-Path $taskOutputDirectory 'application.json'
dotnet run --project $taskProject --configuration OpeningReconciliation -- $ReportPath $EvidenceRoot $taskApplicationOutput
if ($LASTEXITCODE -ne 0) { throw 'Opening evidence replay failed.' }
python (Join-Path $PSScriptRoot 'reconcile-opening-duels.py') $EvidenceRoot $taskApplicationOutput
if ($LASTEXITCODE -ne 0) { throw 'Original opening evidence comparison failed.' }
