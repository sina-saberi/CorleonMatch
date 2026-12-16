$ErrorActionPreference = 'Stop'
$root = 'D:\CorleonMatch'
$secrets = @{}
dotnet user-secrets list --project "$root\src\CorleonMatch.AppHost" | ForEach-Object {
  if ($_ -match '^([^=]+) = (.*)$') { $secrets[$matches[1].Trim()] = $matches[2].Trim() }
}
$pgPassword = $secrets['Parameters:postgres-password']
$minioPassword = $secrets['Parameters:minio-password']
if (-not $pgPassword -or -not $minioPassword) { throw 'Required local Aspire user secrets were not found.' }
$pg = docker ps --filter 'name=postgres-' --format '{{.Names}}' | Select-Object -First 1
$minio = docker ps --filter 'name=minio-' --format '{{.Names}}' | Select-Object -First 1
if (-not $pg -or -not $minio) { throw 'Local Aspire PostgreSQL/MinIO containers are not running.' }
$pgPort = (docker port $pg '5432/tcp' | Select-Object -First 1).Split(':')[-1]
$minioPort = (docker port $minio '9000/tcp' | Select-Object -First 1).Split(':')[-1]
if (-not $pgPort -or -not $minioPort) { throw 'Could not resolve local container host ports.' }
$env:CORLEONMATCH_TEST_CONNECTION = "Host=127.0.0.1;Port=$pgPort;Database=corleonmatch_test;Username=corleonmatch;Password=$pgPassword"
$env:CORLEONMATCH_TEST_MINIO_ENDPOINT = "http://127.0.0.1:$minioPort"
$env:CORLEONMATCH_TEST_MINIO_ACCESS_KEY = 'corleonmatch'
$env:CORLEONMATCH_TEST_MINIO_SECRET_KEY = $minioPassword
Write-Output "Using isolated local test database on port $pgPort and local MinIO on port $minioPort."
$exists = docker exec -e "PGPASSWORD=$pgPassword" $pg psql -U corleonmatch -d postgres -Atc "SELECT 1 FROM pg_database WHERE datname='corleonmatch_test'"
if ($LASTEXITCODE -ne 0 -or $exists.Trim() -ne '1') { throw 'The dedicated corleonmatch_test database is missing; refusing to create/use another database implicitly.' }
dotnet test "$root\src\CorleonMatch.Infrastructure.Tests\CorleonMatch.Infrastructure.Tests.csproj" -c Release --no-restore --filter 'FullyQualifiedName~StorageRecoveryTests'
if ($LASTEXITCODE -ne 0) { throw "P1.4 storage recovery tests failed with exit code $LASTEXITCODE." }
