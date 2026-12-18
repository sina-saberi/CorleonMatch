param([Parameter(Mandatory=$true)][Guid]$TournamentId,[string]$RunName='statistics-v4')
$ErrorActionPreference='Stop'
if($RunName -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid run name'}
$taskRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$taskValues=@{}
dotnet user-secrets list --project (Join-Path $taskRoot 'src/CorleonMatch.AppHost') | ForEach-Object {
    if($_ -match '^([^=]+) = (.*)$'){$taskValues[$matches[1].Trim()]=$matches[2].Trim()}
}
$taskPg=docker ps --filter name=postgres- --format '{{.Names}}' | Select-Object -First 1
$taskMinio=docker ps --filter name=minio- --format '{{.Names}}' | Select-Object -First 1
if(!$taskPg -or !$taskMinio){throw 'Existing local infrastructure is required'}
$taskPgPort=(docker port $taskPg 5432/tcp | Select-Object -First 1).Split(':')[-1]
$taskMinioPort=(docker port $taskMinio 9000/tcp | Select-Object -First 1).Split(':')[-1]
$env:ConnectionStrings__Default="Host=127.0.0.1;Port=$taskPgPort;Database=corleonmatch;Username=corleonmatch;Password=$($taskValues['Parameters:postgres-password'])"
$env:Minio__Endpoint="http://127.0.0.1:$taskMinioPort"
$env:Minio__AccessKey=if($taskValues['Parameters:minio-user']){$taskValues['Parameters:minio-user']}else{'corleonmatch'}
$env:Minio__SecretKey=$taskValues['Parameters:minio-password']
$env:STATISTICS_ADMIN_PASSWORD=$taskValues['Parameters:admin-password']
if($taskValues['Parameters:admin-user']){$env:STATISTICS_ADMIN_USER=$taskValues['Parameters:admin-user']}
foreach($taskSetting in @('EnableTrustedDevelopmentExtraction','ExtractorRuntime','ExtractorPath','ExtractorSha256','WslDistribution','WslExecutable')){
    if($taskValues["Telemetry:$taskSetting"]){[Environment]::SetEnvironmentVariable("Telemetry__$taskSetting",$taskValues["Telemetry:$taskSetting"],'Process')}
}
$taskTool=Join-Path $taskRoot 'artifacts/statistics-acceptance-tool'
$null=New-Item -ItemType Directory -Force -Path $taskTool
$taskProject=Join-Path $taskTool 'StatisticsAcceptance.csproj'
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
  <ItemGroup><Compile Include="../../scripts/acceptance/StatisticsAcceptance.cs"/><ProjectReference Include="../../src/CorleonMatch.Infrastructure/CorleonMatch.Infrastructure.csproj"/><PackageReference Include="WolverineFx.RuntimeCompilation"/></ItemGroup>
</Project>
'@ | Set-Content -LiteralPath $taskProject -Encoding utf8
$env:STATISTICS_TOURNAMENT_ID=$TournamentId.ToString()
$env:STATISTICS_ACCEPTANCE_OUTPUT=Join-Path $taskRoot "artifacts/$RunName"
try {
    dotnet run --project $taskProject --configuration Acceptance --no-launch-profile
    if($LASTEXITCODE -ne 0){throw "Statistics acceptance failed ($LASTEXITCODE)"}
} finally {
    foreach($taskName in @('ConnectionStrings__Default','Minio__SecretKey','STATISTICS_ADMIN_PASSWORD','STATISTICS_ADMIN_USER')){[Environment]::SetEnvironmentVariable($taskName,$null,'Process')}
}
