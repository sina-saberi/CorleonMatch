-- Run with psql against the rehearsal deployment's database.
-- Required: -v tournament_id=<uuid> -v 'tournament_name=AFTERNOON REHEARSAL - <name>'
-- Default mode inventories dependencies and rolls back. Save the inventory
-- before cleaning up MinIO, Telegram and the Agent. Use -v apply=true only
-- after the tournament has ended and Web and Agent writes are stopped.
\set ON_ERROR_STOP on
\if :{?tournament_id}
\else
    \echo Supply tournament_id.
    \quit
\endif
\if :{?tournament_name}
\else
    \echo Supply the exact tournament_name.
    \quit
\endif
\if :{?apply}
\else
    \set apply false
\endif

BEGIN;
SET LOCAL lock_timeout = '5s';
SET LOCAL statement_timeout = '30s';

CREATE TEMP TABLE rehearsal_target ON COMMIT DROP AS
SELECT t."Id" AS id
FROM public."Tournaments" t
WHERE t."Id" = :'tournament_id'::uuid
  AND t."Name" = :'tournament_name'
  AND t."Name" LIKE 'AFTERNOON REHEARSAL - %'
  AND t."Status" <> 2
  AND NOT EXISTS (
      SELECT 1
      FROM public."TournamentRun" r
      WHERE r."TournamentId" = t."Id" AND r."ActiveSlot" IS NOT NULL
  );

SELECT EXISTS (SELECT 1 FROM rehearsal_target) AS verified_target \gset
\if :verified_target
\else
    \echo Cleanup refused. Verify the rehearsal ID and name, and finish or stop the tournament first.
    ROLLBACK;
    \quit
\endif

SELECT t."Id", t."Name", t."Status"
FROM public."Tournaments" t JOIN rehearsal_target target ON target.id = t."Id";

CREATE TEMP TABLE rehearsal_maps ON COMMIT DROP AS
SELECT m."Id" AS id
FROM public."MapMatches" m JOIN rehearsal_target target ON target.id = m."TournamentId";

CREATE TEMP TABLE rehearsal_revisions ON COMMIT DROP AS
SELECT r."Id" AS id, r."ResultObjectKey" AS result_key
FROM public."MatchAnalysisRevisions" r JOIN rehearsal_maps m ON m.id = r."MapMatchId";

SELECT r."Id" AS run_id, r."Phase"
FROM public."TournamentRun" r JOIN rehearsal_target target ON target.id = r."TournamentId";

SELECT m."ChatId", m."MessageId", m."PollMessageId", m."ResultsMessageId", m."HighlightsMessageId"
FROM public."TelegramTournamentMessages" m JOIN rehearsal_target target ON target.id = m."TournamentId";

-- Prefixes include uploads that never made it as far as registration in PostgreSQL.
SELECT 'tournaments/' || replace(id::text, '-', '') || '/' AS demo_bucket_prefix FROM rehearsal_target
UNION ALL
SELECT 'analysis/' || replace(id::text, '-', '') || '/' FROM rehearsal_revisions;

SELECT a."ObjectKey" AS recorded_demo_bucket_key
FROM public."MatchArtifacts" a
JOIN public."MatchCaptures" c ON c."Id" = a."MatchCaptureId"
JOIN rehearsal_maps m ON m.id = c."MapMatchId"
UNION
SELECT result_key FROM rehearsal_revisions WHERE result_key IS NOT NULL;

\if :apply
    DELETE FROM public."MatchPlayerResults" r USING rehearsal_maps m WHERE r."MapMatchId" = m.id;
    DELETE FROM public."MatchRounds" r USING rehearsal_revisions a WHERE r."AnalysisRevisionId" = a.id;
    DELETE FROM public."MatchAnalysisRevisions" r USING rehearsal_revisions a WHERE r."Id" = a.id;
    DELETE FROM public."MatchArtifacts" a USING public."MatchCaptures" c, rehearsal_maps m
    WHERE a."MatchCaptureId" = c."Id" AND c."MapMatchId" = m.id;
    DELETE FROM public."MatchCaptures" c USING rehearsal_maps m WHERE c."MapMatchId" = m.id;
    DELETE FROM public."MatchPlayers" p USING rehearsal_maps m WHERE p."MapMatchId" = m.id;
    DELETE FROM public."MatchAttempts" a USING rehearsal_maps m WHERE a."MapMatchId" = m.id;
    DELETE FROM public."MapMatches" m USING rehearsal_maps target WHERE m."Id" = target.id;
    DELETE FROM public."TournamentStatisticsSnapshots" s USING rehearsal_target target WHERE s."TournamentId" = target.id;
    DELETE FROM public."TournamentRun" r USING rehearsal_target target WHERE r."TournamentId" = target.id;
    -- AuditResource.Tournament = 4. Other audit resources must be preserved.
    DELETE FROM public."AuditLogs" a USING rehearsal_target target
    WHERE a."Resource" = 4 AND a."TargetId" = target.id::text;
    -- Cascades remove maps, teams, participants, team members and Telegram references.
    DELETE FROM public."Tournaments" t USING rehearsal_target target WHERE t."Id" = target.id;
    COMMIT;
\else
    \echo Preview complete. No tournament records were deleted.
    ROLLBACK;
\endif
