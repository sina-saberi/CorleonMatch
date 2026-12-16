# CorleonMatch project roadmap

Status: Active execution checklist. This file is the canonical continuation plan for the next development session.
Last checkpoint: 2026-12-16.
Scope: playable and recoverable CS:S tournaments, evidence ingestion, trustworthy match analytics. Automatic video highlights are explicitly out of scope.

## Current repository checkpoint

- Working device: Home PC, device name sina. Repository: CorleonMatch checkout.
- Work PC DESKTOP-TNOL4V7 was not used for this work.
- Branch: codex/playable-tournament.
- Latest implementation commit at checkpoint: d20173c (feat(telemetry): process uploaded match evidence).
- Previous commits: 735d932 (evidence registration and bot roster management), be19db8 (match persistence foundation).
- At the implementation checkpoint, the working tree was clean and the branch was three commits ahead of origin. The roadmap documentation commit is now included; current branch is four commits ahead of origin with a clean working tree.
- Latest commit is the documentation handoff commit containing this roadmap. No push was performed.
- Backend Release build passed with zero errors and two existing NU1902 moderate-severity package advisory warnings.
- Regression harness passed against the actual native research demo: 284 events decoded, zero decoder errors, 22 completed round candidates.
- Original combat fixture regression passed: 55 kills, 14 assists and 6,736 effective enemy HP damage.
- WSL runner launched the pinned native extractor in the regression harness.
- These are decoder/runner regressions, NOT proof that the full Agent -> MinIO -> Wolverine -> PostgreSQL workflow has passed end to end.
- The full PostgreSQL migration, concurrent job-claim, persisted-result and live tournament ingestion paths remain to be verified.
- Current test tournament target: bots only, two maps, four rounds per map (eight rounds total), ten roster slots.

## Working rules and scope

- Keep the existing modular monolith. Do not create a telemetry microservice, extra database or broker.
- Keep the processing worker in the existing backend deployment.
- Bots and humans use the same match roster and statistics pipeline. Bot identity is retained; Steam identity is optional for bots.
- Never fabricate missing metrics. Unknown or unsupported values remain null and carry coverage/provenance.
- A successful extraction is not automatically an official result. Reconcile against trusted server evidence and preserve draft/unverified status until policy checks pass.
- Preserve original demos, logs and manifests. Do not delete accepted evidence during retries.
- Automatic video highlights are out of scope for this roadmap.
- Mark a checkbox complete only after its acceptance criteria are verified. A code change or successful build alone is not acceptance.

## Phase 1 — Database and ingestion reliability

- [ ] **P1.1 — Migration audit and application.** Inspect all match telemetry migrations, including MatchPlayer bot identity. Verify migration ordering, model snapshot and constraints; apply to the local development database with a backup/rollback plan.
- [ ] **P1.2 — Persistence integration tests.** Against real PostgreSQL, create and read MapMatch, MatchAttempt, MatchPlayer (human and bot), MatchCapture, MatchArtifact, MatchAnalysisRevision, MatchRound and MatchPlayerResult. Verify foreign keys, uniqueness, concurrency tokens and transaction boundaries.
- [ ] **P1.3 — Upload-to-registration acceptance.** Upload demo, logs and manifest through the real Agent endpoint. Verify size/hash checks, MinIO object verification, idempotent retries and manifest-as-final-registration behavior.
- [ ] **P1.4 — Object-storage recovery.** Test interrupted upload, object stored but DB transaction failed, DB record with missing object, repeated upload and checksum mismatch. Ensure accepted artifacts are never silently overwritten or deleted.
- [ ] **P1.5 — Durable job lifecycle.** Verify Wolverine dispatch, PostgreSQL-backed durable work semantics, atomic/consistent job creation, concurrent duplicate delivery, lease expiry, retry limits and backend restart recovery. Do not assume Wolverine durability without proving configuration and database behavior.
- [ ] **P1.6 — Result publication transaction.** Verify extracted output, normalized rows and revision status are committed consistently. A failed result write must be retryable without duplicate rounds or player results.
- [ ] **P1.7 — Manifest and structural validation.** Validate schema/version, run/map identity, artifact list, file sizes, hashes, completion markers, expected demo, and correspondence with authoritative tournament results. Keep structural integrity distinct from metric coverage and official eligibility.
- [ ] **P1.8 — Extraction isolation and limits.** Verify pinned extractor version, WSL/Windows runtime behavior, private per-job workspace, timeout/cancellation/process-tree cleanup, CPU/memory/output limits, path safety and least privilege. Current trusted-development opt-in is not a production sandbox.
- [ ] **P1.9 — End-to-end ingestion test.** Demonstrate Agent upload -> MinIO -> manifest registration -> PostgreSQL revision -> Wolverine processing -> result artifact -> persisted normalized rows, including restart/retry behavior.

## Phase 2 — Identity, rounds and statistics

- [ ] **P2.1 — Frozen roster reconciliation.** Resolve every server userid/session to exactly one frozen MatchPlayer using trusted CORLEON_ID/roster evidence. Include bots and humans; reject ambiguous, missing, duplicate or out-of-roster identities.
- [ ] **P2.2 — Side and team reconciliation.** Map CT/T sides to permanent Alpha/Bravo teams for each half. Handle halftime, reconnects, substitutions and side changes without changing historical team assignment.
- [ ] **P2.3 — Official round reconciliation.** Match native demo round candidates to CORLEON_ROUND and final phase/score evidence. Exclude warmup, restart, game-commencing, incomplete and ambiguous rounds. Do not infer official outcomes from demo events alone.
- [ ] **P2.4 — Kills and deaths.** Reconcile native player_death events with trusted server kill evidence; account for suicides, world kills, team kills and duplicate observations.
- [ ] **P2.5 — Headshots.** Verify headshot counts and ensure the denominator/coverage policy is explicit.
- [ ] **P2.6 — Assists.** Validate the contribution threshold and edge cases (multiple attackers, death/reconnect, friendly fire, victim already dead, unknown damage).
- [ ] **P2.7 — Effective enemy damage.** Distinguish raw damage, armor damage, effective HP damage, overkill and friendly/self damage. Preserve unknown values when reconstruction is ambiguous.
- [ ] **P2.8 — Accuracy.** Only calculate shots/hits when discharge-to-impact/player association is reliable. Never turn unobserved shots into confirmed misses.
- [ ] **P2.9 — Coverage and provenance.** Store metric-family coverage, source provenance and policy/extractor versions. Zero is valid only when source coverage proves zero; otherwise use null.
- [ ] **P2.10 — Bot parity regression.** Run the same statistics tests for bot and human MatchPlayer records. Confirm bot identity does not bypass or alter calculations.
- [ ] **P2.11 — Official publication gate.** Ensure unverified, partial or conflicting telemetry cannot silently become accepted competitive results or affect rankings.

## Phase 3 — Tournament and Agent operational acceptance

The operational implementation already has substantial smoke-test coverage documented in implementation-progress.md. The following items are the remaining owner-acceptance checks, not a claim that all underlying features are absent.

- [ ] **P3.1 — Timing policy acceptance.** Verify tournaments can start early or late; scheduling is informational and does not block match start.
- [ ] **P3.2 — Global single-tournament lock.** Verify two concurrent start requests against PostgreSQL: exactly one succeeds. Verify pause, disconnect and backend restart retain the lock; only confirmed stop/completion/cancellation releases it.
- [ ] **P3.3 — Bots-only roster acceptance.** Select/deselect the complete bot roster, enforce capacity, mark all ready, and start without a human game client. Bots must be represented in MatchPlayer and analytics.
- [ ] **P3.4 — Agent/server lifecycle acceptance.** Verify launch, RCON readiness, SourceTV, map transitions, halftime, pause/resume, graceful stop and ownership-safe recovery on the actual home PC.
- [ ] **P3.5 — Admission and reconnect acceptance.** Verify only assigned tournament players are admitted, bots retain their intended teams, reconnect restores assignment, and unknown players cannot contaminate official statistics.
- [ ] **P3.6 — Capture finalization.** Verify one official demo per map, recording stops cleanly, logs are flushed, manifest is written last, hashes are correct, and all artifacts are uploaded and acknowledged.
- [ ] **P3.7 — Backend outage/restart acceptance.** Interrupt backend connectivity during an official run; verify the Agent preserves evidence and state, resumes synchronization, and does not lose or duplicate the run.
- [ ] **P3.8 — Administrative completion.** Verify the tournament result and analysis states are distinguishable; retry failed analysis without rerunning the match or duplicating evidence.

## Phase 4 — First end-to-end bots-only tournament

- [ ] **P4.1 — Preflight.** Confirm clean branch/build, migrations applied, backend and Agent restarted with intended configuration, MinIO reachable, extractor version pinned and no previous active tournament.
- [ ] **P4.2 — Run the acceptance tournament.** Bots only; ten roster slots; two maps; four rounds per map. No human game client required.
- [ ] **P4.3 — Verify both maps.** Confirm server scores, side switches, completed round counts, demos, native logs and manifests for each map.
- [ ] **P4.4 — Verify ingestion.** Confirm both captures register, both revisions process, result objects exist and all expected relational rows persist.
- [ ] **P4.5 — Verify statistics.** Compare per-bot identities and stats against demo/server evidence. Record any metric that remains unavailable as null with a reason.
- [ ] **P4.6 — Verify recovery.** Restart backend with a pending analysis job and prove it resumes without duplicate output.
- [ ] **P4.7 — Acceptance report.** Record run ID, map names, authoritative scores, artifact hashes, revision IDs, coverage and unresolved issues. Only then call the pipeline end-to-end accepted.

## Phase 5 — Admin visibility and hardening

- [ ] **P5.1 — Analysis status UI.** Show Pending, Processing, Succeeded and Failed states with useful safe diagnostics.
- [ ] **P5.2 — Result inspection UI.** Show map score, round outcomes, player/bot statistics and metric coverage/provenance.
- [ ] **P5.3 — Safe retry controls.** Authorized retry/reprocess with idempotency and audit trail; never overwrite accepted revisions.
- [ ] **P5.4 — Operational diagnostics.** Surface upload, storage, worker, extractor and recovery failures without leaking secrets or internal paths.
- [ ] **P5.5 — Test coverage.** Add unit, PostgreSQL integration, MinIO integration and end-to-end regression tests for failure/retry/concurrency cases.
- [ ] **P5.6 — Production readiness.** Verify production-native extractor build and isolation, configuration/secrets, retention, resource limits, deployment and rollback.
- [ ] **P5.7 — Documentation closeout.** Update architecture/ingestion docs to distinguish implemented behavior from original proposed design and record verified acceptance evidence.

## Explicitly out of scope

- Automatic video highlights — deferred; do not start without a new scope decision.
- Telegram delivery — deferred.
- New telemetry microservice, database or broker — not planned.

## Next task to start

Start with **P1.1 — Migration audit and application**, then P1.2 persistence integration tests. Before applying migrations, inspect the exact current database and migration history. Do not apply to production or alter unrelated data. After P1.1/P1.2, proceed through the ingestion reliability tasks before starting the eight-round acceptance tournament.

## Session handoff checklist

At the end of each work session, update this file:
1. Mark only verified tasks as [x].
2. Add a short evidence note (commands/tests, run IDs, migration IDs, commit).
3. Update the current branch, latest commit, ahead/behind count and working-tree state.
4. State the single next task and any blocker.
5. Keep work on the Home PC device sina unless the owner explicitly requests another machine.
6. Do not push unless explicitly requested.
