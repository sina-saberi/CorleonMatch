$ErrorActionPreference = 'Stop'
$pg = docker ps --filter 'name=postgres-' --format '{{.Names}}' | Select-Object -First 1
$sql = @'
SELECT table_name FROM information_schema.tables
WHERE table_schema='public'
  AND (table_name ILIKE '%wolverine%' OR table_name ILIKE '%envelope%' OR table_name ILIKE '%outbox%')
ORDER BY table_name;
'@
$sql | docker exec -i $pg sh -lc 'PGPASSWORD="$POSTGRES_PASSWORD" psql -U "$POSTGRES_USER" -d corleonmatch_test -v ON_ERROR_STOP=1 -P pager=off'
