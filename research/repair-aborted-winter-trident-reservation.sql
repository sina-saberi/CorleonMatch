-- Authorized repair: release only the already-aborted Winter Trident run.
-- Preserve its score, sequence, map and results. Run with psql ON_ERROR_STOP.
BEGIN;
SET LOCAL lock_timeout = '5s';
SELECT r."Id" FROM "TournamentRun" r JOIN "Tournaments" t ON t."Id"=r."TournamentId"
WHERE r."Id"='52cf80cf-ad12-4e5a-b633-d96e2e20db22'
  AND r."TournamentId"='96c86dc5-c936-4d0b-bdbe-c5f33e82e501'
  AND r."ActiveSlot"=1 AND t."Status"=5
FOR UPDATE OF r,t;
CREATE TEMP TABLE abort_run_before ON COMMIT DROP AS
SELECT * FROM "TournamentRun" WHERE "Id"='52cf80cf-ad12-4e5a-b633-d96e2e20db22' AND "ActiveSlot"=1;
DO $$ BEGIN
  IF (SELECT COUNT(*) FROM abort_run_before) <> 1 THEN
    RAISE EXCEPTION 'Expected exactly one stale reservation; no repair applied.';
  END IF;
END $$;
UPDATE "TournamentRun" r
SET "ActiveSlot"=NULL, "Phase"='Stopped', "Endpoint"='',
    "Version"='8296bee3-c126-408a-85f4-56bb86e981bc',
    "UpdatedDate"=(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::date,
    "UpdatedTime"=(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::time
FROM "Tournaments" t, abort_run_before b
WHERE r."Id"=b."Id" AND r."Version"=b."Version" AND t."Id"=r."TournamentId" AND t."Status"=5;
DO $$ BEGIN
  IF NOT EXISTS (
    SELECT 1 FROM "TournamentRun" r JOIN abort_run_before b ON b."Id"=r."Id"
    JOIN "Tournaments" t ON t."Id"=r."TournamentId"
    WHERE r."ActiveSlot" IS NULL AND r."Phase"='Stopped' AND r."Endpoint"=''
      AND r."Sequence"=b."Sequence" AND r."MapIndex"=b."MapIndex"
      AND r."Alpha"=b."Alpha" AND r."Bravo"=b."Bravo"
      AND r."ResultsJson" IS NOT DISTINCT FROM b."ResultsJson" AND t."Status"=5
  ) THEN RAISE EXCEPTION 'Repair verification failed; transaction rolled back.'; END IF;
END $$;
COMMIT;
SELECT r."Id", t."Name", t."Status", r."Phase", r."ActiveSlot", r."Sequence", r."Alpha", r."Bravo"
FROM "TournamentRun" r JOIN "Tournaments" t ON t."Id"=r."TournamentId"
WHERE r."Id"='52cf80cf-ad12-4e5a-b633-d96e2e20db22';
SELECT COUNT(*) AS remaining_active_reservations FROM "TournamentRun" WHERE "ActiveSlot"=1;
