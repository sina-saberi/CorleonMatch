param([Parameter(Mandatory)][string]$Fixture)
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskFixture = (Resolve-Path -LiteralPath $Fixture).Path
$taskProjectDirectory = Join-Path $taskRoot 'artifacts/deathmatch-report-acceptance-runner'
New-Item -ItemType Directory -Force -Path $taskProjectDirectory | Out-Null
$taskProject = Join-Path $taskProjectDirectory 'Check.csproj'
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup>
  <ItemGroup><Compile Include="../../research/deathmatch-report-acceptance.cs"/><ProjectReference Include="../../src/CorleonMatch.Infrastructure/CorleonMatch.Infrastructure.csproj"/></ItemGroup>
</Project>
'@ | Set-Content -LiteralPath $taskProject -Encoding utf8
# Copy only extractor settings, never database/storage/admin credentials.
$taskPrevious = @{}
dotnet user-secrets list --project (Join-Path $taskRoot 'src/CorleonMatch.AppHost') | ForEach-Object {
    if ($_ -match '^(Telemetry:[^=]+) = (.*)$') {
        $taskName = $matches[1].Trim().Replace(':', '__')
        $taskPrevious[$taskName] = [Environment]::GetEnvironmentVariable($taskName, 'Process')
        [Environment]::SetEnvironmentVariable($taskName, $matches[2].Trim(), 'Process')
    }
}
try {
    dotnet run --project $taskProject --configuration Acceptance -- $taskFixture
    if ($LASTEXITCODE -ne 0) { throw 'Deathmatch demo/log reconciliation failed.' }
} finally {
    foreach ($taskName in $taskPrevious.Keys) {
        [Environment]::SetEnvironmentVariable($taskName, $taskPrevious[$taskName], 'Process')
    }
}
