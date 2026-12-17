> Superseded for Web/Agent bindings by [bot match handoff](bot-match-web-agent.md), 2026-12-18. The latest owner instruction permits Orval generation/check (completed), and the existing tournament/result controls are now bound. Earlier implementation notes below are historical; they do not describe the current binding status. Owner builds and live acceptance remain pending.

# Code-only roadmap handoff — 2026-12-18

This checkpoint is implementation work only. The owner prohibited builds, tests, validation and computer use. No new acceptance evidence exists. No production service, database, container or active debugging session was changed. No deployment, commit or push was performed.

## API and approved UI

New administrator-only routes:

- GET `/api/matches/{mapMatchId}/analyses?skip=0`: bounded revision list, status, version, safe diagnostic code and explicit draft publication state.
- GET `/api/matches/{mapMatchId}/analyses/{revisionId}`: nullable score, rounds, frozen human/bot identities, nullable metrics and coverage.
- POST `/api/matches/{mapMatchId}/analyses/{revisionId}/retry`: antiforgery-protected, expected source version and nonempty stable request ID required. Pending/processing sources cannot be retried. Repeated requests return the existing job. Concurrent writes may return 409; repeat the identical request after the winner commits. Old result objects and rows are retained. The source concurrency version changes to serialize retries; source result content remains unchanged.

Use `src/CorleonMatch.AppHost/MatchAnalyses.http` for manual API checks. Generate Orval contracts before creating frontend bindings. The approved visual UI was preserved, including unsupported preview sections; comments identify deferred bindings. Dedicated analysis UI controls are not added because that would change the approved composition. Preview values must not feed official results or rankings.

## Owner verification queue

1. Compile the solution, generate/check Orval, and run the existing acceptance script with the pinned demo/extractor and isolated local PostgreSQL/MinIO fixtures. Review any existing decoder fixture assumptions affected by the new damage coverage policy. No automated test files were changed in this checkpoint.
2. Exercise admin/anonymous/non-admin reads; antiforgery rejection; missing/cross-map revisions; pending/processing rejection; stale versions; identical and concurrent retry requests; immutable prior artifacts; persisted requester audit after success, failure and expired lease recovery.
3. Exercise suicide/world/native log variants, unknown IDs, reconnects, halftime, malformed/overflow fields, conflicting duplicate log rounds, missing damage observations, overkill, self/friendly damage, and multiple assist contributors. Unsupported native world-death formats continue to fail closed. The assist policy conservatively returns null for the map if session or unknown-damage evidence is present.
4. Exercise Agent crash during artifact copy, during manifest write, and after committed manifest but before checkpoint synchronization. Confirm one official manifest and no duplicate capture/revision; old historical randomly named folders are preserved and may still need operator reconciliation. Confirm invalid upload entries never allow manifest commit.
5. Run P3 operational acceptance and P4 real ten-bot/two-map/four-round acceptance, including backend outage/restart. Fill the canonical roadmap with actual run IDs, scores, hashes, capture/revision IDs and evidence. No live run is claimed here.

## Deployment and rollback limits

The package upgrade in base commit f35a865 does not patch installed shared runtimes. Install a supported patched runtime and rebuild the deployment image during owner validation. Do not deploy the current uncompiled changes directly.

Native extraction remains explicit trusted-development opt-in. Existing WSL account separation, hash pinning and rlimits are development guards; host-drive access remains possible. A Linux `bubblewrap` runner has now been added in code, but production isolation is **not accepted**. It refuses root execution, unshares namespaces including network/PID, drops capabilities, clears the environment, mounts only runtime libraries, the pinned executable, read-only demo and per-job workspace, and applies address-space/CPU/file/process limits. The production Dockerfile installs prerequisites and selects this runtime with extraction explicitly disabled; Compose adds a 2 GiB memory limit, 128 PID limit, dropped capabilities and no-new-privileges. None of these changes has been built or executed. Docker's default namespace/seccomp restrictions may reject bubblewrap; that must fail closed. Do not solve it with privileged containers, host mounts or disabling seccomp. Sandbox startup/escape attempts, cancellation, limits and host compatibility need owner verification. Configure `Telemetry:EnableIsolatedExtraction=true` and a matching extractor SHA-256 pin only after acceptance. Keep extraction disabled in production until a non-root OS sandbox with denied network access, no host/secret mounts, bounded CPU/memory/PIDs/output, read-only executable/input and private writable workspace is implemented and verified. Do not enable a configuration switch as a substitute for these guarantees.

Keep PostgreSQL and MinIO snapshots together before deployment. Retain original manifests, demos, logs and immutable revision outputs; automatic accepted-evidence deletion is not introduced. This checkpoint has no schema migration. Roll back application binaries/configuration to the previous known release while retaining evidence and revision rows. Stop new extraction admission and allow active jobs to drain before changing runner configuration. Do not reset PostgreSQL, remove named volumes or delete accepted objects during rollback. Production build/isolation, retention policy sign-off and rollback rehearsal remain P5.6 acceptance tasks.
