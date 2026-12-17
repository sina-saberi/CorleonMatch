# CorleonMatch project roadmap

Status: Active execution checklist. This file is the canonical continuation plan for the next development session.
Last checkpoint: 2026-12-17.
Scope: playable and recoverable CS:S tournaments, evidence ingestion, trustworthy match analytics. Automatic video highlights are explicitly out of scope.

## Current repository checkpoint

- Working device: Home PC, device name sina. Repository: CorleonMatch checkout.
- Work PC DESKTOP-TNOL4V7 was not used for this work.
- Branch: codex/playable-tournament.
- Latest commit at session start: da42965 (test: harden telemetry ingestion and recovery), synchronized with origin/codex/playable-tournament.
- Current session: uncommitted P1.8 runner hardening, P1.9 real-demo integration test and roadmap updates; no commit or push performed.
- Local Aspire PostgreSQL migration history is fully applied through MatchPlayerBotIdentity; `dotnet ef migrations has-pending-model-changes` reports no model drift.
- P1.2 PostgreSQL integration tests passed: 5 passed, 0 failed on the isolated local `corleonmatch_test` database.
- P1.4 MinIO/PostgreSQL recovery tests passed 2/2. After the P1.8 workspace ACL and WSL resource-limit tests, the infrastructure test suite passes 20/20 against the isolated local `corleonmatch_test` database and local Aspire MinIO.
- Full solution Release build passed after P1.8 test changes: 0 errors, 6 existing NuGet audit warnings.
- NuGet audit warnings remain: NU1902 for Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.8; NU1902/NU1903 for transitive Microsoft.Extensions.Identity.Core 10.0.8; and NU1903 for Microsoft.AspNetCore.SignalR.Common 10.0.8. High-severity advisories are tracked under P5.8.
- Regression harness passed against the actual native research demo: 284 events decoded, zero decoder errors, 22 completed round candidates.
- Original combat fixture regression passed: 55 kills, 14 assists and 6,736 effective enemy HP damage. WSL runner launched the pinned native extractor in that harness.
- P1.3/P1.4 verify authenticated Agent upload endpoints, MinIO object lifecycle, capture registration and storage recovery. P1.5 verifies the PostgreSQL-backed revision queue and hosted-worker restart recovery; P1.6 verifies result-object publication and atomic normalized-row/revision commits with retry; P1.7 verifies manifest identity, artifact structure and storage budgets. P1.8 audit/test work confirms WSL process limits and cancellation behavior; Windows direct mode remains trusted-development only, not a sandbox.
- Latest solution test suite: 21/21 passed in 33 seconds. Remaining unverified items: actual Agent queue/HTTP and live-capture lifecycle, production-grade extraction isolation, official statistics reconciliation.
- Current test tournament target: bots only, two maps, four rounds per map (eight rounds total), ten roster slots.

## Execution checkpoint � 2026-12-17 recovery and combat hardening

- Restored intended branch `codex/playable-tournament` from `ai/nemotron-phase2`; both started at `5ebda06`. Experimental `.gitignore` and the two empty C# files were copied to `C:\Users\sinac\.codex\recovery\corleonmatch-20261217`. The separate LocalAI worktree was untouched. The `.gitignore` experiment remains uncommitted.
- P2.4/P2.5 partial implementation: compare all demo/server deaths rather than enemy kills alone; reject duplicate victim deaths, unknown identities, missing team mappings, weapon/headshot mismatch and inconsistent friendly-team evidence. Parse native suicide lines. Repeated server round records must match their event contents. Missing team reconciliation no longer throws in player result construction. Missing death-event schema cannot certify zero kills. Added explicit metric provenance and policy version. Unsupported world-death formats fail closed; they are not inferred.
- Added 12 decoder regression cases covering bots, humans, friendly kills, duplicate observations, missing teams, self/world/unknown deaths and headshot agreement. These do not replace real-demo/server combat acceptance or reconnect/halftime acceptance; P2.4/P2.5 remain unchecked.
- P5.8 package remediation: central .NET packages upgraded from 10.0.8 to 10.0.16, Microsoft.OpenApi to required compatible 2.13.0. Full Release solution build: zero errors and zero warnings. Full solution NuGet audit (including transitive packages) reports no vulnerable packages. Advisory sources: https://github.com/advisories/GHSA-47j5-f64q-w7xc and https://github.com/advisories/GHSA-fq9x-gv3c-8fxr . Installed shared ASP.NET Core runtime remains 10.0.12; runtime/container patch verification remains pending, so P5.8 stays unchecked.
- Verified demo exists and Ubuntu WSL extractor SHA-256 matches `bc53c3b66722c30bfe763dca4d97008c0437fa74a2a364a1e5cf43e2745ccbab`. The default WSL distribution is not Ubuntu; use an explicit distribution.
- Latest acceptance: `scripts/acceptance/run-solution-tests.ps1`, 61 passed, zero failed/skipped, 32 seconds, isolated local PostgreSQL/MinIO plus pinned real demo/extractor. Logs: `artifacts/logs/acceptance-roadmap.log`, `build-roadmap.log`, `nuget-audit-after-solution.json`; progress: `codex-roadmap.log`.
- Remaining: P2.4�P5.8 are not fully accepted. No live tournament or UI acceptance was performed in this checkpoint. Next: finish combat decoder coverage, especially log parsing, reconnect/halftime deaths, assist/damage ambiguity and actual evidence comparison, then operational/live acceptance. No production access or remote push performed.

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

P1.1 verification evidence (2026-12-16): local Aspire PostgreSQL database `corleonmatch` on the Home PC; `MatchTelemetryFoundation` and `MatchPlayerBotIdentity` are both present in `__EFMigrationsHistory`; `MatchPlayers.IsBot` verified as non-null boolean with default false; `MatchPlayers` contained zero rows before the migration; `dotnet ef migrations has-pending-model-changes` reported no model drift. Infrastructure Release build passed. The rollback SQL was reviewed; it drops only `IsBot`, so do not roll it back after bot roster rows are stored.

P1.2 verification evidence (2026-12-16): added `CorleonMatch.Infrastructure.Tests` to `CorleonMatch.slnx`, using xUnit and a PostgreSQL fixture that rejects non-local hosts and databases not suffixed `_test`. Five integration tests passed against the isolated local `corleonmatch_test` database: full match graph persistence with both human and bot players; participant-per-map uniqueness; artifact foreign-key enforcement; analysis revision optimistic concurrency; and atomic SaveChanges rollback when a foreign key fails. `dotnet test CorleonMatch.slnx -c Release --no-restore` passed (5/5). Test data is retained only in the dedicated test database; no production database was accessed.

P1.3 verification evidence (2026-12-17): exercised the authenticated local Agent demo/evidence HTTP endpoints with a disposable ten-bot tournament and synthetic artifacts. A wrong SHA-256 was rejected with HTTP 400; demo, console log and native log uploaded before the manifest; the manifest registered one MapMatch, one MatchCapture, four MatchArtifacts and one pending MatchAnalysisRevision. MinIO object metadata/length/hash checks passed; four identical retries returned already-stored receipts without duplicates. Both disposable runs were stopped, their global slots released, and their local PostgreSQL/MinIO fixtures removed. No production services or accepted match evidence were touched.

P1.4 verification evidence (2026-12-17): added MinIO/PostgreSQL recovery integration tests. They prove an interrupted stream leaves no verifiable partial object; identical writes are idempotent; conflicting metadata cannot overwrite an accepted object; objects survive a forced PostgreSQL registration failure and can be registered after the database recovers; a missing object blocks manifest registration; restoring the same content-addressed object and retrying does not duplicate capture/artifact rows. The two P1.4 tests passed against the isolated local `corleonmatch_test` database and local Aspire MinIO. Test-created DB rows and objects are cleaned up. No production database was accessed.

P1.5 verification evidence (2026-12-17): inspected the actual Wolverine setup and confirmed no durable Wolverine transport/outbox is configured; the local test database has no Wolverine/envelope/outbox tables. The durable work item is the PostgreSQL `MatchAnalysisRevision` row, inserted atomically with capture/artifact registration; a forced SaveChanges failure leaves none of that graph persisted. Tests cover duplicate claims and concurrent lease recovery through the revision concurrency token, pending-job visibility from a fresh backend context, expired processing recovery, and a maximum of three crash/lease attempts. A real test host started the hosted `MatchAnalysisDispatcher`, recovered an expired Processing row after backend restart, invoked the actual Wolverine processing handler, and persisted success. Current policy: crashed/abandoned Processing jobs are retried up to three attempts; a normal extractor exception is marked Failed immediately rather than retried.

P1.6 verification evidence (2026-12-17): fixed result publication to treat both `StoreAsync=false` (new object created) and `StoreAsync=true` (matching object already exists) as successful storage outcomes, then verify the object independently. Added an interface contract comment and a PostgreSQL/MinIO integration test. The test publishes a deterministic result object, forces the final relational SaveChanges to fail on an invalid player FK, verifies the object remains while no normalized rows or succeeded revision leak through, recovers the expired lease, and retries. The retry reuses the same MinIO object and commits exactly one MatchRound, one MatchPlayerResult and the Succeeded revision. No production services or data were accessed.

P1.7 verification evidence (2026-12-17): hardened the manifest commit marker and shared upload/extraction limits. Registration now verifies the manifest object itself and every referenced artifact before writing any rows; validates schema, run/map identity, completion phase/recording flag, authoritative score, exact expected demo, canonical artifact names, case-insensitive duplicates, SHA-256 shape, per-log 16 MiB and aggregate 32 MiB budgets. Evidence uploads are request-limited to 16 MiB; manifests to 2 MiB. The extractor now checks the manifest schema against the revision and uses the same shared size limits before downloading. Added PostgreSQL integration tests for invalid identity/score/phase, duplicate/path-traversal names, invalid hashes, missing demo, per-file/aggregate oversize, missing manifest/evidence objects and idempotent valid registration. Solution-level tests passed 14/14 and full Release build passed with 0 errors. No production services or data were accessed.

P1.8 audit evidence (2026-12-17): inspected the full native runner and extraction workspace lifecycle. WSL mode verifies the pinned SHA-256 before execution, clears the child environment, applies Linux rlimits (address space 768 MiB, CPU 120 seconds, file size 64 MiB, process count 1), limits output to 64 MiB, serializes execution, and kills the WSL process group on cancellation/timeout. Extraction now creates a per-job workspace with a protected Windows ACL granting FullControl only to the current user and SYSTEM, or Unix mode 0700. Added live WSL tests that inspect `/proc/self/limits` and assert all four configured limits; tests also verify pinned-binary checks, cancellation/process-group cleanup and actual workspace permissions. Windows temp ACL was inspected before the change and was inherited broadly from the user Temp folder; the new helper explicitly removes inherited ACEs. Infrastructure tests passed 20/20; full solution Release build passed with 0 errors and 6 existing NuGet audit warnings. Subsequent P1.8 verification: dedicated non-login `corleon-extractor` WSL account provisioned and used by the runner; the pinned real extractor ran successfully. Windows direct mode remains best-effort and WSL host-drive access remains possible; production sandboxing is not established (P5.6).

- [x] **P1.1 — Migration audit and application.** Inspected telemetry migration ordering, the EF model snapshot, generated SQL and relational constraints. Applied the pending bot identity migration to local Aspire PostgreSQL only. Preflight found zero MatchPlayers rows; the migration is additive (`IsBot BOOLEAN NOT NULL DEFAULT FALSE`). Its Down migration removes only that column, which is a safe rollback only before roster rows are inserted. No production database was accessed.
- [x] **P1.2 — Persistence integration tests.** Added a dedicated xUnit PostgreSQL integration-test project and verified persistence for MapMatch, MatchAttempt, MatchPlayer (human and bot), MatchCapture, MatchArtifact, MatchAnalysisRevision, MatchRound and MatchPlayerResult. Tests cover foreign keys, uniqueness, concurrency tokens and transaction boundaries; see the evidence above.
- [x] **P1.3 — Upload-to-registration acceptance.** Verified the authenticated Agent upload routes, size/hash checks, MinIO object metadata, idempotent retries and manifest-as-final-registration behavior with a disposable synthetic tournament; evidence is recorded above.
- [x] **P1.4 — Object-storage recovery.** Verified interrupted upload, object stored but DB transaction failed, DB record with missing object, restore/retry, repeated upload and conflicting-write protection against local MinIO and isolated PostgreSQL; evidence is recorded above.
- [x] **P1.5 — Durable job lifecycle.** Verified that PostgreSQL revision rows—not a Wolverine persistent transport—are the durable queue. Capture registration writes the pending revision with its evidence graph in one SaveChanges transaction; duplicate claims and concurrent recovery are protected by the revision concurrency token; expired Processing jobs recover after a backend restart and are retried up to three crash/lease attempts. A real hosted dispatcher/Wolverine integration test passed. See the evidence above. Normal extractor exceptions currently fail immediately; transient-exception retry/backoff is not implemented.
- [x] **P1.6 — Result publication transaction.** Fixed the new-object return-value bug in result storage. Verified object publication survives a failed relational transaction, the expired lease can recover, and retry reuses the immutable object while committing normalized rows and revision status exactly once. See the evidence above.
- [x] **P1.7 — Manifest and structural validation.** Verified schema/version, run/map identity, completion markers, authoritative scores, expected demo, canonical artifact names, duplicate/path rejection, per-file and aggregate size budgets, SHA-256 metadata, manifest/evidence object availability and idempotent registration. Structural integrity remains distinct from metric coverage and official eligibility. See the evidence above.
- [x] **P1.8 — Extraction isolation and limits (development acceptance).** Dedicated non-login WSL account corleon-extractor (UID/GID 999, no supplementary groups), used for hash verification, execution and cleanup; resource-limit setup fails closed. Regression suite and real-demo extraction passed. Windows direct mode remains trusted-development only; WSL host-drive access is not a production sandbox. Production isolation remains P5.6.
- [x] **P1.9 — End-to-end ingestion test (backend acceptance).** Real four-round-test.dem uploaded through actual application upload handler with test authentication, MinIO, manifest registration, PostgreSQL revision, hosted Wolverine dispatcher, expired lease recovery and native extraction. Result artifact and normalized rounds/player rows verified; unverified rounds ineligible and kills null. Duplicate manifest upload produced one revision. Actual Agent queue/HTTP lifecycle remains P3.6/P3.7 and P4. Full suite passed 21/21, zero failed/skipped, 33 seconds, 2026-12-17. Test uses a synthetic run/manifest with historical demo, not an official match.

## Phase 2 — Identity, rounds and statistics

- [x] **P2.1 — Frozen roster reconciliation.** Decoder requires unique frozen identities and run-bound admission evidence, rejects conflicting user IDs, unknown players, bot/human mismatches and malformed roster snapshots, and returns an empty mapping on failure. Reconnect sessions may resolve to the same frozen player. Nine regression cases passed; full local suite 30/30, zero failed/skipped, 34 seconds (2026-12-17). Live capture identity acceptance remains Phase 3/4.
- [x] **P2.2 — Side and team reconciliation (decoder acceptance).** Resolve permanent teams from admission observations and completed-round count; support multiple players per team and halftime reconnects; reject conflicting sides, unknown substitutes and missing admissions. Seven regression cases passed; full local suite 37/37, zero failed/skipped, 32 seconds (2026-12-17). Live capture acceptance remains Phase 3/4.
- [x] **P2.3 — Official round reconciliation (decoder acceptance).** Require chronological non-overlapping completed rounds, ordered authoritative score progression, matching halftime winners, live and final completion evidence. Exclude initial restart and reject extra completed warmup rounds, mid-match restarts, incomplete/ambiguous rounds and conflicting scores. Twelve regression cases passed; full local suite 49/49, zero failed/skipped, 32 seconds (2026-12-17). Live capture acceptance remains Phase 3/4.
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
- [ ] **P5.8 — Resolve NuGet security advisories.** Review and upgrade vulnerable dependencies reported by restore/build: NU1902 for `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.8; NU1902/NU1903 for transitive `Microsoft.Extensions.Identity.Core` 10.0.8; and NU1903 for `Microsoft.AspNetCore.SignalR.Common` 10.0.8. Confirm patched compatible versions and rerun the full solution build and tests.

## Explicitly out of scope

- Automatic video highlights — deferred; do not start without a new scope decision.
- Telegram delivery — deferred.
- New telemetry microservice, database or broker — not planned.

## Next task to start

Phase 1 development/backend acceptance is complete (9/9); P2.1 decoder regression acceptance is complete (30/30 tests). P2.2 decoder acceptance is complete (37/37 tests). P2.3 decoder acceptance is complete (49/49 tests). Start with **P2.4 — Kills and deaths**. Production extraction isolation remains P5.6; real Agent queue and live-capture acceptance remains Phase 3 and Phase 4.

## Session handoff checklist

At the end of each work session, update this file:
1. Mark only verified tasks as [x].
2. Add a short evidence note (commands/tests, run IDs, migration IDs, commit).
3. Update the current branch, latest commit, ahead/behind count and working-tree state.
4. State the single next task and any blocker.
5. Keep work on the Home PC device sina unless the owner explicitly requests another machine.
6. Do not push unless explicitly requested.
