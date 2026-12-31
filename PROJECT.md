# CorleonMatch project record

## Resumable Agent uploads

- Settings uploads the executable in 512 KiB parts. Server progress is scoped to the administrator, version, byte count and SHA-256. The final verification uses the existing executable checks and conditional MinIO publication.
- Verified with isolated PostgreSQL, MinIO and Chrome. A 92 MB release survived retry, server restart, page refresh and loss of the final response. The downloaded SHA-256 matched the input.

## Archive visibility — 2026-12-30

- Archived sessions are excluded before pagination and aggregation across the dashboard, catalogs, historical results and career statistics. Detail, analysis and replay requests reject archived sessions. Settings → Archive provides administrator-only browsing and version-checked restoration.
- Connected clients refresh affected queries after archive or restore. Administrators retain the audit history. Delegated audit viewers see session events only while the session is visible.
- Verified archive and restore against PostgreSQL using a scored tournament and checked standalone match visibility and authorization.

## Upload-only replay assets — 2026-12-30

- Replay playback, inventory and backups now read from the writable upload directory. Monitoring lists all installed GLBs under Uploaded replay assets and offers the resumable upload there. General contains the Agent release controls.
- The K3s updater now ships the Web image without packaging or mounting replay assets. Existing K3s installations need their active legacy GLBs migrated into the upload claim before rollout. The owner requested that any rollback copy be saved on the workstation to conserve node disk space.
- The solution build, frontend build and lint, publish-script syntax checks, and Compose configuration passed. Chrome and HTTP verification used an isolated PostgreSQL instance and confirmed the upload-only inventory, Monitoring upload, resume after a simulated disconnect and refreshed file listing. The live node rejected available SSH authentication. No live asset files or mounts were changed and the server migration is pending.

## Settings monitoring and backups — 2026-12-30

- Added the administrator-only Monitoring tab with host or container RAM, Web RAM and uptime, free backup-disk space, and database and file-category sizes.
- Web queues manual backups and runs the persisted automatic schedule every 24 hours. It keeps two completed ZIPs with the PostgreSQL dump, replay GLBs, and private application objects with their metadata. Compose and Kubernetes declare a private backup volume. Administrators can download or delete individual archives.
- Storage cleanup supports demo recordings, match evidence, and uploaded replay GLBs. It rejects stale selections and active analysis. Removing a demo or manifest clears its replay reference and marks any pending analyses for that capture as failed. Completed match results stay available. Provisioned GLBs remain managed by deployment.
- The isolated Linux Web test used PostgreSQL 17 and MinIO and verified the overdue scheduler, two-archive rotation, ZIP download, restoring the dump into an empty database, object metadata, and cleanup safeguards. Chrome covered the live page, ZIP download, mobile layout, and Persian RTL. The solution build passed with a separate output directory because Visual Studio held the active Debug binaries. All 426 infrastructure tests, frontend build, lint, API contract check, Compose configuration, and local Kubernetes YAML parsing passed. The production rollout remains unverified.

## General settings and demo assets — 2026-12-30

- Renamed Agent releases to General and made it the first available settings tab for administrators. General shows an inventory of replay GLB packs next to the existing release publisher.
- Administrators can upload GLB packs in resumable 1 MiB chunks. Web verifies the full checksum and GLB container before publishing. The private writable upload directory takes precedence over provisioned packs in playback. Compose and Kubernetes declare storage for uploaded packs and partial files.
- The solution build, frontend build and lint, and API contract check passed. Isolated PostgreSQL HTTP checks covered authentication, antiforgery, retries, resuming after restart, invalid-file rejection, and preserving the provisioned pack. Chrome checks covered the desktop and mobile layouts, Persian RTL, and resuming after a simulated connection failure and refresh. The browser test substituted the Agent release catalog response. A fresh SQLite startup was blocked by the missing Identity tables. Compose configuration and Kubernetes YAML parsed locally. Cluster permissions blocked the Kubernetes resource check, so production deployment remains unverified.

## Remove remaining FFA inline detours — 2026-12-30

- Owner reproduced the crash with 1.3.29 (PID 30900, local 01:53:16). The trace progressed past virtual Update/Upkeep setup and stopped at `FFA bot targeting: enabling team number`. The previous correction removed only the first failing inline detour; the remaining team-number detour still triggered server termination during installation. No successful live targeting was established by that attempt.
- Plugin 1.3.30 removes every inline detour and byte signature introduced for bot targeting. It uses only per-bot virtual Update/Upkeep hooks. During an active FFA bot AI call, snapshot roster players' team-number fields, present all other active players as opponents, and synchronously restore the snapshot in the post hook. Nested AI calls save/restore enclosing views; entity references prevent restoring onto a reused client slot. Teardown/library removal also restores outstanding snapshots. This is a temporary raw team-number scope, without team-switch calls or roster changes, replacing the prior getter detours. Official Tournament/Casual starts still remove all FFA hooks. Capture identity, position, purchase and combat rows read original teams through the saved context.
- Source/diff review only. No plugin compilation, server restart, gameplay test or persistent-data edit was performed. Owner needs to rebuild/provision 1.3.30 and verify start, bot-vs-bot/bot-vs-human targeting, team displays, and return to normal official team play. Existing purchase-observation code is separate and unchanged. Historical inline-hook compatibility and the existing secondary SourceMod shutdown fault are not claimed fixed.

## FFA bot hook startup correction — 2026-12-30

- Owner reproduced the interruption after adding tracing. Latest attempt (PID 28680, local 01:46:51) logs `cm_start`, match-start entry, all four signature resolutions, and `FFA bot targeting: enabling Update`, then exits before the next stage. This implicates the newly added inline Update hook installation in this attempt; the earlier SourceMod shutdown fault is secondary and did not establish the trigger. The prior observation that the cleanup fault also predates this change does not clear the new code.
- Plugin 1.3.29 replaces inline Update/Upkeep detours with per-bot virtual-method entity hooks. Read-only RTTI/vtable inspection identified CCSBot Update slot 480 and Upkeep slot 479 in both installed Windows x86/x64 server DLLs. Removed their inline signatures, added those gamedata offsets, attach pre/post hooks to current and late-joining bots, track automatic hook removal, and remove all entity hooks on official team-play transitions. Team-number/same-team overrides remain scoped to native bot thinking during enabled FFA.
- Source/diff review only. The known inline Update installation path is removed, but successful installation of the remaining hooks, live FFA targeting and normal team-play transitions remain unverified. Rebuild/provision the updated Agent plugin and repeat the action for owner acceptance. No compilation, gameplay run, server restart, persistent-data change, commit or push was performed; retained operation/stage diagnostics for the retry.

## Owned-server interruption investigation — 2026-12-30

- Owner reported RCON reset followed by owned server exit `-1`, with no visible error popup. Read-only inspection found the latest process (`srcds_win64.exe`, PID 19392) exited at local 01:32:57. Windows Application Error records `0xc0000005` at `sourcemod.2.css.dll+0x173f1` (SourceMod 1.12.0.7265). The same fault was recorded at 00:51:30 and 01:12:33, before the latest plugin compilation at 01:32:04; this alone neither attributes nor clears the new targeting hooks.
- Inspected `%LOCALAPPDATA%/CrashDumps/srcds_win64.exe.19392.dmp` without starting a game or modifying the installation. The failing instruction dereferences a null list sentinel in SourceMod's console-command unregister cleanup, matching `ConCommandCleaner::UnlinkConCommandBase`; stack addresses include DLL CRT teardown and the executable's ExitProcess path. This is a shutdown-time fault that masks the earlier exit trigger. Last saved operation evidence is Prepared on Dust II, five clients, no recording and no official rounds. The existing Agent preserved interrupted evidence locally.
- Added bounded diagnostic logs around known server lifecycle RCON operations (operation names only, no command arguments/secrets), match-start entry, and each new bot hook resolution/enabling stage. No gameplay or shutdown behavior has been changed as a speculative crash fix. Root cause remains unresolved: rebuild/provision the updated Agent/plugin and capture one owner-driven retry to identify the last operation/hook before exit. No build, test, server restart, persistent-data change, commit or push was performed. Matching SourceMod symbol download was unavailable (HTTP 403); no symbol-based stack trace is claimed.

## Default automatic sniper restrictions — 2026-12-30

- New Tournament, Casual and Deathmatch forms now preselect both G3SG1 and SG550 as banned. Centralized the frontend default list, reused it in tournament preview configuration, and aligned the domain fallback and tournament HTTP example. Casual/Deathmatch creation previously replaced tournament defaults with an empty restriction list; it now inherits the shared defaults. Edit forms retain the saved selection, including an explicitly empty list, and owners can deselect either default ban.
- Source/diff review only; builds and tests remain with the owner. Existing persisted match/tournament settings were not changed. No API contract or migration is required.

## Native bot free-for-all targeting — 2026-12-30

- Owner requested bots attack every other player during Deathmatch and combat warmup, while preserving normal team behavior in official Tournament/Casual matches. CSS:DM's damage/scoring mode alone does not change native bot friend/enemy decisions. Added scoped DHooks detours around native bot Update/Upkeep: team-number and same-team decisions treat other active roster players as opponents only while that bot is thinking in enabled FFA play. Networked team assignments, roster sides, native aiming/reaction/navigation and difficulty remain unchanged. Spectators, unassigned clients, absent roster slots and the bot itself are excluded.
- Official Tournament/Casual start disables CSS:DM and removes the bot detours. Paused, prepared, restarting and finalization phases do not activate the override. FFA startup with configured bots refuses to proceed if the targeting hooks cannot resolve. Added Windows x86/x64 signatures and included the new source helper in Agent output, runtime compilation fingerprints and portable publishing inputs.
- Validation is source/diff review and read-only signature inspection: each of the four signatures matches one function in each installed x86/x64 server DLL. Plugin compilation, live targeting, difficulty behavior and transitions back to official team play remain unverified and reserved for the owner. No build/test suite, live server modification, process restart, commit or push was performed. Rebuild/provision the updated plugin through the normal Agent flow before gameplay acceptance; an already running server retains its loaded plugin.

## CSS:DM FFA teammate damage configuration — 2026-12-30

- Owner reported reduced damage against players on the same underlying team in FFA Deathmatch and asked to fix this for both tournaments and matches. Source inspection found CSS:DM FFA enabled together with ordinary `mp_friendlyfire = 1`, conflicting with CSS:DM's documented requirement that normal friendly fire stay off during FFA. The plugin's own live damage callback does not scale teammate damage; it only blocks combat in prepared/restarting/finalization states.
- `EnableCssdm` now sets `mp_friendlyfire = 0` before enabling FFA. Tournament combat warmup keeps it off, and official standalone Deathmatch keeps it off rather than overriding it back to 1. CSS:DM remains responsible for permitting same-team attacks as enemy attacks. Official Tournament/Casual starts still disable CSS:DM and apply the configured friendly-fire value. No global setting is forced off for normal team games.
- Source/diff review only; gameplay damage comparisons and plugin compilation remain with the owner, per their testing preference. No active server settings were changed or game processes restarted. The new source must reach the Agent's `ServerPlugin` output and be compiled/provisioned through its existing install flow (or included in the next portable Agent build); an already running game retains its loaded plugin. No commit, push or merge performed. Prior in-progress reporting fixes and unrelated lockfile/generated edits remain preserved.

## Standalone match reprocess header control — 2026-12-30

- Owner requested the match reprocess button exactly where the tournament button appears, with the same style and functionality. Promoted the existing control to `components/organisms/match-reprocess-button.tsx` and reused it in tournament and standalone match headers, immediately before their existing actions menus. Same outline/small styling, refresh/spinner icon, confirmation dialog, permission grant (`tournaments.manage.all`), analysis-availability gating, busy state, request-ID deduplication and error/retry behavior. Standalone title/confirmation use matching English/Persian translation keys.
- Extended the existing `POST /api/tournaments/{id}/results/reprocess` command to accept the shared session entity for Casual and Deathmatch, retaining server authorization and revision preservation; no endpoint or contract was added. The match page owns one shared results query for both the header and statistics body, replacing the former statistics-only polling query. Standalone detail reads now follow socket invalidation; Agent status reads retain their existing interval. Socket subscriptions include `/matches/{id}` and invalidate the existing standalone/results cache keys. Queuing and successful/failed analysis completion broadcast through the existing notifications; the publisher still omits standalone sessions from tournament aggregate snapshots/global history.
- Source/diff review only. No tests, builds, generation or browser automation were run, as validation remains reserved for the owner. The backend must reload for standalone reprocessing and the accompanying v23 startup-round correction to apply. No analysis was queued automatically. Existing data, branch and unrelated lockfile/generated edits remain preserved; no commit, push or merge requested.

## Casual report startup round reconciliation — 2026-12-30

- Owner reported widespread `IncompleteEvidence` for Casual match `08276400-efd8-4f8f-bd88-742798041735` (Operation Iron Fortress, Mirage, final score 8–8). Read-only API/database/object-storage inspection found successful revision `d99064fd-42d6-428c-be26-d6f1726b2c9b`, map match `cb77e138-aaba-467f-8462-9ffd99553abe`, policy v22. Capture integrity, identities, team mapping and both logs are complete; parser errors and unmatched round ends are zero; 16 authoritative and reconstructed completed rounds exist. However rounds are globally ineligible because startup boundary validation rejects an extra `Superseded` interval, withholding dependent combat/damage/accuracy/rating/award evidence.
- Exact source boundaries: `Restart` ticks 94–1458, `Superseded` 1654–1771, first completed official round 1771–3723, then the remaining 15 completed rounds and a trailing incomplete round. Raw inspection of the supplied capture confirms only two self/world deaths within the superseded interval, with no competitive damage/fire/objective events. Those two startup deaths account for the difference between 114 raw demo deaths and 112 official server-log kills; this count is diagnostic context, not a substitute for per-round reconciliation.
- Corrected `SourceOfficialRoundReconciliation` to permit exactly one superseded interval immediately after an explicit recorded restart and directly before the first completed round in the same segment. It must have no winner/reason and contain only spawn/team/disconnect events or explicit non-headshot self/world reset deaths. Existing checks still reject enemy combat, repeated or mid-match superseded intervals, overlapping boundaries, missing rounds and score mismatches. The interval stays in diagnostics and remains ineligible; no scored rounds or metrics are fabricated. Advanced the analysis policy to `tournament-statistics-v23` so new/reprocessed analyses record the changed rule.
- Source/diff review only; tests and builds remain reserved for the owner. The running backend and existing stored analysis were not restarted or rewritten. This match still needs the backend reloaded with v23 and its existing capture reprocessed through the authorized retry flow; displayed statistics remain the stored v22 result until then. No claim is made that every dependent evidence check will pass before that reprocessing. No commit, push or merge performed; pre-existing lockfile/generated-file edits are preserved on the current branch.

## First-person defuse progress and planted-bomb countdown — 2026-12-29

- Owner authorized a local commit of the objective HUD and native defuse-state correction. No new tests/builds were requested; visual acceptance remains with the owner. The pre-existing lockfile and unrelated generated-file changes are excluded. No push or merge requested.
- Owner supplied tournament `b34a9bf9-b707-4bfb-aad2-86d2b3235210`, capture `74aa226a-8829-4e19-b0c4-0cfe46ce9109`, with Fatali completing a defuse at tick 3426. Read-only inspection of that exact registered recording confirmed `bomb_planted` at tick 2094 and `bomb_defused` at tick 3426 (51.36 replay seconds), but no `bomb_begindefuse` event. Player 0 (`fatAliChah`) has positive native `m_bIsDefusing`, `m_iProgressBarDuration = 10` and `m_flProgressBarStartTime`; C4 contains timer/deadline values. The previous parser only created attempts from the missing event. No OPFS cache corruption was implicated or cache data removed.
- Corrected the parser to reconstruct defuse attempts directly from native player state and native start/deadline timing, with the C4 clock offset rebased to the recorded plant. A baseline false defusing sample cannot cancel an event until positive native defusing has been observed. Separate C4 timing samples allow HUD objectives without a world-model position; defuse identity remains the selected first-person player. Completion removes the bar, so manual review should include the roughly ten seconds before tick 3426, rather than only the completion instant. The supplied recording was inspected as diagnostic evidence; no post-change tests, builds, typechecks, lint runs or browser automation were run. Visual acceptance remains with the owner.
- Owner requested defuse progress for the actual defusing player's first-person view and a persistent explosion countdown alongside the HUD event toasts. Added a persistent C4 notification above transient events and a centered lower-screen defuse progress panel. First-person selection gates both; the defuse panel additionally requires that selected player's active recorded attempt. Other players, third-person and free camera never receive another player's defuse bar. The persistent notification replaces the transient plant toast while active.
- Preserve C4 timer length in bomb samples and record begin/abort-defuse, death/disconnect and round-resolution transitions. Native bomb deadline differences can refine defuse timing without assuming the server's absolute clock starts with the replay; player progress duration and defusing flags refine duration/cancellation where present. Recorded has-kit information supplies the standard event duration when native duration is absent. Bomb lifetime is shared between the world model and HUD, including bomb outcome round-end reasons. Missing bomb/defuse timing remains unknown; no generic bomb timer is invented. English/Persian strings and locale-aware digits are provided through the existing localization/formatting layers.
- All state is reconstructed from replay time, allowing pause, playback speed changes and backward/forward seeks. Refresh/reopen the recording to parse the new objective samples; existing cached raw binaries remain reusable. No API or persistence changes are involved.
- Source/diff review only. Per the owner's standing instruction, no tests, builds, typechecks, lint runs or browser automation were performed for this phase; validation remains with the owner. Work stays on `sina/demo-body-blood`, with the pre-existing lockfile edit preserved; no commit, push or merge requested.

## OPFS replay cache and resumable binary downloads — 2026-12-29

- Owner reported improved loading speed and authorized a local commit of this phase. The pre-existing lockfile edit is excluded; no push or merge requested. Further testing remains reserved for the owner.
- Owner selected OPFS storage with a one-hour lifetime and requested resume after a refresh during downloading. Added a shared binary transport/cache used by the demo query and the asset worker. Entries are scoped by a hash of the user ID and URL, validated against the server's ETag/total length, and retain separately committed 4 MiB chunks. Reloading keeps completed chunks; only an interrupted/incomplete chunk is fetched again. One-hour expiry starts at manifest creation and is checked on access; expired files are reclaimed opportunistically. A 2 GiB reservation budget evicts oldest idle entries. Existing replay length/SHA-256 verification is preserved, and a failed integrity check removes its cached recording.
- Every reuse first makes a one-byte range request through the existing authorized URL, including completed cache hits. Version changes restart against fresh metadata without mixing representations. Web Locks serialize writers to each entry across tabs/workers. Login/logout broadcasts cancellation and clears the OPFS cache; unsupported OPFS/Web Locks and storage quota failures use an uncached download. No authentication tokens are stored. Parsing and scene/GPU preparation remain per-load work. Deployment requires HTTPS or localhost for persistent OPFS support.
- Existing recording and asset endpoints now support byte ranges (206/416) without introducing URLs. Assets use MVC range processing on their seekable stream; recording ranges are forwarded to MinIO/S3 instead of fetching/skipping the entire recording. Recording responses include the artifact SHA-256 ETag and correct Content-Range/Content-Length; single closed/open/suffix ranges and If-Range fallback are handled. Full downloads and existing authorization checks remain available. Updated the manual HTTP requests, README and generated OpenAPI metadata.
- Before the owner's instruction to leave further tests to them: backend Release build and frontend typecheck passed; frontend build/typecheck completed and lint reported one unused fixture variable, subsequently removed. All 12 range/object-storage regressions passed, including a real local S3-shaped HTTP fixture verifying the upstream Range and exact returned bytes. All 11 native-browser OPFS test assertions passed in an isolated Chromium profile, covering refresh reuse, refresh mid-download/resume, user separation, expiry, version changes, revoked access, logout cleanup and quota fallback. These fixture tests do not certify authenticated production replay endpoints or full viewer gameplay. Orval generation completed; no further tests, builds or drift checks were started after the owner reserved testing. Final manual acceptance belongs to the owner.
- Remains on `sina/demo-body-blood`; prior unrelated lockfile changes are preserved. No commit, push or merge requested for this phase.

## Players list career summaries — 2026-12-29

- Owner reported a noticeable speed improvement and authorized a local commit of the tournament/player catalog optimizations and duplicate-read fixes. The pre-existing lockfile edit is excluded; no push or merge requested.
- The Players list previously called `useHistoricalReports`, downloading every historical-report page and deriving table statistics in the browser. Extended the existing `GET /api/tournaments/players` catalog with nullable `matches`, `kd`, `winRate` and `rating`; the list now renders and sorts those fields without requesting historical matches. No new endpoint or migration was added. Player profile/report screens retain their existing history flow.
- Added a focused EF career read using tournament/map joins and roster/team/result joins, with one map-evidence query and one player-result query per batch of at most 128 maps, rather than queries per player. Reads select visible tournament sessions only, active/latest operational scores, and the last successful analysis. Selected revision IDs are retained between queries so a concurrent reprocess cannot mix ratings from one revision with normalized results from another. Avatar lookup remains batched. Scores and ratings currently reside in JSON; their limited summaries are parsed and aggregated on the server, not projected as full reports or returned to the browser. Historical volume still determines the number of bounded batches; this introduces no persistent cache or background service.
- Preserve existing metric semantics: completed maps count as matches, zero eligible-round entries are excluded, K/D uses paired known kills/deaths, win rate includes draws in its denominator, and supported v1 ratings are weighted by eligible rounds. Career fields remain null without report permission/tournament visibility, and hosted-only permissions constrain the query. A permitted player without history has zero matches and unknown ratios/rating. Casual/Deathmatch remain outside career history.
- Player catalog invalidation now follows existing socket catalog notifications. Successful tournament statistics publication broadcasts through the existing notification abstraction, updating the player list when analysis finishes; no client polling was added.
- Verification: Release solution build passed with zero warnings/errors; frontend build/typecheck and lint passed (existing Vite chunk-size advisory); Orval generation and explicit `api:check` passed. Nine career regressions passed, covering PostgreSQL/SQLite SQL translation, missing/partial evidence, paired K/D, map wins, zero-round exclusion and weighted rating; combined career/tournament catalog suite passed 20 cases. All 13 match-detail frontend tests passed, including catalog-only Players rendering without historical-report observers. Provider translation required ordering before record projection and an explicit left join with selected revision IDs; both corrected forms are covered. Actual engine execution, authenticated HTTP acceptance and browser/socket delivery remain unverified. Current branch, prior changes and pre-existing lockfile edits are preserved; no commit, push or merge performed.

## Cancelled duplicate development reads — 2026-12-29

- The reported cancelled/successful request pairs match the root React Strict Mode effect cleanup/remount with React Query consuming each read's AbortSignal. Keep Strict Mode and cancellation enabled. The shared HTTP transport now yields one microtask and checks cancellation before dispatching signalled requests, so synchronous observer cleanup discards the obsolete read before `fetch` while real navigation still aborts requests already in flight. Cookie and CSRF behavior is preserved.
- Initial socket subscription and reconnect synchronization now invalidate with `cancelRefetch: false`, sharing existing reads rather than cancelling/restarting them. Actual change notifications retain their normal invalidation behavior. A socket synchronization may still fetch already completed cached data to close the connection gap; no polling was added.
- Verification: all five `node --test scripts/api.test.mjs` cases passed (observer cleanup/remount, pre-dispatch cancellation, in-flight cancellation, socket synchronization reuse, and CSRF/cookie behavior); frontend build/typecheck and lint passed with the existing Vite chunk-size advisory. Browser Network-panel verification remains unperformed. Current branch and all earlier changes are preserved; no commit, push or merge performed.

## Tournament catalog card summaries — 2026-12-29

- Extended the existing `GET /api/tournaments` response with `completedMatches`, `mapProgressAvailable` and `winner` (`Alpha`, `Bravo`, `Draw` or null). Summaries use validated stored run scores, select the active/latest run per visible tournament in one bounded batch query, and require every map to be complete before declaring a winner. Missing runs or malformed score JSON remain unknown. No new endpoint, schema change or full-report loading is involved.
- Tournament cards consume the catalog summaries directly and no longer request or poll individual results. The owner requires socket-driven updates; the catalog retains its existing `CatalogChanged` invalidation flow. Both Agent observation transports now broadcast catalog invalidation at `MapComplete`, alongside existing completion/stop events, so intermediate map progress reaches the list. Agent game-server reads are unchanged.
- Verification: Release solution build passed with zero warnings/errors; frontend build/typecheck and lint passed (existing Vite chunk-size advisory); Orval generation and explicit `api:check` passed. Eleven backend regression cases passed, including PostgreSQL SQL translation without a database connection, score validity, run selection, access filtering and unknown evidence; all twelve match-detail frontend tests passed, including English/Persian card rendering without a query provider. The initial grouped run query failed provider translation and was replaced by a tested correlated scalar selection. Live database execution, authenticated HTTP checks and browser/socket delivery remain unverified. Debug solution build was blocked by the running Agent's file locks; it was left running and Release was used instead. Work remains on `sina/demo-body-blood`; no commit, push or merge performed, and the pre-existing lockfile edit is preserved.

## Replay knife slash and stab animations — 2026-12-29

- Owner subsequently authorized a local commit of the firing-view alignment and knife-animation work. The pre-existing lockfile edit and private generated game assets are excluded; no push or merge requested.
- Decode `CTEPlayerAnimEvent` primary/secondary attacks for equipped knives into visual action records, including attacks without damage or a kill. The [Valve SDK animation enum](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/shared/sdk/sdk_playeranimstate.h) identifies primary/secondary as 0/1; omitted zero-valued network properties are handled. Retained Dust II contains 17 slashes; Mirage contains one slash and five stabs. Firearm event counts and match statistics remain unchanged.
- Updated the local exporter to preserve the original knife hands rig and authored `midslash1`, `midslash2`, `stab` and idle clips, and to include the shared third-person knife swing. First-person playback clones the skeleton safely and samples those actions by replay time. Third-person slashes use the authored additive swing; stabs use a cosmetic forward arm reach without stretching bones. Older static packs have a simpler slash/stab fallback. No muzzle flash is emitted for knives, and switching back to firearms restores normal recoil, flash and hand IK.
- Built and verified all three private fidelity packs from `E:\Counter-Strike Source`, then installed them under `ClientApp/.local/replay-assets`. Prior packs are preserved in `ClientApp/.local/replay-assets-before-knife-20261229-230850`. Game installation files were only read. Reload/reopen a recording to fetch the rebuilt packs and decode its knife actions.
- Frontend build/typecheck, lint, Dust II/Mirage replay and camera regressions, the actual HTTP-served worker checks, authored-animation/seek/idle/weapon-switch checks and all 250 firearm/C4 grip cases passed. Asset checks now use the active replay packs by default and accept `REPLAY_ASSETS` for staging. The exporter reported a texture-sampler warning and an MP5 mesh warning; comparison with the backed-up pack confirmed the same MP5 vertex/triangle counts, and geometry/muzzle/grip checks passed. Vite retains its chunk-size advisory.
- Visual acceptance remains with the owner; no browser, screenshots or visual automation was used. Exact original third-person stab animation and client hit/miss-specific view-animation selection are not claimed. No new commit, push or merge performed. Pending firing-view work and the pre-existing lockfile edit are preserved.

## First-person firing-view alignment — 2026-12-29

- Owner reported that scorleon's USP headshot on zoopier at tick 1742 appeared below the visible head. Investigation found the sampled camera pitched upward about 10.376 degrees while the recording's firing effect pitched upward about 12.9215 degrees. The firing origin was also present in the demo; the prior visual shot extraction discarded both values. Incoming-hit camera shake was zero on the shooter at this moment.
- Preserve native firing eye origins and normalized pitch/yaw on visual shot records, including when a native effect augments an existing game-event shot. Worker indexing merges those exact observations into compact first-person eye tracks, replacing effectively coincident float32 frame timestamps and interpolating to surrounding samples. The camera uses them only in first-person; body animation, chase/free views and gameplay events are unchanged. Missing firing views retain the existing sampled-camera fallback. The correction never uses victim coordinates or kill outcomes to aim.
- Worker transfer includes all new typed eye-track buffers. The exact tick-1742 origin and firing direction now reach the actual HTTP-served replay worker and camera sampling. Numeric camera checks also project the recorded headshot impact close to screen center, verify interpolation immediately around the shot, stable paused orientation, and third-person exclusion. Existing Dust II/Mirage replay and camera regressions, frontend build/typecheck, lint, served-module checks and diff checks passed. Vite retains its chunk-size advisory.
- Visual testing remains reserved for the owner. Reload/reopen the recording to rebuild its parsed motion tracks; exact visible model/hitbox fidelity and complete client-side spread/recoil reconstruction are not claimed. No new commit, push or merge performed. The pre-existing lockfile edit is preserved.

## Replay Events-tab playback stutter — 2026-12-29

- Owner subsequently authorized a local commit of this session's demo hit feedback, parser cache correction, event navigation and Events-tab optimization. The pre-existing package-lock.json edit is excluded. No push or merge requested.
- Owner narrowed the reported lag to playback while the Events tab is open. Code inspection found the complete static event list and search filter were rebuilt on every HUD time update (approximately every 65 ms). The event-selection callback also changed identity each render.
- Isolated the event log in a private memoized component and stabilized seek/event-selection callbacks. The log now receives stable props during time/player-stat updates; search, event data and language changes still update it. Search text survives tab switches, and actor selection, first-person switching and the three-second lead-in are retained.
- Frontend build/typecheck, lint and diff checks passed, with the existing Vite chunk-size advisory. Browser frame timing and visual smoothness remain unverified and reserved for the owner; no browser/visual automation, commit, push or merge performed.

## Replay event-log lead-in — 2026-12-29

- Event clicks now also select the recorded actor in first-person: killer for kills/headshots, acting player for bomb actions (including planter/defuser), and thrower for grenade events. Round events and events without a resolved actor retain the current view. Uses recorded numeric player IDs rather than displayed names. Explicit selection resets the automatic spectator handoff, including when reselecting the same player; the three-second lead-in and current play/pause state are preserved. Frontend build/typecheck, lint and diff checks passed; visual acceptance remains with the owner.
- Clicking an event-log entry seeks three seconds before its recorded timestamp, clamped to the beginning of the demo, so the owner can watch the event unfold. Timeline seeking and previous/next round controls retain their existing exact targets; event clicks preserve the current play/pause state.
- Frontend build/typecheck, lint and diff checks passed, with the existing Vite chunk-size advisory. Visual acceptance remains with the owner. No commit, push or merge performed.

## Nonfatal hit feedback at Erfan's 00:24 moment — 2026-12-29

- Owner reported ordinary refreshes still showed death-only feedback. The previous server cache reload was incomplete: dependency URLs still used `v=b9508599` with `Cache-Control: max-age=31536000, immutable`, permitting the browser to retain the old parser. Vite's development plugin fingerprint now includes the local GDR patch script's SHA-256, so parser patch changes alter dependency URL versions at startup/config reload. Confirmed served imports changed to `v=3d3b0f40` after this correction.
- Added `research/demo-player-fidelity/check-served-worker.mjs`, a data-only Node VM check that loads the actual Vite HTTP module graph rather than installed library imports. It decodes the retained identical recording through the served demo worker, then executes the served camera/effect modules. At 24.18/24.42/24.66 seconds it verified twelve droplets per hit and camera pitch kicks of about 2.52/2.93/2.93 degrees. Build/typecheck, lint, this served-module check, existing replay/camera regressions and diff checks passed; Vite retains its chunk-size advisory. No browser, canvas or WebGL rendering was used. This correction changes Vite config and adds the diagnostic script; visual acceptance remains with the owner.
- Downloaded the owner's linked capture `74aa226a-8829-4e19-b0c4-0cfe46ce9109` from tournament `b34a9bf9-b707-4bfb-aad2-86d2b3235210` through the authenticated replay API. Its SHA-256 matches the retained Dust II regression fixture. Native blood impacts identify Erfan at 24.18, 24.42 and 24.66 seconds; sampled health falls from 100 to 70, 40 and 10. The current offline parser retains all three impacts.
- Diagnosed the live discrepancy through HTTP source inspection: Vite served a cached GDR parser without the new string-table callback, while the installed library on disk contained it. Native blood effect names could not resolve in that browser path, leaving only event-based death fallbacks. Triggered an in-process Vite config reload without changing config contents; HTTP verification now confirms the callback, native blood decoder, victim metadata and all-body camera jolt in served modules.
- Added the exact nonfatal sequence to the existing replay regression checks: each health decrement has an Erfan blood impact, twelve active droplets and a first-person camera kick before the fatal hit. Dust II/Mirage replay and camera checks and diff whitespace checks passed. This follow-up changed the regression script and project record only. Visual acceptance remains with the owner; reopen the recording after reloading the page to replace any already-parsed in-memory replay. No browser/visual automation, commit, push or merge performed.

## First-person hit feedback across the body — 2026-12-29

- Added a brief 0.42-second damped camera jolt, expanded at the owner's request from head/neck to impacts anywhere on the selected first-person victim. Pitch, yaw and roll are bounded for overlapping hits; third-person/free cameras remain steady. Absolute demo time preserves the same rotation while paused and reconstructs it after seeking, with no accumulated aim drift or carryover from a previous round.
- Blood metadata retains victim identity for native effects and game-event fallbacks. Removed the now-unneeded head/neck camera classification; all body regions trigger the same jolt.
- Build/typecheck, lint and Dust II/Mirage replay regressions passed. Automated camera checks cover leg/stomach/chest/neck/head hits, selected-victim filtering, expiry, round reset, stacked-hit bounds, pause stability, backward seeking, aim restoration and third-person exclusion; both real captures yield identified impact victims. Existing Vite chunk-size advisory remains. Visual acceptance is reserved for the owner; no visual/browser testing, commit, push or merge performed. Continues on `sina/demo-body-blood`.

## Demo player blood on all body hits — 2026-12-29

- Owner reported intermittent visibility. Increased burst lifetime from 0.28 to 0.6 seconds, droplets from seven to twelve, size and red brightness, with a short opacity hold before fading. Added initial spread to help droplets emerge from the victim surface and increased the bounded pool from 84 to 384 droplets for overlapping hits. Build/typecheck, lint and replay regressions passed, including visibility/opacity past the old lifetime, expiry and seek reconstruction. Existing Vite chunk-size advisory remains; visual acceptance stays with the owner.
- Corrected the head/neck-only interpretation: blood spatter applies to bullet hits anywhere on the body, for all players in both first-person and third-person views. The existing shared world-effect pass already supports both cameras and all victims.
- Decode recorded `csblood` temporary effects at their exact impact coordinates, resolving the effect index through the recording's EffectDispatch string table. Extended the existing reproducible GDR patch with a string-table callback; unrelated effects are excluded. This restores nonfatal body impacts in SourceTV captures that omit `player_hurt`.
- Damage events now support every body region with approximate region heights when native impact coordinates are absent. Firearm deaths also provide a fallback; native effects suppress same-victim, same-tick event fallbacks while preserving multiple recorded pellet impacts. Particle playback retains pause, expiry and backward-seek behavior.
- Frontend build/typecheck and lint passed. The existing Dust II/Mirage replay regression checks passed with 246/309 blood bursts respectively, including more impacts than deaths, finite sorted coordinates, particle expiry and deterministic seeking. Vite retains its existing chunk-size advisory. Visual testing is reserved for the owner by explicit request; no browser or visual automation was performed. Work is on `sina/demo-body-blood`, branched from `dev` with owner approval. No commit, push or merge.

## Standalone match abort and profile game relinking — 2026-12-29

- The standalone match action menu can abort an ongoing session even if its Agent is offline. The abort saves the terminal state and frees the active slot while retaining recorded results. The Agent shuts down an owned server after seeing the abort. Standalone reset and Deathmatch shutdown recovery remain available through their existing paths.
- A player can generate a fresh game link code while an account is linked. Successful redemption updates the profile and current and future map snapshots. Completed maps retain their original identities, and a game identity remains exclusive to one player. The Agent and SourceMod plugin synchronize the new identity to the assigned slot.
- Integration verification passed 39 backend tests against disposable PostgreSQL 17 and 11 frontend match-detail tests. The solution and frontend builds, lint, API drift check, replay regressions, and SourcePawn compilation passed. The Agent reset scripts passed syntax checks. Browser and live CS:S acceptance and deployment are pending.

## Demo player crosshair and hit effects — 2026-12-29

- The first-person replay view shows a centered crosshair for equipped non-sniper items. AWP, Scout, G3SG1 and SG550 retain the recorded scope when zoomed.
- Head and neck damage produces a brief low-poly blood burst at the victim's recorded position. SourceTV recordings that omit damage events show the burst on confirmed headshot deaths. Particle positions use replay time so seeking reproduces the effect.
- Frontend build and lint, the Dust II and Mirage replay checks, and a headless WebGL check passed. A synthetic neck damage event verified hitgroup filtering and same-tick headshot deduplication. The build reported the existing Vite chunk-size advisory. Signed-in playback and neck damage from a real capture remain unverified.

## Shared CSS:DM for tournament warmup and standalone Deathmatch — 2026-12-29

- Both phases run the Agent's CSS:DM bundle in free-for-all with randomized preset spawns. CSS:DM owns equipment selection, respawn, placement, protection and cleanup. The Agent supplies the match pool in memory and generates missing preset files on custom maps. Upstream menu choices are preserved. The patched SourcePawn sources and notices ship with the Agent.
- Standalone reports count same-side kills. Warmup scores remain practice-only. CSS:DM and free-for-all stop before official play on the loaded map. The initial extension bootstrap still reloads the level once before publication.
- Two disposable Windows x64 CS:S server runs with four bots verified the restricted pool, same-side frag credit, CSS:DM respawn, varied placements, and the same-map transition to official play on Dust II. Standalone Mirage also returned the same-side kill in its final scores. A forced round restart exposed an omitted CSS:DM spawn callback. A deferred check now asks CSS:DM to handle that spawn, and both restart cases passed on rerun.
- Solution build, frontend build and lint, SourcePawn compilation and 85 focused tests passed. The bundle hash and 1,136 payload checks passed. The build reported the existing YamlDotNet NU1903 and Vite chunk warnings. Human menu interaction, extended multi-map play and release deployment remain unverified.

## Replay asset restoration — 2026-12-29

- The local development checkout lacked its private replay assets. The tournament catalog offers Dust II, Inferno, Mirage, Nuke, Train, Aztec, Cache and Overpass for matches. Aim Warmup is practice-only. Added `scripts/replay/Prepare-ReplayAssets.ps1` to export the tournament maps and the current three fidelity packs from local game files. Repeated runs preserve installed GLBs.
- Installed eight private map GLBs and the three fidelity packs under `ClientApp/.local/replay-assets`. Used the local CS:S server installation and its documented Mirage port. Used the original mod releases for [Cache](https://gamebanana.com/mods/101335) and [Overpass](https://gamebanana.com/mods/103426), exporting the latter under the catalog name `de_overpass`. No game installation changes. The converter reported two Inferno, one Aztec and three Overpass mesh batches without diffuse textures.
- Confirmed the linked capture is Inferno. The authenticated endpoint returned both tournament map GLBs and all three fidelity packs, and both demo downloads matched their registered SHA-256 values. Decoding the captures found flash, scope and explosion events. Neither recording exposes a comparable BSP CRC. The historical replay regression suite, first-person asset check and 250 third-person grip cases passed. Browser visual verification is pending because the verification tab had no signed-in session.
- Added optional replay asset provisioning to the K3s Web updater. It verifies all 11 files, installs versioned asset sets on the node and mounts the selected set read-only. Local simulations passed for first provisioning, cache reuse, image-only updates, and rejection of missing or corrupt assets. Live rollout and playback remain unverified because the node rejected SSH authentication.
- The demo player now shows localized progress while downloading and preparing the map, team models and equipment. Downloads advance by bytes when the response provides a usable length and by completed files otherwise.
- Frontend build and lint passed with the existing Vite chunk-size advisory. Focused checks covered streamed and lengthless downloads, optional and failed assets, scene preparation milestones, and English and Persian accessibility markup. Signed-in browser playback remains unverified.

## Tournament warmup follows match order — 2026-12-29

- Enabled deathmatch warmup runs on each scheduled tournament map, in the same order. The warmup popup shows the order as read-only and no longer offers a separate map picker or a per-map warmup toggle. The existing tournament start readiness requirement still applies.
- The server derives warmup from the tournament map list for new edits and reads of older configurations. Legacy API fields are accepted for compatibility. Active Agent checkpoints retain recovery for a previously selected practice map. No database migration is required.
- Solution build, frontend build and lint, OpenAPI and realtime contract checks, and 74 focused tests passed. A disposable PostgreSQL fixture verified create, edit and Agent detail behavior with legacy overrides. The realtime check required regenerating LF line endings in the Windows checkout and produced no tracked diff. Existing build advisories include YamlDotNet NU1903, Vite chunk size and the offline exporter's missing web root. The live HTTP, browser and CS:S server flow remains unverified.

## Consolidate branches into dev — 2026-12-28

- Owner authorized committing all current work, merging every local/remote branch into dev, pushing dev, and removing branches other than master/dev after verifying inclusion. The fetched origin has only master/dev; local sina/casual-match-management is the only outstanding branch. Master is already an ancestor of dev. Detached worktrees and the pre-existing stash are outside branch consolidation and are preserved.
- Current work includes administrator/UAC bootstrap with validated backend-origin handoff and safe connection diagnostics, saved backend selection for non-portable builds, dependency lock/permission diagnostics and regression coverage, plus the existing compact Agent phase rows and casual detail navigation edits. The recorded live UAC/gameplay acceptance limitations remain; committing does not imply runtime acceptance.
- Current work was committed as db0d30e and merged into dev without conflicts. All fetched local/remote branch tips were verified as ancestors of dev. Verification passed: solution Release build (zero warnings/errors), 40 focused Agent/dependency/abort/ownership tests, 11 shared match-detail tests, frontend build/typecheck/lint and explicit offline api:check. Existing Vite chunk-size and offline WebRootPath warnings remain. Master is unchanged; detached worktrees and the stash are preserved.


## Agent connection after UAC relaunch — 2026-12-28

- Owner reported that the website loads while the elevated Agent stays on its connection retry screen. Current unauthenticated probes confirm localhost:5072 serves /api/auth/me with 401 and /api/auth/csrf with 200. The Agent's development launch profile provides CORLEONMATCH_API_URL only to the initial process; the UAC bootstrap did not carry that configuration into the elevated process. Generic session-restore logging hid the configuration failure.
- Elevation now passes only a validated, non-secret backend origin as an individual bootstrap argument. Startup restores it before endpoint resolution, strips the bootstrap prefix, and preserves installer/update/connect-helper arguments and exit semantics. No passwords, cookies or arbitrary environment variables are relayed. Origins with credentials, paths, query strings/fragments or remote HTTP are rejected.
- Debug/framework-dependent builds can also reuse the saved backend origin and existing address dialog instead of silently requiring an environment variable. Session restore logs the selected backend origin and a safe failure category; saved authentication is preserved. No authentication/certificate/CSRF checks were relaxed.
- Verification: solution Release build passed with zero warnings/errors; focused handoff regression tests cover localhost/loopback/HTTPS, helper paths with spaces, missing origin and rejection of unsafe origins. Live UAC/session restoration still requires restarting the rebuilt Agent. Running Web/Agent/debugging sessions were not terminated, existing preferences/session files were not edited, and no credentials were used for HTTP checks. Changes remain uncommitted with the preceding elevation fix.


## Agent administrator approval and provisioning diagnostics — 2026-12-28

- Owner reported generic Tournament operation access denial after CMT-07. The running Debug Agent is non-elevated, whereas the existing requireAdministrator manifest applied only to portable builds. A cstrike_win64 client is also running, and installed SourceMod x64 binaries differ from the bundle; a loaded DLL remains a possible source of denial even after elevation. No running Agent, debugger, game or server was stopped, and no live installation files or ACLs were changed.
- Added startup UAC relaunch for non-elevated Debug/framework-dependent Agents before settings/provisioning/checkpoints begin. Portable Agents retain their manifest prompt. Arguments are passed individually; already-elevated processes do not relaunch. Cancellation exits cleanly with localized English/Persian feedback and no prompt loop. Headless installer provisioning waits for the elevated child and returns its real result. For debugger attachment, Visual Studio must itself run elevated; otherwise the Agent is a separate elevated process.
- Dependency update failures now identify the affected file and distinguish sharing violations from generic access denial, with guidance to close clients using the selected installation. Elevation does not bypass a loaded DLL lock. Host configuration/data, ownership recovery and existing unrelated edits are preserved.
- Verification: solution Release build passed with zero warnings/errors; focused offline provisioning/repair tests include a held-open native DLL regression. Actual UAC approval/cancellation and a live retry remain for the owner; the current running Debug process has not loaded this change.


## Deathmatch improvements — CMT-07 — 2026-12-28

- Embedded a reviewed offline dependency bundle in development and portable Agents: official CSS:DM 2.1.6-git328 / SM1.12 Windows, SourceMod Windows 1.12.0.7265 plus CS:S gamedata from 7268 (b1761f4), and Metamod:Source 1.12.0.1231. The official 7268 release currently lacks Windows binaries. Both x86/x64 CSS modules and existing Corleon cstrike/SDKTools/SDKHooks/DHooks dependencies are included. Optional GeoIP/MySQL/cURL binaries, MaxMind database, other games' DLLs and debug symbols are excluded.
- Prepare-ServerDependencies.ps1 pins official GitHub archives and SHA-256 values, verifies matching source commits and recursive submodules, and produces the checked-in ~32.7 MB bundle plus checksum. The payload includes accompanying upstream source/build scripts/license notices (GPL-2.0-or-later CSS:DM, GPL-3.0 with SourceMod exceptions, zlib Metamod); runtime binaries are unmodified. Sources/NOTICE are provisioned under addons/corleon-dependencies. Publish-Agent verifies the checksum and retains the single-executable portable update format. No runtime network downloads or extra player software are introduced.
- Installer invokes a headless provisioning hook, deferring to setup if a game has not yet been selected. Detection, settings save and pre-launch provisioning also verify/repair the bundle, including after portable upgrades. Provisioning holds the server installation lease, refuses live SRCDS/unreconciled ownership, checks payload hashes and both native PE architectures, seeds configs/INI/VDF only when absent, leaves unrelated plugins alone, backs up replaced managed files by old content hash, and leaves valid files unchanged. Legacy auto-loaded CSS:DM copies/autoload markers are preserved in disabled locations.
- Only Deathmatch loads the four gameplay plugins and verifies native CSS:DM version before map initialization. dm_bot_quotas remains disabled because Corleon owns quotas. Regular Casual/tournaments start fresh processes with CSS:DM plugins disabled; existing cm_load disables the cvar if present. Provisioning/activation/failures are logged. Existing host configs and map overrides are preserved.
- Verification: offline fresh/upgrade/repair/idempotence/config preservation/legacy deactivation and invalid payload tests passed; the focused run passed 30 dependency/abort/ownership tests. All 11 match-detail tests, frontend build/typecheck/lint, offline api:check, SourcePawn compilation, solution Release build (zero warnings/errors) and single-file portable publish passed. Default Debug build remains blocked by active Web/Agent/Visual Studio locks; those sessions were preserved. Existing Vite chunk-size and offline WebRootPath warnings remain.
- Owner acceptance remains: actual installer/setup and portable upgrade on another machine, native extension load and human join, natural expiry versus active/paused/offline abort, retained stopped totals, and Deathmatch -> regular Casual/tournament without residual behavior. No live match, HTTP mutation, browser/computer automation, merge or push was performed. Existing standalone sessions still do not record/ingest tournament SourceTV demos; tournament capture/upload/processing behavior was preserved rather than runtime-tested.

## Deathmatch improvements — CMT-06 — 2026-12-28

- Removed Finish deathmatch from Web and Agent controls. Actions > Abort retains its confirmation, permissions, busy state, feedback and targeted query invalidation. Legacy Agent finish requests now use administrative safe shutdown.
- Abort keeps Aborted/Stopped semantics and releases backend reservation and endpoint immediately; the owning Agent reconciles within its existing polling loop (or on reconnect), disables CSS:DM, cancels its expiry timer, unpauses, snapshots totals durably, stops the server/download endpoint and archives ownership/checkpoint after acknowledgement. Stopped totals can supplement an aborted Deathmatch exactly once, with owner/roster/score validation and retry protection. Natural timer completion remains MapComplete > Completed.
- Existing policy is preserved: standalone sessions do not record/ingest tournament SourceTV demos, aborted totals remain match history only, and tournament artifacts and durable pending uploads are neither removed nor reset.
- Verification: 18 focused abort tests, SourcePawn compilation, solution Release build (zero warnings/errors), frontend build/lint and explicit offline api:check passed. Default Debug build was blocked by running Web/Agent and Visual Studio file locks; active sessions were not stopped. Existing Vite chunk-size and offline WebRootPath warnings remain. Visual/in-game shutdown, offline reconnect and player acceptance remain with the owner.

## Casual match management — CMT-01

- Branch `sina/casual-match-management` starts from the agreed `dev` baseline `2ee7f04`, as explicitly requested. Visual testing remains with the owner; no merge or push authorized.
- Casual details no longer show Stop in the operational panel. Shared stop handling remains available to other callers; start, reset, pause, resume, join, recover and deathmatch finish are preserved. Administrative actions will live in the details-header Actions menu.
- Verification: frontend build and lint passed; all seven existing shared match-detail tests passed. Visual review is pending with the owner.

## Casual match management — CMT-02

- Reused `ApplyTournamentAction` for casual/deathmatch archive and abort. Tournament administration still requires ManageAll; standalone management follows the existing ManageOwn/ManageAll/ManageAgents authorization. Existing abort reservation release, Agent invalidations/polling, process shutdown and artifact preservation are retained. Offline Agents stop their owned server on reconnection; abort is not a synchronous offline shutdown guarantee.
- Added versioned `UpdateCasualMatch` on PUT `/api/matches/{id}` and domain `EditCasual`, reusing configuration validation. Only unarchived Upcoming matches with no run history are editable. Identity, host, mode, map identity, participants and team assignments remain intact; capacity reductions that would invalidate teams are rejected. Archive retains details/history/recordings, hides matches from the active catalog, and blocks further operations. No migration or asset deletion.
- Added Archived/CanEditConfiguration to the detail contract and regenerated Orval through `npm run api:generate`. Configuration and restrictions are now included in the existing audit snapshot. Thirty-five focused lifecycle/ownership tests passed, including nine new management cases; frontend build and lint passed. Live server shutdown and database concurrency acceptance remain for CMT-05.

## Casual match management — CMT-03

- Added `/matches/:id/edit` using the existing creation form, saved match values and generated update hook. Creation and editing share typed form mapping. Mode/identity/roster are not submitted as configuration changes; Deathmatch sends its duration without hidden round settings. The server-provided edit capability locks started, archived and unauthorized matches into read-only presentation.
- Updated shared form headings and submit labels to respect edit/read-only modes without changing tournament creation behavior. Saves/conflicts use existing feedback toasts; detail/catalog/Agent queries are refreshed after updates. English/Persian feedback and help are provided.
- Frontend build, lint and all nine match-detail tests passed, including saved-value/payload checks for both match modes. Owner visual testing remains pending.

## Casual match management — CMT-04

- Added casual details-header Actions using the same Popover/Button and Dialog primitives as tournament actions: Configuration with settings icon, Archive with archive icon, and destructive Abort with CircleX. Viewers can inspect configuration; mutations require management permission, an allowed status and a non-archived match. Requests use the version captured when confirmation opened.
- Operation/roster mutations disable competing lifecycle actions and vice versa. Stale detail queries disable actions; mutations show progress, block dialog dismissal, do not retry, and provide localized success/error/conflict toasts. Detail, catalog and Agent queries are refreshed after success/conflict. Abort remains available without an online Agent and explains deferred shutdown.
- Archived detail links retain history and configuration inspection while hiding operational/roster editing controls. English/Persian strings and logical layout/RTL direction are supported. Frontend build and lint passed; visual/interaction review remains with the owner.

## Casual match management — CMT-05

- Updated `CasualMatches.http` with named configuration/version/archive/abort requests, expected authorization/status/CSRF failures and retained-history checks. Reused the existing tournament action endpoint rather than adding duplicate lifecycle endpoints. Added accurate 401/403 metadata and regenerated OpenAPI/Orval using `npm run api:generate`; `npm run api:check` passed with no drift.
- Final validation passed: `dotnet build CorleonMatch.sln --configuration Release` (zero warnings/errors), frontend `npm run build` (both TypeScript projects), and `npm run lint` (no diagnostics). All 47 focused backend management/abort/server-ownership/remote-control cases passed; all 46 tests across frontend match-details, tactical-map, reports, statistics and body-heatmap suites passed. Vite retains its existing bundle-size advisory; the offline exporter retains its missing-wwwroot warning.
- Added PostgreSQL tests for configuration racing with start/archive in both modes and extended completed-match tests to assert archived detail/statistics/capture-reference retention. These tests compile but were not executed: the current Aspire instance has no `corleonmatch_test`, and the owner explicitly declined creating it. No alternate database or live application data was used. The existing runner failed its database-presence preflight; database tests remain pending rather than reported as passing.
- Visual testing remains with the owner; no browser/computer automation was performed. Live HTTP acceptance and real Agent shutdown/reconnection are unverified. Abort retains the established eventual coordination path; offline servers cannot be synchronously stopped. Existing standalone sessions do not acquire tournament demo-recording support through this work. All five indexed tasks have separate local commits on `sina/casual-match-management`; no merge or push authorized/performed.

## 2026-12-28 — Build repair and branch consolidation

- Owner authorized fixing build/lint/TypeScript failures, committing all pending work, integrating every feature branch into `dev`, and deleting merged feature branches locally/remotely. Owner explicitly chose to retain both `dev` and `master`; master remains unchanged.
- Typed report/settings skeleton translation keys, preserving literal keys and excluding parameterized report messages from plain labels. Removed the unused Telegram-page translation binding. Moved the feedback hook into `lib/use-feedback-toast.tsx` so the toast component supports Fast Refresh without mixed exports. Existing pending empty-state artwork, opening-duel simplification, replay controls, inventory/vitals documentation and weapon-grip work are included in the authorized consolidation.
- Validation passed: full frontend `npm run build` (including both TypeScript projects), `npm run lint` with no diagnostics, `dotnet build CorleonMatch.sln --configuration Release` with zero warnings/errors, and `npm run api:check` with no drift. All 42 tests across match-details, tactical-map, reports, statistics and body-heatmap suites passed. Replay extraction/camera checks and 250 world-grip combinations passed. Vite retains its bundle-size advisory; the offline API exporter reports its existing missing-wwwroot warning. No database or live game/session changes were made.
- Branch audit: the abort-reservation, casual-controls and disconnect-reporting branches are already ancestors of `dev`; the real-data demo branch is an ancestor of the fidelity branch. The remote already contains only `dev` and `master`. Consolidation can fast-forward `dev` without discarding history. Preserve the existing stash and detached LocalAI worktree; detach clean auxiliary worktrees before removing their merged branch references.

## 2026-12-28 — Shared third-person weapon grip correction

- Owner reported detached pistols and sniper rifles and requested the fix across weapons. The replay sampled Source weapon poses but omitted the hand IK that aligns the arms with `weapon_bone_RHand` / `weapon_bone_LHand`. Several weapons also inherited generic family poses instead of their authored profiles.
- Added `engine/arm-ik.ts`: solve both arms against the authored targets after animation evaluation, preserve limb lengths and the sampled elbow bend, and adjust clavicle reach when required. Restore the mixer-sampled joint rotations before each frame so backward seeking and weapon changes cannot accumulate corrections. Death/throw poses and directly hand-mounted knife/grenade models retain their existing handling. The required geometry-to-Source-socket axis conversion remains in place.
- Expanded the converter's weapon-specific stance profiles and rebuilt all three private player/equipment packs. Installed packs are under `ClientApp/.local/replay-assets`; prior packs are preserved at `ClientApp/.local/replay-assets-before-grip-fix-20261228-232452`. Reload a recording to fetch the rebuilt packs. Game assets remain untracked.
- `check-world-grips.mjs` passed 250 combinations: all 24 firearms plus carried C4, both teams, standing/crouching/walking/running and crouched firing. Checks cover authored target contact, preserved arm lengths, actual weapon geometry proximity, socket conversion and deterministic poses after backward seeking. Maximum hand-target error was below 0.00002 Source units; maximum right-wrist distance from the weapon geometry bounding box was 1.707 units. Existing asset/replay checks and focused TypeScript passed; lint and Vite bundling passed with existing warnings. Full `npm run build` remains blocked by unrelated report/settings typed-translation errors and the unused Telegram settings `t`.
- Browser inspection confirmed the corrected crouched Desert Eagle and standing/moving AWP hand contact in existing recordings. Comprehensive visual acceptance, including all reloads, dual-pistol motion and unusual aim poses, remains pending; an all-weapons demo would help that review. The owner's original replay tab was preserved; a separate verification tab was used. No new commit, push or merge performed for this follow-up.

## 2026-12-28 — Planted C4 on the replay ground

- Owner subsequently authorized a local commit of the demo-player fidelity work and planted-C4 addition. Unrelated pending edits are excluded; no push or merge requested.
- Owner requested the planted bomb be visible after inspecting Mirage at 12:37. Added `engine/planted-bomb.ts` and integrated it into the existing map-depth pass. The proper installed `w_c4_planted.mdl` is exported as `css_planted_c4` in the private gear pack, using its authored ground frame rather than the carried C4's hand socket.
- Extract `CPlantedC4` rotation, ticking and defused properties alongside its recorded origin. Absolute-time selection restores the bomb on backward seeks and removes it on defuse, detonation or a new round. Explicit bomb events and the exact nearby C4 explosion packet close the visual lifetime when an entity remains in the replay after resolving. No gameplay events or statistics changed.
- Private gear pack rebuilt and installed; previous pack preserved at `ClientApp/.local/gear-before-planted-c4-20261228-230713.glb`. Team/map packs remain unchanged.
- Validation passed: planted-model geometry has its base at ground origin; lifecycle checks cover all nine recorded defuses, backward seeking, absence before planting and Mirage's 12:37 / 12:38.385 detonation boundary. Focused TypeScript, lint and Vite bundling passed. Full frontend build remains blocked by the previously recorded unrelated report/settings type errors; existing lint/chunk warnings remain.
- Owner explicitly authorized looking at the linked replay. Browser verification confirmed the planted model is visible on the floor beside the crates from zoopier's first-person view at 12:37. Left the replay paused there. No commit, push or merge.

## 2026-12-28 — Demo player fidelity and spectator controls

- Branch: `sina/demo-player-fidelity`, created from `sina/demo-player-real-data` with explicit owner approval because master predates the integrated player. Existing README/PROJECT edits and concurrent empty-state/tournament-duel edits are preserved. No commits, merges or pushes authorized in the received attachment or performed.
- DEMO-01 implemented: lightweight pooled smoke lobes use recorded projectile endpoint and cloud start/end, with gradual growth and fade. A nominal 18-second visual window applies only when cloud lifetime is absent. Round changes clear prior effects; absolute replay time reconstructs paused/seeked smoke.
- DEMO-02 implemented: retain GDR `blind` events (duration and alpha), combine active events with maximum opacity and apply a first-person-only white shader overlay. Fade shape is a cosmetic approximation (short hold, smooth recovery); recorded duration/intensity bound the effect. Changing selected players or seeking reevaluates active events.
- DEMO-03 implemented: extend the existing bounded temporary-entity hook to preserve `CTEExplosion` and white `CTEDynamicLight` samples. HE/C4 explosions use exact recorded positions/time; a flash light is shown only when matched to a recorded flash projectile nearby. Explicit grenade/bomb events and bomb-exploded round outcomes with sampled planted-C4 positions supply additional supported paths; overlapping duplicate sources are suppressed by time and position. Projectile disappearance alone is not treated as an explosion. No gameplay events or statistics are synthesized.
- DEMO-04 implemented: preserve all grenade trajectories and render interpolated flight positions. Export authored `stand_shoot_gren_layer2`/`crouch_shoot_gren_layer2` as masked additive throw layers, retaining movement. Select the corresponding held grenade before release and hide it at the first projectile sample. The windup/release alignment uses the first sampled projectile time with a short visual lead-in; first-person idle meshes have no rig, so they use a small release gesture and temporary hiding rather than an invented skeletal animation.
- DEMO-05 implemented: rebuild attachment markers and derive muzzle forward direction from muzzle/ejection positions in the imported model basis. This corrects the attachment-local-axis mismatch that sent tracers sideways. Export both Elites world pistols to their authored weapon-bone/left-hand sockets, both first-person muzzle attachments, and independent left/right hand meshes. Each shot shows one muzzle and one hand recoil; third-person firing layers are arm-masked. These recordings expose no authoritative Elites firing-hand property, so shot-order alternation is strictly a visual fallback. Real Elites visual acceptance remains pending.
- DEMO-06 implemented: extract recorded `m_iFOV`/default-FOV changes per player; convert Source horizontal FOV to the camera's vertical convention. Scope overlays and view-model hiding apply to first-person AWP/Scout/G3SG1/SG550 only; other cameras retain ordinary FOV. The supplied Dust II demo contains 40- and 10-degree scoped states. Investigation found the recorded local FOV transition rate is zero, so no artificial zoom interpolation is added. Recorded yaw/pitch remain the viewing-direction source.
- DEMO-07 implemented: export authored crouch/run/walk hold poses and original finger grips for existing weapon profiles; use them above the existing movement layers. Correct dual-pistol sockets and hand-specific firing masks. No scattered per-weapon placement offsets or new reload sequence reconstruction. Grip appearance during movement/firing/crouching and existing reload behavior requires owner visual acceptance.
- DEMO-08 implemented: five-second replay-time grace period, living teammate priority, respawn cancellation, no-target retention, free-camera stability and a localized auto-follow toggle. Explicit playback seek and manual-selection revisions reset the pending switch, including selecting the same player. Pauses/speed changes naturally follow replay time. Map sessions already remount by capture ID.
- DEMO-09 implemented per owner's explicit clarification: drag-to-orbit plus wheel/pinch zoom, without Pointer Lock. Pointer capture, cancellation/loss, focus/mode resets, bounded camera distance and a subtle dragging indication remain local to the viewport. Touch actions are confined to the canvas; surrounding controls remain normal page elements.
- Asset preparation: reproducible converter is `research/demo-player-fidelity/export-players.py`, derived from the existing local prototype's `tools/players.py`; existing Blender/Plumber/SourceIO and installed game files are reused without new dependencies. Three packs were exported into `ClientApp/.local/fidelity-assets`, validated numerically, then copied to `ClientApp/.local/replay-assets`. Prior packs are preserved in `ClientApp/.local/replay-assets-before-fidelity-20261228-225033`. Team packs contain 54 exported clips (57 runtime entries including hand-specific firing masks). Packs/game assets remain private and untracked; production must provision the rebuilt packs separately. Reload the recording to fetch the new packs.
- Focused validation passed: `node research/demo-player-fidelity/check-replays.mjs` checked both original tournament demos (127 deaths, 64 trajectories, 26 blindness events, 90 scoped changes, 467 C4 position samples, 68 explosion/light samples), unchanged shot-event counts, smoke seek reconstruction, particle expiry, auto-follow boundaries and Pointer Event camera behavior. `check-assets.mjs` loaded GLB geometry/animations without images or rendering and checked 24 first-person firearm muzzles, dual-pistol geometry/sockets, one flash per shot, seek-stable hand choice and independent recoil. These are technical checks, not visual acceptance.
- Verification: focused demo-player TypeScript check passed; `npm run lint` passed with pre-existing `feedback-toast.tsx` fast-refresh and `settings-telegram-page.tsx` unused-variable warnings. Vite production bundling passed with the existing chunk-size warning. Full `npm run build`/global typecheck is blocked by pre-existing typed-translation errors in report/settings skeletons and the unused `t` in Telegram settings; those files remain untouched by this task. No backend code, API contract or data changes.
- Visual acceptance remains with the owner. No demo-player screenshot or visual inspection was performed. Browser inventory accidentally selected the brief's source discussion before any player navigation; its manual-testing preference was observed and further UI work stopped. Confirm smoke coverage, flash fade, explosion appearance, throw timing, all weapon grips/muzzles, dual-pistol behavior, scope masks and fullscreen/mobile interactions manually.

## Known issues — 2026-12-28

- [ ] ERR-001 — Tournament and casual match catalog search, status filtering and filter counts are client-side, with no server-side pagination. Entire collections are fetched; casual matches refetch every 10 seconds. This may increase transfer and rendering costs as history grows. Future fix: implement server-side search, status filters, pagination and consistent filter counts, preserving authorization and existing UI behavior; regenerate Orval contracts and verify both catalogs. Owner explicitly deferred implementation; retain current behavior for now.

## 2026-12-28 — Demo event search and camera controls

- Owner inventory implementation: retained GDR carried-inventory histories in the parser worker and bound them to each player’s current playhead. Added a right-aligned strip below HP/armor, ordered flash, smoke, HE, secondary firearm, primary firearm and carried C4; knives are omitted. Existing gun SVGs remain uncropped. More than one recorded flash uses overlapping Zap icons and a localized count badge. Missing/before-first-snapshot/dead inventory is not filled from guesses. Duplicate gun entries are collapsed through the existing catalog; ambiguous same-slot transitions prefer the recorded active gun, otherwise no speculative gun is chosen. No backend, capture or API changes.
- Inventory verification: 11,640 real player snapshots across the two original tournament demos passed inventory/vitals visibility and time-derived selection, including death/absence and backwards seeks. Slot/order, knife omission, duplicate guns, ambiguity and first-snapshot checks passed. English/Persian server rendering verified separate smoke/HE/C4 and weapon images, plus single versus double-flash stacking/count badges. Browser validation on port 5173 showed taha carrying flash, smoke, HE, Glock, AK-47 and C4 at 03:01, all below HP/armor with no console errors. The supplied recordings contain no two-flash snapshot, so that visual state was tested separately rather than claimed as live-recording evidence. Frontend build/typecheck and lint passed with the existing chunk-size warning. Changes remain uncommitted.

- Owner approved the HP/armor presentation and requested removal of the damage-dealt and assist fields from player rows. Sidebar rows now show only kills, deaths, health and armor. Frontend build/typecheck and lint passed; existing chunk-size warning remains.

- Owner vitals correction: the prototype HUD displayed sampled remaining HP and armor/AP, while the integrated sidebar had only a damage-dealt field. Bound health and armor from the current replay frame into every player row with Heart/Shield icons and localized accessible labels. Present dead players show zero health and unavailable armor; absent/spectator samples remain unavailable rather than becoming false zeroes. Death-animation poses are not used because they retain prior live HP. Independent decoding confirmed both original recordings contain varying HP/AP tracks but yield zero `hurt` events, so attacker-attributed damage dealt remains unavailable; health loss is not converted into damage attribution. Frontend build/typecheck and lint passed (existing chunk-size warning). 11,640 sampled player rows across Dust II/Mirage passed, covering zero armor, death, absence and time-derived values. Browser verification on port 5173 confirmed the sidebar values, including fatAliChah at 12 HP/63 armor and scorleon at 62 HP/97 armor after the first round. Changes remain uncommitted.

- Owner authorized a local commit of the completed demo-player phase and refinements. No push or merge requested. The pre-existing TypeScript platform-package lockfile metadata changes are retained outside this commit.

- Owner auto-follow refinement: the render loop now replaces a selected dead/unavailable player with the next living sampled player in replay roster order, wrapping at the end and skipping death presentations even when their retained HP is positive. Camera target and selected sidebar row update together; first-/third-person mode is preserved. If no living pose is available, selection holds until one returns. Free-camera selection is preserved. Frontend build/typecheck and lint passed (existing chunk-size warning). Isolated boundary checks and all 127 recorded-death handoffs across the original Dust II/Mirage captures passed. Browser checks against the owner’s running port 5173 confirmed automatic handoff during playback and immediate recovery from selecting a dead player, with first-person mode retained and no console errors. No server restart or data change.

- Owner artwork refinement: replay kill toasts and event-log rows now replace supported weapon names with the existing catalog SVGs. Artwork retains its aspect ratio with automatic width, object-contain and no shrinking/cropping; toast rows may grow or wrap. Unknown/non-gun weapons retain their recorded names. Actual recorded headshots use a Skull icon in the toast instead of the ordinary Crosshair. Weapon-name and headshot search remain intact. Frontend build/typecheck and lint passed with the existing chunk-size warning; browser visual acceptance of this artwork change remains pending.

- Owner refinement: one camera button now toggles between first and third person and shows the current mode’s Eye or PersonStanding icon, localized accessible name and title. First person is the default when a recorded target exists, including the first target selected after free-camera fallback. The search placeholder is simply “Search” / “جست‌وجو”. Frontend build/typecheck and lint passed; the existing chunk-size warning remains.

- Continued the owner-authorized demo-player integration branch without committing or replacing prior work. Added event search within the existing sidebar and first-/third-person buttons immediately beside playback speed, retaining the surrounding design.
- Search includes recorded headshot flags, bomb actions, round events, player names and weapons. Combined terms narrow results; `round 3` and Persian/Arabic-digit equivalents restrict the round number rather than matching tick digits. Actual headshots now carry a localized label. Search results retain event seeking and have a localized empty state; filtering does not alter playback.
- Third-person mouse input now orbits the selected player's recorded location without being overwritten by recorded aim on the next frame, including while paused. Clicking the viewport requests Pointer Lock; Escape releases capture and canvas focus. Browser denial/absence of Pointer Lock uses drag rotation with a concise localized hint. First person follows recorded aim and uses the existing first-person asset pass. Changing the selected player or camera mode resets the orbit and releases owned input; disposal removes listeners and releases owned capture.
- Verification: frontend build/typecheck and lint passed with the existing chunk-size warning. Ten isolated search checks passed, together with controller checks for paused orbit, following a moving target, keeping manual orbit independent of recorded yaw, first-person position, capture/release, Escape and cleanup. Browser checks on the stored Iron Shield Dust II recording passed headshots, combined round/bomb-plant search, result seeking, empty results, Persian search, camera switching and rendered first-person hands, plus paused third-person drag rotation. The embedded browser rejects Pointer Lock, so real browser pointer capture remains unverified there; the fallback was exercised. The temporary read-only API/frontend hosts were used without migrating, seeding or changing tournament data; the owner's running processes were preserved. No backend/API changes in this refinement.

## 2026-12-28 — Tournament demo player integration

- Owner confirmed that `/demo-player` design decisions are final: bind the existing layout without redesign. Recordings must come exclusively from stored tournament captures; no local demo upload or drag/drop. Owner explicitly approved branching from current `dev` to `sina/demo-player-real-data` because `master` lacks the approved page. Existing unrelated package-lock changes are preserved. No commit, push or merge authorized/performed.
- Replaced preview fixtures with authenticated tournament recording selection and source-aware links. Tournament map status controls open their available recording without changing their appearance. Added thin replay catalog, demo-stream and prepared-asset endpoints, with tournament visibility checks in Wolverine handlers and capture-to-tournament checks before storage access. Assets remain private local files; no schema/data change. Orval contracts are regenerated.
- Ported the parser, sampled motion, animation, camera and Three.js renderer from `D:/css-3drendered-browser` (reference commit `eca81af`), including its pinned GDR temporary-entity hook. One replay clock drives camera selection, recorded K/D, available assists/damage, event feed, scores, seeking, round jumps, play/pause, speed and fullscreen. Missing assists/damage stay unavailable; the volume control remains disabled because the reference has no replay audio. This view does not replace reconciled official tournament reports. Unmatched identities stay visible rather than being assigned a fictional team.
- Private prepared Dust II, Inferno, team and equipment GLBs were copied into ignored `ClientApp/.local/replay-assets`; Mirage was exported read-only from the installed game through the reference converter (292 textured batches, 1,257 static props). Prepared asset streaming now uses the authenticated backend in both development and production; configuration and deployment provisioning are in README.md. Game assets are excluded from Git and Docker build context.
- Verification: Release solution build, frontend build/typecheck, lint and Orval API check passed. Browser playback passed on the actual stored Iron Shield Dust II and Mirage recordings, including player selection, event seeking, round navigation, backwards count/feed restoration, speed, play/pause, fullscreen and English/Persian UI. The narrow responsive layout was also observed. The isolated verification host used PostgreSQL read-only sessions, omitted migrations/seeding and disabled analysis/Telegram background workers. The original Web/Agent processes were preserved.
- Independent checks against both downloaded, registered originals passed roster matching, event-time counts, backwards seeks, final recorded kill/death totals, halftime team scores, backwards score restoration and playback bounds/restart/speed: Dust II 14,278 frames/59 kills; Mirage 18,694 frames/68 kills; six players and 16 completed rounds each. Stable recorded outcomes yield Alpha/Bravo scores of 5:11 on Dust II and 10:6 on Mirage; raw GDR side scoreboard counters were inconsistent across halftime and are not used. Neither recording exposes a comparable map CRC, so exact map-revision agreement is not certified. Eighteen read-only application checks passed for administrator/host access, anonymous/other-host denial, cross-tournament and missing captures, stored checksums, prepared assets and filename boundaries. HTTP checks returned 401 anonymously, 204 for valid existing-admin login, 200 for the authorized catalog/downloads and 404 for missing source IDs.
- One existing handler-generation test passed. Two existing capture-registration tests could not initialize because `CORLEONMATCH_TEST_CONNECTION` and a dedicated local `*_test` database are absent; no test database was created and the production database was not substituted. The first attempted custom solution configuration was unsupported; rerunning the supported Release configuration passed. Existing Vite chunk-size and offline WebRootPath warnings remain; the read-only verification host also reported the existing EF multiple-collection include warning. Restart the owner's existing Web backend to load the new endpoints at port 5173. Other map geometry and production deployment remain unverified.

## 2026-12-28 — Best accuracy recovery

- The saved v19 report for عملیات سپهر خاموش withheld Best accuracy because Mirage recorded two distinct P90 discharges from the same player in one tick. Policy v21 counts each discharge when the capture sequence independently records its impact before the next discharge. It still rejects ambiguous firearm damage or delayed burst assignments when several shots share a tick.
- Offline extraction replayed the original demos and manifest-verified logs for all three maps, with 16 eligible rounds per map. Mirage recovered 435 enemy-hit discharges out of 2,087. The tournament statistics calculator returned پارسا فرجاد as Best accuracy at 25.55%. The Release solution build and 58 focused tests passed. The existing YamlDotNet NU1903 build warning remains. Production deployment, historical reprocessing and browser verification remain pending.

## 2026-12-27 — Operation Iron Shield production incident

- Production Reports returned both maps with their final scores and basic combat data. Mirage had no ratings for any of the six players because native damage reconciliation treated every mid-round connection or team change as evidence loss. Historical ratings require a rating on each included map, so this also blanked those players’ aggregate ratings when Mirage was included. The report endpoint returned HTTP 200.
- On Mirage, the server sampled IronMan’s original player entity 38 times in round seven. Its final samples stayed at the coordinates of a Terrorist spawn. A second connection for the same identity entered spectator while the original slot was still present. The original slot timed out at 20:42:36 server time, and the next connection timed out in round eight. The server evidence establishes those connection failures. The player’s reported out-of-map view and the cause of the timeouts remain unverified.
- Local policy v20 keeps strict damage checks for session changes involving a combat participant and retains evidence for a round when the changed sessions did not appear in its combat. The original SourceTV demos and native logs replayed 16 rounds per map. On Mirage the five session changes in each of rounds seven and eight were unrelated to recorded combat, and damage reconciliation and assist coverage passed. Fifty-six focused tests and an isolated Release solution build passed. The build reported the existing YamlDotNet NU1903 warning. Full production report regeneration remains unverified.
- Both captures separately recorded an extra native round start during SourceTV drain. SourceMod requires Plugin_Changed to apply the final-round restart delay. The local plugin now returns it when increasing that delay, and SourcePawn compilation passed. A live final-round retest remains pending.
- Preserved a verified local archive with the original capture trees, receipts, ended checkpoint, run evidence, snapshot, incident log excerpts and production report rows. Moved this run’s capture tree outside the Agent’s upload scan directory after verification. The supplied production database preview matched the intended completed run and rolled back. No production deployment or database mutation was performed from this session.

## 2026-12-27 — Iron Shield clutch reconciliation and tournament winner

- Owner reported Best clutch as both "No eligible player" and "Incomplete evidence", plus a drawn tournament beside Alpha 15 : 17 Bravo. Winner calculation previously counted map victories (one apiece here), while the header summed rounds. Tournament detail/cards and historical outcome/cup metadata now determine the winner from complete aggregate round scores: Bravo wins this tournament 17–15. Map-level win rates retain their existing meaning. Empty award cards now reserve "No eligible player" for a verified `NoWinner`; missing evidence displays its actual evidence state.
- The Agent's fresh local uploads were observed through the authenticated results API: both maps succeeded under policy v20 and all six players had ratings, but Mirage had `OrderedCombatComplete=false`. The remaining clutch gate rejected the whole map around reconnect life changes. Extracted the original Mirage demo privately with the configured pinned WSL extractor (exit 0, no event decoding errors) and reconciled it against its continuous native capture.
- Policy v21 reconstructs clutch lives from verified capture identities, spawn/team/disconnect events and ordered deaths. Reconciles every death to native/SourceTV order and each round's played/survived set to structured participation. Includes SourceTV team events in round observations, handles halftime changes within the starting frame, ignores unadmitted spectators, and does not treat team selection as proof of respawning. A returning living teammate cancels an ongoing solo attempt; a new life cannot inherit a prior life's winning attempt. Missing identities, gaps, unmatched transition ticks, contradictory survivors and unsupported repeated solo lives remain unavailable rather than becoming fabricated clutch wins. Existing SourceTV reconstruction remains the fallback when the new evidence path is unavailable.
- Backed up the local database again as `%LOCALAPPDATA%/CorleonMatch/ReplayBackups/iron-shield-20261227-230824/corleonmatch-before-clutch-v21.dump`. Reprocessed only the two local replay maps using the established reprocess/extraction/persistence/publisher handlers inside a transaction, preserving prior revisions and original artifacts. Both v21 revisions succeeded with complete clutch evidence; live authenticated results return Erfan (عرفان افتخاری) as Best clutch, 1v3. Original Mirage replay independently yields 25 clutch attempts, eight won. Tournament winner under the corrected calculation is Bravo.
- Validation: isolated full solution build and 121 focused backend checks passed, including reconnect life, missing-identity/gap/death-order/survivor failures, objective-only rounds and aggregate-score winner cases. Frontend production build/typecheck, lint and explicit API drift check passed; four statistics checks, nineteen report-data checks and two real-component English/Persian report/award-state renders passed. Existing YamlDotNet NU1903, bundle-size and offline WebRootPath warnings remain.
- Runtime boundary: the running backend still returns the former `Draw` in historical outcome metadata until Web/AppHost is rebuilt and restarted with these source changes. The live clutch result is already corrected by the new persisted analysis revisions. No debugger or game/Agent process was terminated, no computer-use tool was used, and this follow-up has not been committed or pushed. Interactive visual acceptance and additional live reconnect gameplay remain unverified.

## 2026-12-27 — Owner-authorized local Iron Shield upload replay

- Owner subsequently authorized changing local data to exercise the reconnect fix through fresh Agent synchronization. Recreated Operation Iron Shield in the existing development database with its original tournament/run/map IDs, existing six player identities, original teams/settings, and confirmed map scores (Dust II 5–11, Mirage 10–6). Saved it as completed, with two frozen map snapshots and twelve frozen player rows. No captures, analysis revisions or player-result rows were imported; verified zero analysis revisions before the next restart. Other tournaments and accounts were preserved.
- Backed up the full local database and the previous Agent storage preference under `%LOCALAPPDATA%/CorleonMatch/ReplayBackups/iron-shield-20261227-230824`. The original Agent `Data` directory, its interrupted recovery checkpoint and its receipts remain intact.
- Staged only the two canonical official captures from the supplied archive under `%LOCALAPPDATA%/CorleonMatch/Data-IronShieldReplay-20261227-231134`; verified all eight artifact sizes/hashes byte-for-byte, plus their two manifests. No upload receipts were copied. Created locally scoped, DPAPI-protected completed metadata; the Agent's actual snapshot loader and checkpoint deserializer accepted it. The replay directory has no `operations/current.dat`, so startup retries evidence uploads without trying to resume or launch a game server.
- Changed `storage-path.txt` to select this isolated replay directory on the next Agent launch. The currently running Agent retains its previously loaded directory. On restart, its normal queue should upload all ten files, with new analysis revisions using the corrected extraction policy. The original signed-in local operator and endpoint (`http://localhost:5072`) are retained. The second captured map is Mirage; the earlier Inferno label in the investigation record has been corrected.
- Local infrastructure was unavailable: Docker was stopped and the running Aspire session referenced a removed session network. Started Docker Desktop, confirmed the original named database volume, and used a temporary PostgreSQL maintenance container against that existing volume while all other database containers were stopped. Completed the database backup and scoped transaction, then stopped the maintenance container to release the volume. No named volumes or existing containers were deleted. A full Aspire/AppHost rerun is still needed to recreate its session network; no active debugger/Agent process was terminated.
- Verification boundary: preparation is complete, not an observed successful resynchronization. Fresh uploads, extraction and final report values remain to be verified after restarting Aspire/AppHost and the Agent. Existing AppHost telemetry configuration enables the pinned WSL extractor in Ubuntu.

## 2026-12-27 — Reconnect evidence and global report isolation

- Owner reported repeated IronMan/Meysam disconnects during Operation Iron Shield and requested prevention, without restoring or reprocessing historical data. Work started from synchronized master and is on `sina/fix-disconnect-reporting`; owner authorized the local commit. No push or deployment performed.
- Examined the supplied `agent-backup-20261227T173830Z.zip` offline. Its historical report retains Meysam's 10 Dust II kills and 14 Mirage kills, with reconnect admissions mapped to the same application identity. Mirage has 10 native connection-state events; the old damage reconciliation, assist coverage and ordered-death gates reject a whole map merely for containing such an event. Missing map rating/assists then propagate null through career aggregates, suppressing otherwise valid global ranks. Both captures also contain Agent certification warnings about a post-final engine round; these sidecar warnings do not gate the Web statistics, and Dust II has valid metrics despite the same warning.
- Extraction policy v20 removes connection changes as blanket blockers for native damage/assists and reconciled death order. Actual health uncertainty, missing lethal attacks, identity/team mismatches, missing events and death-order disagreement still fail their existing checks. Departing attackers retain qualifying earlier assist contributions; reconnect session contributions share one player threshold and cannot award self-assists. Survival can be established independently for players with complete opening life evidence; verified participation remains preferred. Clutches still require stable, reconciled life evidence.
- Global career metrics now aggregate available verified observations independently. Ratios and per-map averages use matching covered subsets, and career rating remains round-weighted over valid formula-v1 ratings. Unavailable later maps cannot erase earlier ratings, ranks or known counts. Map totals and chemistry retain covered observations; comparison averages use covered map counts. Global rankings show partial-history help and localized rating map counts. Tournament-wide award comparison stays conservative when required evidence is genuinely missing.
- Verification: isolated full solution build passed; 99 focused backend checks passed, including reconnect damage/assist/life regressions. Offline native-log replay passes assist coverage with no unknown damage contributors for both supplied maps (16 rounds each). Offline aggregation of the supplied historical JSON keeps all six players ranked and retains Meysam's 24 kills, using one of two maps for his available career rating. No stored results were changed by these checks.
- Frontend production build/typecheck, lint and explicit API drift check passed. Nineteen report-data checks, three statistics checks, three body-heatmap checks, nine tactical-map checks and a focused real-component English/Persian reconnect-coverage render passed. The unfiltered statistics-render run passed its two heatmap checks but failed its acceptance-report check because `STATISTICS_RENDER_REPORT` was unset and failed its directory-link assertion; four fixture-dependent checks were skipped. These broader checks are not claimed as passing. Existing YamlDotNet NU1903, Vite bundle-size and offline WebRootPath warnings remain.
- Unverified: live multiplayer reconnect/timeout acceptance and a fresh full demo extraction/publication on a running deployment. No computer-use tools, database changes, migrations or historical reprocessing were used. The separate post-final Agent certification warning remains unchanged.

## 2026-12-26 — Reporting and match-template integration

- Owner authorized merging reporting and the current casual-match/template branch into master while retaining both implementations. Integrated `sina/casual-matches` (`76170f4`) and `sina/reporting-completion` (`cc8888c`) on `sina/merge-reporting-and-match-templates`. Resolved the six overlapping files by retaining both translation/asset sets and the reporting branch's newer tactical heatmap composition, together with the shared empty state and central game catalog from the template branch.
- Verified the supplied map images, shared banner artwork, Glock/radar states, dashboard tournament summary and team-balance skeleton files are unchanged from the casual-match branch. Tactical map overview assets, heatmap renderer and backend aggregation retain the reporting branch versions. Generated `publish/` output added on the reporting branch is retained locally and excluded from the merged source index; its original commit remains in history.
- Validation: isolated full solution build passed, 79 focused backend evidence/heatmap/opening-duel checks passed, frontend build/typecheck and lint passed, 33 frontend data/statistics/tactical-map/body-heatmap checks and 2 focused global heatmap render checks passed. Explicit API contract drift check passed. Existing YamlDotNet NU1903, frontend bundle-size and offline WebRootPath warnings remain. Dependency installation recovered from native module locks without stopping the running debugger/dev server; locked cleanup remnants remain ignored. No application data, migrations or live match operations were exercised.

## 2026-12-26 — Team-balance skeleton shape correction

- Replaced the generic section/card-grid loader inside automatic team balance with reusable `TeamBalanceSkeleton` variants matching the actual tournament/casual rating rows, thin balance bar and caption positions. The skeleton replaces those elements during initial history loading rather than appearing above them; existing roster sections remain visible.
- Skeletons require both a pending query and an active fetch, preventing an endless loader when report access disables the query. Casual balance retains cached ratings during background refreshes. Balancing calculations, permissions, roster-save behavior and error handling are unchanged.
- Verification: production build/typecheck and lint passed (existing bundle-size warning). Twelve temporary real-component checks passed for English/Persian, tournament/casual, initial fetch/cached background refetch/disabled query. Reviewed desktop and Persian mobile fixtures: skeletons measure 68px (tournament) and 60px (casual), with no horizontal overflow. Actual gameplay mutations were not exercised.

## 2026-12-26 — Loaded map-order panel loading correction

- Removed the unrelated results-loading skeleton appended beneath the already-loaded tournament map order. Configuration-backed map rows render independently of the separate results query; scores/statuses continue to appear when actual results arrive. Kept query behavior, analysis retry and error handling unchanged. Moved the analysis-disabled explanation to the existing tooltip component instead of presenting an empty-state panel below a populated map list.
- Verification: frontend production build/typecheck and lint passed (existing bundle-size warning). Six temporary real-component render checks passed across English/Persian and pending-results, analysis-disabled and loaded-results scenarios: Mirage and its image remain rendered without an unrelated skeleton/empty panel; loaded status and the disabled-analysis tooltip remain available. Live browser behavior was not rechecked.

## 2026-12-26 — Owner-supplied empty Glock illustration

- Imported the owner's `download.svg` byte-for-byte as `src/assets/illustrations/empty-glock.svg`, referenced through the central asset registry. Shared empty states now display that Glock instead of the AK/magazine illustration. The compact dashboard next-tournament empty state uses the same SVG at a small size, preserving its summary layout. Loading crosshairs, skeletons, error artwork, interrupted-match radar, messages and behavior are unchanged; the weapon catalog's existing Glock asset is preserved.

## 2026-12-26 — Compact dashboard next-tournament state correction

- Corrected the dashboard Next tournament summary card after the owner reported oversized loading/empty states. Removed the nested section-sized `ContentState`, using two small skeleton lines, a compact no-upcoming-tournament state, or an inline fetch error with retry. Loaded tournaments retain their title link and localized schedule; empty/loading/error states no longer show an irrelevant schedule-unavailable line.
- Wrapped decorative background layers so the shadcn Card's direct-first-image rule no longer removes top padding. Preserved the existing summary grid, background, minimum height and query behavior; allowed long tournament names to wrap within the card.
- Verification: production build/typecheck and lint passed (existing bundle-size warning). Reviewed real-component loading/empty/loaded/error fixtures in English at 1280px and Persian at 390px. Each desktop state is 112px tall; mobile states are 112px, with the deliberately long loaded title wrapping to 126px. No nested cards or horizontal overflow in those fixtures. Signed-in live data and retry interaction were not exercised.

## 2026-12-26 — Owner-supplied map background replacements

- Owner supplied seven exact images, explicitly mapped in attachment order: Inferno, Mirage, Nuke, Train, Cache, Overpass, Aztec. This replaces the pending external image selection for those maps; no further source substitutions were made. Dust II was not supplied and keeps its existing image.
- Converted the supplied files locally with ImageMagick WebP encoder quality 90 (`webp:method=6`), without cropping, resizing or upscaling. Output names are `de_inferno.webp`, `de_mirage.webp`, `de_nuke.webp`, `de_train.webp`, `de_cache.webp`, `de_overpass.webp` and `de_aztec.webp` in `ClientApp/public/maps`. Updated only the shared asset registry so all existing map consumers use these images, including tournament/casual cards. Soldier layers, transparent orange SVG effect, layouts and functionality are unchanged.
- Verified exact input/output pixel dimensions: Inferno 1152×864; Mirage 1000×625; Nuke 637×358; Train 1000×563; Cache 1280×720; Overpass 1000×562; Aztec 1152×864. Nuke's lower supplied resolution is preserved rather than artificially enlarged. Removed the seven superseded public map files after checking handwritten frontend source references.
- Import source is the owner's attachments/local files, not a claim of independently verified external reuse rights. Per-image source paths, output filenames, encoder quality, sizes and SHA-256 hashes are recorded in `research/map-image-review/supplied-images.json`. Earlier external source candidates and licence metadata remain research evidence, not the current runtime asset selection.
- Verification: frontend production build/typecheck and lint passed; every registry path resolves to a local file, WebP headers are valid and all seven output dimensions match their supplied originals. Existing large-bundle warning remains. Live browser crop/visual acceptance was not repeated for this asset-only replacement.


## 2026-12-26 — Shared template states, map artwork and casual match details

- Owner requested application-wide empty/error/loading designs, reload-style page loading, section skeletons, tooltip-only explanatory copy, actual CS:S map imagery, shared tournament/casual cards and casual detail parity. Work remains on `sina/casual-matches` by explicit owner direction; pre-existing Agent, admission, test, README and project-record changes are preserved.
- Added shared `ContentState` with empty-magazine and split-rifle error illustrations using existing weapon artwork, a rotating crosshair page-loading state (replacing the initial AK reload animation at the owner's request), reduced-motion handling, section skeletons and retry actions. Applied it across matches, tournaments, dashboard panels, player pages, reports, settings and relevant dialogs. Added a localized application render-error boundary and designed 404/session errors.
- Visual follow-up: interrupted-match statistics now use the reusable static SVG `OfflineRadarIllustration` in tournament and casual views: three muted radar rings, subtle grid, translucent orange sweep, contact dots and an integrated pause mark. The existing illustration container, messages, spacing and interruption conditions are unchanged; other error states retain their referenced artwork. Frontend build/typecheck and lint passed (existing bundle-size warning); live visual acceptance remains pending.
- `MatchCard` and `MatchArtwork` now supply both tournament and casual cards, preserving soldier/effect overlays over real map screenshots. Shared map/weapon metadata lives in `constants/game-catalog.ts`; old catalog imports remain compatible through a re-export. Existing supplied artwork is preserved. Screenshots are local files in `ClientApp/public/maps`, referenced only through `constants/assets.ts`, so map selectors, reports and match views share the same imagery.
- Card-banner visual follow-up: inspected the dashboard hero and added a `card` variant to `MatchArtwork`, selected by the shared `MatchCard`. It fits the padded soldier asset proportionally within the physical left 40% at full opacity, confines the orange effect to the right 20% with a soft inner edge, and keeps map darkening separate from foreground figures. Missing/failed card map images fall back to the existing dashboard background. Detail banners, dashboard hero, card dimensions, badges, titles, routes and business behavior are unchanged. Production build/typecheck and lint passed (existing bundle-size warning). Real-component English desktop and Persian mobile fixtures were reviewed, including 1280px/390px widths: 160px banner heights retained, all three image layers loaded, no horizontal overflow, and missing-map fallback confirmed. Signed-in live page acceptance remains pending.
- Owner rejected the dark shape embedded in the dashboard effect when used on cards. Card banners now use a transparent, theme-token SVG `CardBannerEffect` with two orange diagonal accents and a faint orange sector, replacing that raster layer and its mask. Dashboard/detail effects, maps, soldiers, text, dimensions and card behavior are unchanged.
- Detail-banner follow-up: removed the remaining `opacity-70`/cover scaling from the shared detail soldier layer. Figures now use the dashboard's proportional `h-full w-auto` sizing and full opacity, above the map/effect darkening; a localized bottom gradient retains title/metadata readability. This applies to tournament and casual detail banners without changing their layout, controls, messages or card variant.
- Casual details now have a map hero, summary cards, persistent Overview/Statistics/Configuration section selection, rated automatic team balancing with an explicit roster-save step, roster display and a statistics table with actual kills/deaths/KD. Saved match rules are exposed through the existing match detail contract and Orval regeneration for the Configuration section. No tournament-only analysis metrics are invented; richer demo-derived tournament analytics remain outside standalone capture capabilities.
- Estimated-rating guidance and selected coverage/date explanations use the existing tooltip/popover component. Help triggers expose accessible descriptions without adding routine explanatory paragraphs. English/Persian strings, numeric formatting and RTL composition are retained.
- Verification: frontend production build/typecheck and lint passed; API generation and explicit `api:check` passed; 18 report-data tests, 3 statistics tests and the focused heatmap-render test passed. The normal solution build was blocked by DLLs held by the running Visual Studio Web/Agent debug session; an isolated full solution build using `--artifacts-path research/template-build` passed (0 errors). Its restore emitted NU1903 for the existing transitive YamlDotNet 18.1.0 package; the frontend retains the existing bundle-size warning and offline export the existing WebRootPath warning.
- Visual verification used rendered real-component fixtures (not a signed-in live session) for English/Persian cards, page states and casual detail tabs at desktop/mobile sizes, including 1440px and 390px. Checked mobile fixtures have no horizontal overflow. Signed-in live navigation, tooltip/tab interactions, roster saving, actual gameplay controls and the new Configuration response against the running old Web process remain unverified. Restart/rebuild the existing debugger session to load the new backend DTO; that session was not terminated.
- Unavailable checks: 6 CasualMatch integration cases fail during fixture setup because `CORLEONMATCH_TEST_CONNECTION` is unset; no test database was created or modified. The broader render suite requires an absent `STATISTICS_RENDER_REPORT` fixture and retains an older directory assertion expecting bot rows, whereas the current directory deliberately filters bots. The heatmap coverage rendering expectation passes with accessible tooltip descriptions. No commit, push, deployment or application data reset.

Map screenshot provenance (owner may request different selections):

- Dust II: [CS:S Dust2 guide on Steam Community](https://steamcommunity.com/sharedfiles/filedetails/?id=2723083585), screenshot `1859425696107871188/3EE99D94F6C6D09A43C4C2F9F8BF31BD6EDBB6D7`.
- Inferno and Train: [official Counter-Strike: Source Steam screenshots](https://store.steampowered.com/app/240/CounterStrike_Source/), image IDs `0000000031` and `0000000027` respectively.
- Nuke: [GameStar CS:S screenshot gallery](https://www.gamestar.de/galerien/counterstrike_source,51596.html), `counterstrike-source-de-nuke00421135169255974_1113268.jpg` (in-image map label confirms `de_nuke`).
- Aztec: [Valve Developer Community CS:S page](https://developer.valvesoftware.com/wiki/Counter-Strike%3A_Source), `Counter-strike-source-screenshot-de_aztec.jpg`.
- Mirage: [GIHANTRICH's CS:S `de_mirage_csgo_new` page](https://gamebanana.com/mods/441788), `6453f53c1435e.jpg`.
- Cache: [Volcano's CS:S `de_cache` page](https://gamebanana.com/mods/101335), its screenshot embeddable (`variant=sd_image`), downloaded as WebP.
- Overpass: [Mr.Lighterman's CS:S `de_overpass_csgo` page](https://gamebanana.com/mods/103426), `5aea3255ec8dc.jpg`.


## 2026-12-26 — Casual admission and reset corrections

- Owner clarified that Casual/Deathmatch retain their saved rosters, but roster players may join at any time. The reported dead spawn and reset/statistics requirements concern standalone matches; preserve the stable tournament flow.
- Plugin 1.3.21 completes the human engine join/class-selection path and supplies the first standalone admission spawn, including late arrivals. Ordinary Casual deaths still wait for the next round; CSS:DM owns subsequent Deathmatch respawns. Standalone start no longer waits for the full roster. Casual initializes with at least one connected player on each side, while Join and account linking remain available during initialization, live play and pauses. Tournament readiness/linking restrictions remain unchanged.
- Native checks exposed an extra Game Commencing reset after the original Casual Live transition. Casual now primes that native check before releasing official play; initialization deaths are excluded from standalone totals.
- Restored the Agent Reset map button and bilingual confirmation for both standalone modes. A durable Resetting -> Prepared transition discards the current attempt, resets round scores, player kills/deaths/participation and the full configured Deathmatch time budget, restores the initial sides, then automatically starts again without warmup. Standalone reset retains the current level and connected clients. Standalone sessions do not record or ingest tournament SourceTV demos; only the replacement attempt's final score rows reach the match report.
- Verification: solution build passed with zero warnings/errors; production and native-fixture SourcePawn compilation passed; 62 focused PostgreSQL/Agent/admission tests passed, including live Casual and paused Deathmatch code redemption, reset score regression, final-result protection and tournament admission regressions. Offline API drift check, frontend typecheck/build and lint passed. Existing large-bundle and offline WebRootPath warnings remain.
- Native fixture `artifacts/standalone-admission/b748fc40/results.json` passed 12 checks: missing human roster member at start, initial admission spawn, ordinary-death behavior, subsequent-round spawning/scoring, reset after halftime with original sides, cleared statistics/participation, no tournament recording, repeated same-process resets, completion and exact final death totals excluding discarded attempts and initialization. Runner/source: `research/run-standalone-admission.py` and `research/standalone-admission-acceptance.sp`.
- Earlier fixtures reproduced a native crash during level reload (exit code 3221226505), including with the current installation's copied addons. The successful standalone reset avoids that reload; it does not resolve or change the separate tournament/map-transition native crash investigation. Failed evidence remains preserved under `artifacts/standalone-admission/`.
- Still unverified: the complete Web-to-Agent reset action with human players, actual human welcome/reconnect behavior and live CSS:DM reset/timer behavior. CSS:DM binaries were unavailable in the inspected local installations; its five-minute default and backend admission/reset rules passed automated checks. No application data reset, commit, push or release deployment.
## Active roadmap — reviewed through 2026-12-26

This is the current work list. The dated entries below preserve decisions, earlier
checkpoints and detailed verification. Phase order is proposed, with temporary
public hosting reserved for last by the owner.

### Recently completed

| Status | Work |
| --- | --- |
| On master | Reports and Dashboard share Corleon Rating ranking, including tied places. Reports has sortable average kills per completed map. Both languages use Jalali dates and report periods. See `fecf437`, `4ea8c29` and `0a061af`. |
| On master | Tournament overview consolidates team management and shows map progress and live player survival. Tournament and global Reports have duel matrices and responsive report filters. See `0989020` through `cd4fc95`. |
| On master | Tournament weapon body heatmap (RPT-NEW-01 / HEAT-01–07), including integrated filters and help. Independent replay reconciled 224 filtered scopes. Manual acceptance remains in Phase 1. |
| On master | Agent refactoring (AGT-01–10), native extractor restructuring, build improvements and UTF-8 regression coverage. These are engineering changes. In-game and full-suite verification remain separate. |
| Pushed reporting branch | Tournament opening-duel tactical map (RPT-04 / RPT-NEW-04), comparison-card layout, and shared tournament/global Kills and Deaths heatmaps with player filters. The branch is six commits ahead of master (`b4ae6c9` versus `3487223`). Focused checks and original-source replay passed. Chrome confirmed the global Mirage aggregate overlay and tournament tab switching, with broader acceptance still open. |

### Phase 1 — Close out the reporting release

- [ ] RPT-CAL-01 and leaderboard acceptance. Under equivalent filters, compare map IDs, player sets and totals across English and Persian, including Meysam, switching back and refreshing. Check full-precision placement, shared ties, podium consistency and average kills per completed map.
- [ ] Accept the body heatmap, duel matrices, opening-duel map and shared kill/death heatmaps. Reconcile duel counts against official enemy kills and exercise live endpoint authorization and filters, selected-player and death-mode views, Dust II/Inferno and the actual Mirage port, coverage states, keyboard/touch, mobile and Persian RTL. Verify historical revision behavior on a separately authorized reprocess, preserving original captures and revisions. Automated and partial Chrome checks are recorded below.
- [ ] Review the six reporting commits for integration. Merge into master only with owner approval.

### Phase 2 — Stabilize Agent tournament operations

- [ ] Reproduce the intermittent second reset after official start and make the release into official play unambiguous. Verify preliminary kills and scores cannot enter official reports.
- [ ] Let the next map start once the previous recording and capture are safely closed locally. Verify slow uploads, retries, restarts and same-BSP warmup transitions with both maps' evidence intact.
- [ ] Verify return spawning at the next round boundary, current participation capture (RPT-035), and end-to-end admission with current Web, Agent and plugin builds. In-game usernames and admission worked after an Agent-assisted relink. Verify fresh-client redemption of a profile-issued code without a player Agent, and cover reconnect and return spawning.
- [ ] Revisit the native official-start crash and SourceMod shutdown fault when the owner lifts the investigation pause. The earlier Agent orchestration milestone remains closed by owner decision.

### Phase 3 — Finish reporting and dashboard follow-ups

- [ ] Complete dedicated opening-duel summaries in tournament and global Reports (RPT-NEW-03). Existing counts, success measures and the tournament tactical map provide a starting point. Agree attempt and round-conversion denominators and T/CT breakdowns before filling the remaining scope.
- [ ] Verify the existing dashboard bindings (RPT-025–031) and Economy (RPT-023) with real data, including current Jalali month, ties, readiness, covered/empty data and activity ordering. Dashboard activity currently lists recorded maps. Economy already displays recorded spending, categories and buy bands.
- [ ] Close outstanding source and saved-report checks for ADR/assists, burst accuracy and disrupted-run results. Validate current per-round participation before considering any authorized historical reprocessing for RPT-035. Keep legacy capture limitations explicit.
- [ ] When the owner resumes the deferred full infrastructure suite, establish a fresh baseline and investigate outstanding failures, including the stale bot-directory render assertion in the separate frontend suite. Record a current baseline separately from the earlier focused and full-suite results.

### Phase 4 — Finish Settings and map management

- [ ] Retest custom roles with administrative grants, assigned-role deletion protection, Telegram and Audit Logs against the running application. The permissions correction and the three tabs are implemented.
- [ ] Verify native and FastDL delivery from a clean LAN client. The restored Mirage BSP loads on the selected host and FastDL has served the expected file size.
- [ ] Add Settings map uploads and official/warmup eligibility, with validation, exact identifiers and confirmed availability on the Agent, server and joining client. Keep warmup-only maps out of official play.

### Phase 5 — Rehearse deployment and decide on cutover

- [ ] Finish the K3s rehearsal checklist below with an approved Web and Agent build, a two-hour soak, private Telegram controls, a short tournament, uploads/results, clean-PC install/update and approved rehearsal cleanup. The rehearsal stack, LAN access, one announcement and an older Agent build are already recorded.
- [ ] Verify extractor operation and isolation, retention, backup/restore and rollback. Decide separately on trusted HTTPS, final data sync, production traffic cutover and the Telegram poller handoff.

### Phase 6 — Add standalone matches and deathmatch

- [ ] Evaluate CSS:DM on the actual Windows CS:S and SourceMod build. Integrate it only if compatibility, clean return to competitive play and packaging are resolved.
- [ ] Add standalone Normal and Deathmatch-only sessions with existing Agent controls and lightweight results. Agree result and retention scope, and keep official tournament records separate. Career/rank eligibility is undecided.

### Phase 7 — Add panel-controlled demo playback

- [ ] Verify demo selection and seek/control support on the installed client. Add playback on the selected online Agent PC, synchronized controls in panel and Agent, a dedicated Agent playback view, and cancellation and recovery without disrupting active hosting.

### Phase 8 — Deferred player features

- [ ] Define competitive ranks and permanent cosmetic rewards before implementation. Verify cosmetic feasibility on the actual installation.
- [ ] Add built-in side-valid character selection at each map start and side switch. Separately investigate native scoreboard avatar feasibility. In-game account usernames are already implemented and accepted after relinking.

### Phase 9 — Temporary public game hosting through Agent

- [ ] Last by owner direction. Evaluate temporary UDP access from another network, endpoint reporting and cleanup before selecting a provider or integrating it into the Agent.


## 2026-12-26 — Authorized commit and remote backup

Owner authorized committing and pushing all pending reporting work on
sina/reporting-completion, including its earlier local-only commits. Preserve
the older task-recording stash and linked LocalAI worktree experiments on
separate sina/archive-* branches so their original state is also recoverable
from origin. These archives are historical/experimental snapshots, not merged
feature work or verified implementations. No master merge or deployment was
requested. Keep ignored secrets, runtime data and generated build output local.

## 2026-12-22 — Report records change when switching English/Persian

- Owner reports that Meysam appears in the Reports Player leaderboard with the English UI but is hidden after switching to Persian. Exact selected filters, affected player identity and underlying response differences have not yet been independently verified.
- Owner subsequently checked further and reports that report records change based on language, broadening the issue beyond a single player or leaderboard row. This is a report selection/presentation observation; no evidence yet establishes mutation of persisted records. Audit the shared Reports data/filter path and affected report pages rather than treating this as an isolated name-rendering issue.
- Owner identified the period filter as the explanation: changing language changes the calendar-based period and therefore the included records. Treat this as owner-identified filter semantics, not independently reproduced evidence or a persistence defect. The earlier visibility report is now understood in this context. Decide whether switching language should preserve the selected absolute date range or deliberately select the corresponding localized calendar period; Owner approved Jalali in both languages on 2026-12-25; prioritize RPT-CAL-01.
- [ ] Reproduce the language switch with the same account and equivalent report filters; trace player inclusion through report data, date/calendar boundaries, search, sorting and rendering. Language alone must not remove a player from equivalent results. Use Jalali calendar behavior in both languages while distinguishing an intentional change in date range from a player-visibility defect; do not assume the cause without evidence.
- RPT-CAL-01 implementation shipped in `4ea8c29`. Equivalent-filter runtime acceptance remains open and must compare included map/match IDs, player sets and aggregate values across report pages in both languages under equivalent filters, including switching back and refreshing. Verify that only localized presentation changes for equivalent ranges, with Meysam's leaderboard visibility as a specific regression case.

## 2026-12-22 — Internet hosting through Agent — lowest priority, last work item

- [ ] Investigate and, if proven viable, integrate temporary public UDP game access managed by the hosting Agent, allowing players on different internet connections to join the CS:S dedicated server running on the host PC. Owner does not want the game server hosted in a production pod; the production panel continues to coordinate sessions and advertise the join address.
- Priority: very low. Owner explicitly directs that this be the last work item, after all other planned work, including currently deferred defects/features. Do not start implementation or a live exposure trial as part of earlier tasks unless the owner explicitly reprioritizes it.
- Candidate approach: reuse an established UDP tunneling provider such as Playit rather than build a networking layer. The proposed Agent lifecycle opens/enables game access for the session, reports a confirmed public address/port to the panel, monitors availability and closes/disables access when finished. Provider choice and automatic provisioning/cleanup support remain unverified; Playit is a candidate, not an approved dependency. References: https://github.com/playit-cloud/playit-agent and https://playit.gg/pricing.
- Status: documentation-level feasibility only. Windows tunnel software and generic UDP support were checked; no installation, account setup, public port exposure, Agent integration or actual remote CS:S join test performed. Before adoption, verify external-network joining, acceptable latency, map transitions, session admission, disconnection/recovery and cleanup with the actual installation. Keep management/RCON interfaces private; expose only the required game services.

## 2026-12-22 — Per-player map heatmaps with real map backgrounds

- [x] Implement the Reports map heatmap player selector with All players as the default. Preserve global report/map/side filters, partial coverage and the distinction between absent evidence and verified empty results.
- [x] Reuse the RPT-04 calibrated top-down overviews and shared weighted heatmap layer for kills/deaths. Preserve world XY until projection and plot 128-unit cell centres. Elevations are combined; unsupported map editions retain the shared unavailable state.
- Implementation update, 2026-12-26: removed movement mode and its UI translations. Promoted the tournament heatmap renderer to components/organisms and its coordinate helper to lib; both tournament and global Reports use the same implementation. Global Reports continues to use its existing authorized, filtered historical evidence, with no extra endpoint, migration or reprocessing. Added a local tooltip provider after live verification exposed the global page's missing context.
- Validation: frontend production build/typecheck and lint passed, as did 9 tactical-map checks, 18 report-data checks and 2 focused heatmap aggregation/render checks. Coverage includes player/side filtering, kill/death separation, negative world cells, partial/missing/empty evidence and English/Persian rendering without an external tooltip provider. Live Chrome confirmed the Mirage aggregate overlay (65 events; 6 of 14 player-map records), All players default and a dropdown containing only Kills/Deaths. Individual-player and death-mode browser interaction, other-map alignment, mobile and Persian RTL visual acceptance remain pending. Stayed on sina/reporting-completion as directed; no commit/push.

## 2026-12-26 — Casual Match and Deathmatch

- [x] Casual and Deathmatch reuse tournament creation with one map, configurable capacity, server settings, weapon category selection and individual bans. Both skip warmup. Hosts save teams separately on the match page before launch.
- [x] Verified both modes on isolated PostgreSQL over HTTP, including creation with an empty roster, saved restrictions, invalid and stale team submissions, match completion and report isolation.
- [ ] Verify custom restrictions in a live game, including the CSS:DM equipment menu for bots and human clients.
- [x] Casual defaults to a configurable 16-round match with halftime after eight. Team Deathmatch defaults to five minutes, with 5- and 10-minute presets and a custom 1–60 minute limit. The server counts only live time and ends the match automatically. The host can still finish early. Pause and resume use the existing server controls. Stop aborts a session.
- [x] Implement standalone admission correction and late joins without waiting for the full roster. Native first-spawn/ordinary-death/next-round checks pass; human engine welcome/reconnect acceptance remains pending (see correction record above).
- [x] Restore Reset map in the Windows Agent for Casual and Deathmatch, without warmup and with fresh score/player totals/timer. Native Casual same-process reset checks pass; complete Agent/human and live CSS:DM acceptance remain pending.
- [x] Timed Deathmatch verified with two bots on an isolated CS:S server. A one-minute session paused for seven seconds reached MapComplete at 67.85 seconds and returned two score rows. PostgreSQL and HTTP checks verified persistence of a ten-minute limit and rejection of zero and 61 minutes.
- [x] Each completed match keeps its own team assignments and player kills and deaths. Casual also keeps the round score. These sessions are excluded from the tournament catalog, global Reports, career data, dashboard results and tournament announcements. Standalone results use the operational run and frozen roster. Tournament demo ingestion and reprocessing reject their IDs.
- The migration defaults existing sessions to Tournament. The updated Web, Windows Agent and SourceMod plugin must be released together. Installation details are in README.md.
- [ ] Verify the complete Web-to-Windows-Agent workflow with human players, including roster admission, disconnect/recovery, pause/resume, both end conditions and report display in English and Persian. Validate the default 16-round Casual configuration with a full match.

## 2026-12-26 — CSS:DM compatibility and activation

- [x] Tested CSS:DM 2.1.6-git328 on a separate local copy of Windows x64 CS:S with SourceMod 1.12.0.7264. Loading the plugins after map startup left bots dead. Loading the plugins and then reloading the same map activated the extension. The Agent waits for a new map serial before configuring the session.
- [x] In an isolated two-bot Dust II trial, each bot died and respawned twice during the same Deathmatch round. Host finish returned both score rows and disabled CSS:DM. A subsequent two-round Casual map switched sides and reached MapComplete with both player rows. Tournament mode subsequently entered Warmup with CSS:DM disabled. These game checks used server commands separately from HTTP/API verification.
- [ ] Human player acceptance of equipment selection, spawn protection, reconnect and a full official match after Deathmatch remains pending. The Agent checks for the separately installed upstream plugins. The binaries remain outside the repository and release package.

## 2026-12-22 — Unexpected second reset after starting official play from Agent

- Owner reports an intermittent warmup-to-official transition defect: after starting the match from the Agent, players begin moving to their positions and can already score kills, then another unexpected reset occurs. The reset appears to the owner to come from the Agent; its actual origin and trigger remain unverified.
- [ ] Trace the official-start sequence across Agent commands, server/plugin restart scheduling and readiness/live-state acknowledgements. Identify why play is released before a later reset, and correct the sequencing so every required initialization/reset finishes before players are released into official play. Do not infer a duplicate command or root cause without evidence.
- Preserve existing logs, demos, telemetry and affected map-attempt records when investigating. Determine whether the early movement/kills occurred in a preliminary round or were accepted as official; verify that discarded preliminary activity cannot contaminate the final score or report, and that valid official play is not unexpectedly reset.
- Status: owner-reported intermittent defect recorded for later investigation and implementation; no reproduction, log reconciliation, fix or runtime verification performed. Acceptance must cover repeated Agent starts from warmup, a single unambiguous release into official play, no unexpected reset after that release and correct capture/score boundaries.

## 2026-12-22 — Agent map transition delayed by capture finalization/uploads

- Owner reports that Agent map changes happen too late and appear to wait for upload completion. This is an owner-observed delay; the exact blocking operation has not yet been traced.
- [ ] Advance to the next map as soon as SourceTV recording has stopped and the completed map's telemetry/capture files are safely closed and preserved locally. Move remaining finalization, packaging and uploads off the map-transition path so they continue in the background without delaying the next map or its warmup.
- Preserve each map attempt's isolated artifacts and identity before changing maps; background work must not read files still being written, mix the next map's evidence with the previous map, lose pending uploads on restart, or double-count retries. Reuse existing durable capture/upload recovery rather than adding speculative infrastructure. Upload failures or a disconnected backend must retain pending work and must not hold an otherwise safe map transition.
- Status: defect and desired sequencing recorded for later implementation only. No orchestration changes, runtime tracing or timing verification performed. Acceptance must demonstrate the next map loading while the previous map's deliberately slow upload/finalization remains pending, correct evidence for both maps, and retry/restart recovery without lost or duplicated results.

## 2026-12-22 — Settings map uploads and map-pool management

- [ ] Add a Settings workflow to upload new CS:S maps and extend the available map catalog, covering additional official-match maps and warmup-only maps. Allow designation of official-match eligibility and warmup eligibility; warmup-only maps must never appear in official-match selection. Reuse the existing separate official/warmup pool behavior.
- [ ] Integrate uploaded maps with the existing Agent/server map availability and client map-delivery workflow. Expose confirmed upload/availability and actionable failures; a successful upload alone does not establish that the server or joining clients can load the map. Preserve existing maps and active tournament selections.
- Before implementation, settle accepted upload formats and companion assets, required catalog metadata/artwork and the permissions for map management. Validate untrusted upload names, paths, content and sizes; do not silently overwrite an existing map or replace files used by an active game.
- Status: requested feature recorded for later implementation only. No settings UI, upload endpoint, storage change, map installation or runtime verification performed. Acceptance must cover an added official map, a warmup-only map excluded from official selection, Agent/server availability, client delivery and actual loading, plus invalid/duplicate upload handling.

## 2026-12-22 — Panel-controlled demo playback through Agent

- [ ] Add a demo-playback workflow: when the selected Windows Agent is open and online, the panel can select a .dem file and request playback. The Agent receives the request, obtains the selected demo as needed, loads it in the local CS:S game client and starts playback. Playback is rendered on the Agent PC; browser video streaming is not part of this request.
- [ ] Provide playback controls in both the panel and Agent: play/pause, seek backward/forward and jump to a chosen point. Synchronize the active demo, playback position and playback/loading/error state from actual Agent/game observations; do not present command dispatch as confirmed playback. Exact seek units, step sizes and any named round/event markers remain to be defined and verified against the installed game.
- [ ] While a panel-selected demo session is active, show a dedicated Agent playback page covering the normal Agent interface and blocking navigation to other Agent pages. Keep playback controls and an explicit Cancel/exit action available. Cancelling must end the playback session and release the navigation lock; define and verify cleanup for completion, failed loading, game exit and lost connectivity so the Agent cannot become stranded behind the page.
- Implementation must use authorized panel-to-Agent commands and validate demo access, file paths and session ownership. Resolve the file-selection source (stored tournament demos, local uploads or both), target Agent/client availability, game-control/seek capabilities and conflicts with active tournament hosting before implementation. Do not interrupt an active match to start a demo.
- Status: feature recorded for planning and later implementation in the current task-recording discussion. No playback code, client launch, control-channel feasibility test or runtime acceptance performed. Acceptance must cover starting a selected demo through an online Agent, controls from both interfaces, synchronized confirmed state, blocked normal Agent navigation and reliable cancellation/recovery.

## 2026-12-22 — Reports player leaderboard follow-up tasks

- [x] Assign player leaderboard places by Corleon Rating descending, using the full value before display rounding. Equal ratings share a place; the podium and leaderboard must use the same ranking. This supersedes the earlier total-kills ordering for Reports player places. Preserve the existing round-weighted rating formula; no participation minimum or play-time qualification is requested. Owner identified Meysam as performing better by rating despite playing fewer maps, exposing the inconsistency between the displayed rating and kill-based places.
- [x] Add a sortable Average kills per match column to the Reports player leaderboard. Calculate total kills / played matches within the current report filters, where the existing Reports definition of a match is one completed map. Preserve unavailable statistics as unavailable and avoid division by zero. Localize the label and numeric presentation in English and Persian.
- Implemented in `fecf437` and `0a061af`. Phase 1 retains browser acceptance for exact rank, shared ties and average kills per match.

## 2026-12-22 — Burst accuracy and same-map warmup transition

- Operation Midnight Hammer’s Inferno capture contained six delayed Glock impacts and three associated damage events in round 9. The former same-tick rule rejected the map’s accuracy and withheld the tournament award. Policy v16 accepts bounded, independently corroborated Glock and FAMAS burst impacts in the same round and still requires agreement with native damage logs. Original native evidence replay passed on Dust II (1,215 discharges and 293 hits), Inferno (1,177 and 285), and Mirage (1,138 and 249). Northern Bastion’s Mirage replay also recovered complete evidence (1,514 and 369). Live report reprocessing with this build remains pending.
- During عملیات شمشیر سنگی the Agent mistook the completed Dust II map for the following Mirage map’s Dust II warmup. The completed 7–9 result and demo were saved. A single verified same-map reload advanced the live run to map 2 warmup without restarting the Agent or server. The coordinator now retries a completed-map transition when the upcoming warmup uses the same BSP. The patched Agent has yet to exercise this branch live.

## 2026-12-22 — Afternoon game release and rehearsal checkpoint

Use the current `counter` deployment as the rehearsal copy while Docker remains the production source. Create a single tournament named `AFTERNOON REHEARSAL - <name>` in Kubernetes and record its UUID. Keep it out of the production data and any new production backup. The checklist is sequential, with the two-hour availability check running alongside the rehearsal.

- [ ] **1. Deploy Web and begin the two-hour check.** Publish the approved Web revision (currently local commit `10dc20c`) to `counter` with the K3s updater. Record the image, starting UTC time, pod readiness and restart count. Check the LAN page and sign-in, then watch the endpoint through the next two hours. Record outages, unexpected restarts and error logs.
- [ ] **2. Exercise tournament creation and Telegram.** Configure a dedicated test bot and private destination on the Kubernetes copy. Create the tagged rehearsal tournament, record its UUID and message IDs, and verify the Persian announcement, scheduled UTC time and Ready/Withdraw controls. Confirm the controls update the Web roster for a linked test account. Keep production Telegram polling on Docker during rehearsal.
  - Owner confirmed the announcement arrived after replacing the proxy. Message IDs and Ready/Withdraw behavior have yet to be recorded.
- [ ] **3. Publish and upload the Agent.** Check the currently published Agent version, then build a higher-version Windows x64 executable with the approved Web revision and current SourceMod plugin. Record the executable SHA-256 and version. Upload to Kubernetes, download via Web and verify the downloaded hash, launch and sign-in. Use an SSH loopback tunnel for the rehearsal if trusted HTTPS is unavailable.
  - Kubernetes currently advertises 1.0.1. Published the 1.0.8 Windows x64 rehearsal executable from commit `202668c` with plugin 1.3.18 and embedded origin `http://127.0.0.1:18080/`. Verified file version and SHA-256 `CD8D8C1A583D18727DE2EE543676341DAAD865E8FE93EBA7E0631AE49637DB35`. The baked address skips the setup prompt and expects the SSH tunnel to Kubernetes. Upload, download and live sign-in remain pending.
- [ ] **4. Run one short tournament.** Assign ready players to both teams and use an installed map. From Web, start warmup and official play with the published Agent. Confirm team admission, usernames, scores, completion, demo upload receipts and release of the active run slot. Confirm a result announcement arrives in the private Telegram destination if enabled. Check generated statistics if the Kubernetes extractor has been validated and enabled.
- [ ] **5. Remove the rehearsal data.** End the run and record its run IDs. Stop writes on the Kubernetes copy and preview `scripts/maintenance/remove-rehearsal-tournament.sql` with its exact UUID and tagged name. Save the MinIO prefixes, object keys and Telegram message IDs it lists. Remove only the listed rehearsal data in MinIO, the private Telegram chat and the Agent's rehearsal files, then apply the reviewed database cleanup. Verify the tournament, its captures and report rows are gone and the approved Agent release is still downloadable.
- [ ] **6. Decide whether to switch production.** Require two hours of stable Kubernetes availability and completion of the checks above. Reconcile Docker changes made since the snapshot, configure trusted HTTPS for direct Agent access, and switch the production Telegram poller only when Docker stops polling. Keep a production backup and Docker rollback available. Recheck the approved Agent release after the final data sync, which can replace the staging release bucket contents.

Cleanup SQL verification passed in disposable PostgreSQL restored from the migration backup. The incorrect name was refused and preview preserved all records. Commit removed one marked tournament and its capture while preserving the other tournaments and all accounts. No production data was changed during verification.

## 2026-12-22 — Tournament operation error toasts

- Web tournament controls now show action failures from the Agent and backend in a dismissible toast. The Windows Agent shows the same failure on the selected tournament detail page for local and remote commands. Operator-facing reasons include missing host maps, game-server rejections and active-run conflicts. Raw compiler, file and transport diagnostics stay in the Agent log.
- Operation Obsidian Eagle had no active participants. The backend rejected its run claim for an incomplete roster, and the Agent initially displayed a stale-version message. Run claims now preserve the roster rejection code through the realtime and HTTP responses. The Web and Agent tell operators to assign ready players to both teams. Loopback and Chromium checks verified the roster toast along with the distinct stale-version behavior.
- Solution build, frontend build and lint, OpenAPI generation and drift checks, and 44 Agent presentation tests passed. A loopback Agent test verified the missing-map receipt, local toast state, dismissal and tournament scoping. A Chromium test with controlled responses verified Web failure details, conflicts, reset failure, dismissal and successful actions. Live deployment of the update remains pending.

## 2026-12-22 — K3s deployment and LAN access

- Deployed one Web replica, PostgreSQL 17 and MinIO in `counter` on the single-node K3s server. Restored a checksummed production Docker database dump, cold MinIO archive, and ASP.NET Data Protection key ring onto local-path volumes. Imported the Web image directly into K3s. Docker returned to service after the backup.
- The owner confirmed the Kubernetes app worked through SSH forwarding. Direct LAN access at `http://192.168.0.219:30080` returned HTTP 200 after the Web NodePort was created. Kubernetes Telegram polling was kept disabled while Docker continued serving. Final traffic cutover and trusted HTTPS access for the Windows Agent remain pending.
- Added bootstrap, restore and LAN manifests plus the PowerShell Web updater. A local Docker build and mocked transfer and rollout checks passed. The updater has yet to perform a live rollout.

## 2026-12-22 — Live naming and admission verified after relinking

- The live warmup loaded `scorleon` as the human roster name. The client connected as `sina` with a validated game ID different from the linked ID, so it stayed in spectator mode before the plugin could apply the account username.
- With the owner's approval, stopped the test warmup through the running Agent and replaced the account's game link through the authenticated Agent operation. Verified the stopped run and read back the new link. The owner confirmed the fresh test worked. Native logs show the player admitted to CT and renamed to `scorleon`.

## 2026-12-22 — Warmup blocked after an aborted run and empty upload receipts

- The aborted tournament still held the global slot because its interrupted checkpoint was in the Agent's previous data folder. With no local dedicated server running, recovered the checkpoint under its original operator and used the normal Agent stop flow. The backend acknowledged Stopped at sequence 7 and released the slot. The original checkpoint was backed up and captures were preserved. The server confirmed Warmup on the next run.
- Preserved 16 empty upload receipts under backup names. On the next drain, the running Agent received 404 for four runs absent from the current backend and retained their captures locally. The queue source now treats empty, invalid and mismatched cached receipts as unconfirmed, verifies the original files and retries through the existing idempotent upload operation.
- Solution build passed with an AppHost YamlDotNet package advisory warning. A loopback test verified replacement of empty and mismatched receipts, reuse of confirmed receipts, and the existing missing-run and transient-conflict behavior.

## 2026-12-22 — Account usernames in CS:S

- Human tournament players use their existing CorleonMatch account username in game. Ordinary players can edit their profile display name. Username changes require Manage Users, including at the account write. No new profile field or database migration is required.
- The hosting Agent receives usernames in the existing roster name value. Web roster and participant views use display names. Plugin 1.3.18 applies the name after admission and restores it after client-side name changes. The game name uses Source's 31-character limit. A new hosted run takes the current usernames when it loads the roster.
- Solution build, frontend build and lint, Orval generation and drift check, SourcePawn compilation and 46 focused PostgreSQL and Agent tests passed. Live admission and initial naming passed after relinking. Manual name-change and reconnect checks remain pending.

## 2026-12-22 — Add players from the Teams tab

- Administrators can search and select human players next to Manage bots for upcoming tournaments. The picker uses a desktop dialog and the shared mobile bottom sheet. Confirmation marks players ready and fills the smaller team first, with existing assignments and tournament settings preserved.
- Release build, frontend build and lint, OpenAPI drift check and desktop picker search passed. The running development API now challenges anonymous requests to the new route with 401. Mobile interaction and authenticated saving remain unverified.

## 2026-12-22 — Historical reports follow tournament read permissions

- The historical Reports feed now uses the same tournament read scope as the catalog and individual results. View Reports remains required. Users with View Tournaments receive completed map records regardless of roster membership, and own-tournament access limits the feed to hosted tournaments.
- Release solution build, API drift check, Wolverine handler generation, 17 frontend report tests and an in-memory report check passed. The in-memory check covered nonparticipant rows, archived tournaments, pagination and denied grants. Live HTTP verification remains pending.

## 2026-12-22 — Role-based tournament visibility

- The owner confirmed that View Tournaments grants access to the Web catalog and tournament details regardless of roster membership. Completed and archived tournaments are included. Viewing results also requires View Reports. Accounts with only Create Tournaments or Manage Own retain access to tournaments they host. The detail response sends connection addresses only to tournament managers and active participants.
- Release solution build, API drift check and an in-memory handler check passed. The handler check covered nonparticipant access, own-tournament scope, report permissions and connection address visibility. Live HTTP checks and production rollout remain pending.

## 2026-12-22 — Tournament creation without participant assignment

- Removed the Alpha and Bravo participant pickers and roster inputs from tournament creation. New tournaments start with an empty roster. Existing tournament editing and team assignment remain available while the owner decides the future workflow.
- Release solution build, frontend build and lint, and Orval generation and drift check passed. The Debug build was blocked by assemblies in use by the running Web and Agent. Live browser and HTTP acceptance remain pending.

## 2026-12-22 — Agent captures for missing tournament runs

- Demo and evidence uploads and run observations return 404 when the run or its tournament is missing. The Agent keeps captures on disk, shows the missing-run upload status and skips further uploads for that run during the current session. A new session rechecks the run, including after a backend restore.
- Solution build and OpenAPI drift check passed. The PostgreSQL/Wolverine regression and 44 Agent presentation tests passed. A loopback upload test confirmed that the next queue drain skips the missing run, retries a separate run after 409 and retains the local manifests. Live Web and Agent activation remains unverified.

## 2026-12-22 — Deferred competitive ranks and permanent rewards

- Owner approved recording this feature for later work; this entry authorizes planning only. No ranking/reward implementation or runtime verification has been performed for this decision.
- Competitive rank should be difficult to increase and easier to lose. Keep visible competitive standing separate from the internal skill rating used for team balance and from existing performance/reporting ratings; define their exact relationship before implementation.
- Initial ladder direction: five main ranks with three divisions each for the small LAN community. Names, thresholds and any future expansion remain to be finalized. The earlier seven-rank example was exploratory, not the initial scope.
- Progress should primarily reward wins, accounting for opponent strength rather than raw kill farming. Placement matches, sustained promotion requirements and a small demotion buffer were discussed as design directions. Exact formulas and protection rules remain pending; +8 for a win / -12 for a loss was illustrative, not an approved formula. Seasons and inactivity decay are not yet decided.
- Owner explicitly requires permanent ownership of all earned rewards, including skins, medals and other cosmetics. Demotion changes current rank only: never reclaim, disable or require re-earning an awarded item because rank falls. A player demoted from Diamond to Silver may continue using a previously earned Diamond skin. Regaining a rank must not duplicate the same reward grant.
- Reward candidates include rank-achievement badges, profile frames, custom weapon finishes, seasonal medals and tournament trophies. Exact rewards, unlock criteria and seasonal rules remain pending. Current-rank indicators must reflect current standing; permanent achievement items record past accomplishments.
- Keep rewards cosmetic without competitive gameplay advantages. Custom per-player weapon-skin distribution, entitlement enforcement and compatibility on the actual CS:S installation require a feasibility prototype; no working implementation or Steam inventory/trading integration is claimed. The earlier suggestion of revocable rank-exclusive cosmetics is explicitly superseded by the owner's permanent-reward requirement.

## 2026-12-22 — Tonight's commit verification

- Owner authorized recording the deferred character-selection feature and committing/pushing tonight's work. Scope includes identity-prompt protection, independent warmup maps, spawn protection, map-wide navigation spawning, official-map admission/transition fixes, supporting regressions and project records. Deferred names, avatars and character selection remain documentation only.
- Final checks: full Release solution build using isolated artifacts passed with zero warnings/errors; frontend production build/typecheck and lint passed; explicit Orval api:check and realtime:check passed; all 53 focused Agent presentation, identity-log and warmup-map checks passed. SourcePawn compilation passed without warnings after correcting the initial command-line argument formatting error. No live server restart, database mutation or new native gameplay test was performed for this commit.
- Existing Vite large-chunk warning and offline OpenAPI export's absent-wwwroot warning remain. Earlier native/migration evidence and pending owner acceptance are recorded separately; these final static checks do not close the multiplayer identity, Inferno/Nuke/Mirage spawn, statistics or native-crash follow-ups.
- Preserve unrelated pre-existing package-lock.json metadata and DemoUploadHandler.cs whitespace edits outside this commit.

## 2026-12-22 — Deferred default character selection

- Owner requests built-in CS:S player characters only, with a fresh character-selection menu at the start of every map and after every side switch, including halftime. No custom model downloads are required. Recorded for later implementation; not implemented or runtime-verified.
- Selection controls appearance only; tournament team assignments remain server-owned. Offer and accept only characters for the player's current CT/T side. Validate every selection on the server, reject forged opposing-side choices and stale menus after a side change, and apply a valid new-side character immediately when switching before offering the new choice.
- Owner accepts keeping the previous valid choice for the current side when the menu is dismissed, or using a side-valid default if there is no previous choice. Never retain the opposite side's character across a switch.
- Before acceptance, verify both sides, dismissals, forged requests, stale selections, map changes, respawns and halftime transitions on the actual installation. Deferred alongside in-game display-name synchronization and profile-picture feasibility.

## 2026-12-22 — Owner accepts warmup scoring and flow

- In response to the remaining-work checklist, owner confirms the warmup CT round-score issue is resolved and the warmup flow is done. Mark native warmup team scoring and the separate-map/repeated-selection/protection/official-transition flow owner-accepted; remove them from the remaining-work list. Keep the explicitly deferred random-spawn checks on Inferno, Nuke and Mirage separate and pending.
- Clarified the remaining identity-prompts item: it refers to the repeated Link game identity replacement dialogs previously reported while other real players joined. Its existing status is test-confirmed, with final owner multiplayer acceptance deferred until the next play session; no recurrence is newly reported by the owner's clarification question.

## 2026-12-22 — Map-wide warmup spawning on stock maps

- Owner acceptance: tested the updated random warmup spawning on Dust II and reports it is good. Mark Dust II's placement behavior owner-accepted. Owner will report later on Inferno, Nuke and Mirage; keep those live map checks pending. The earlier automated Inferno checks remain separate from owner acceptance, and this report does not establish those other maps as passed.
- Owner reports that Dust II/Inferno warmup respawns still concentrate at CT/T starting zones. The previous collision-checked random walk was safe in sampled locations but did not meet the intended map-wide distribution; earlier tests checked changing positions rather than distance from both starting zones.
- Plugin 1.3.17 now reads Source v16 NAV data (generic subversion 0 and CS:S subversion 1), resolves navigation areas reachable through adjacency connections from either team's native spawns, and randomly samples their floors. Standing/floor/player clearance and water/hurt-volume checks still apply; crouch/jump/avoid/transient/obstacle-top/cliff areas are excluded as spawn candidates. Existing short-step expansion remains a safe fallback for absent/unsupported NAV, with its limited coverage explicitly documented. No new extension/library is required.
- Reads loose and Valve-filesystem game-archive/embedded NAV data. The parser bounds file size, area/edge/list counts, offsets and coordinates, and rejects malformed input without adopting a partial navigation set. Initial archive tests exposed relative-seek behavior that advanced packed-file reads incorrectly; changed unused-field skipping to bounded sequential reads. Inferno coverage was then verified directly from its packaged NAV, without installing an extracted copy. A loose NAV copy is used only inside the Dust II fixture to exercise that branch. All source include files participate in Agent compiler caching/publishing.
- Final native samples: Dust II read 992 areas, with 879 eligible reachable areas; 96 actual respawns covered 37 distinct 512-unit map cells, with 77 more than 512 units from every CT/T spawn point and a maximum such distance of 2231.6 units. Inferno read 1664 areas, with 1408 eligible reachable areas; its 96 respawns covered 45 cells, 81 outside both starting zones, maximum 2716.2 units. All sampled standing hulls were clear. Five malformed/unsupported NAV fixtures per map (bad magic/version, excessive count, truncation and NaN coordinates) were rejected, followed by successful reload of the real navigation data.
- Dust II's full native regression also passed random placement, interaction/weapon-switch cancellation, real damage blocking, five-second expiry, bot absence/return, 0–0 warmup team scores, and the change to official Inferno before recording. Early attempts that still used the fallback failed the stronger coverage checks and were retained; do not report those as successful navigation tests. Final evidence: artifacts/warmup-navigation-dust2-final.log and warmup-navigation-inferno-final.log, with native observations under warmup-score/89fcb11f and 1f6cd62e. Research runner disables only its copied SourceMod auto-updater for repeatable fixtures; the host installation's configuration is unchanged.
- SourcePawn compilation and full Release solution build passed with zero warnings/errors. Packaged portable Agent 1.0.7 at artifacts/agent/releases/1.0.7/win-x64/CorleonMatch.Agent.exe. Updated README. No API/schema/frontend change, production plugin reload, live run restart, release upload, commit or push. All isolated test servers stopped; the owner's existing game server/process was preserved. Owner visual/play acceptance of the new release remains pending; install it after the current test ends. This does not close the separately deferred native crash or reporting follow-ups.
- Format/API references consulted: https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/server/nav_file.cpp and https://github.com/alliedmodders/sourcemod/blob/master/core/logic/smn_filesystem.cpp. Implemented a bounded reader for the needed area fields, not an engine navigation editor.

## 2026-12-21 — Fix late admission blocking a queued official start

- Owner reports the aim_warmup session functioned well, then Start Match changed to Dust II but the Agent remained in Warmup. Read-only checkpoint/native inspection confirmed the original start request remained pending for map zero, no official-start intent had been consumed, and recording was off. All nine bots had valid current-map spawn readiness; the connected human was assigned T but dead and ready=false. This was a genuine readiness stall, not a stale display.
- Root cause introduced by the independent-map change: Death correctly limited deathmatch respawn loops to PracticeWarmup, but the shared Respawn callback also required PracticeWarmup. Final official-map preparation sets warmupCombat=0, so Admit's scheduled one-time spawn for a late/rejoining player was discarded. Plugin 1.3.16 now allows that first admission spawn during the Warmup readiness stage, while enforcing roster membership, current team, attendance and dead state. Already-ready deaths still do not start a deathmatch loop during official preparation. Readiness itself is not overridden.
- Added an isolated native regression using the real Admit/Respawn path. The old callback failed; the corrected callback passes both late-admission readiness and absence of a ready-player deathmatch loop. One corrected-build fixture attempt lost RCON at warmup setup before reaching the regression; its unchanged rerun passed. Evidence: artifacts/warmup-late-admission-before.log, warmup-late-admission-after.log and warmup-late-admission-after-rerun.log, with native fixture observations under warmup-score/e283148e and 3e3dbfad. SourcePawn compilation and portable Agent 1.0.6 publishing passed. Package: artifacts/agent/releases/1.0.6/win-x64/CorleonMatch.Agent.exe.
- Current-run recovery preserved the same server PID/run and all map/results state. A guarded unrecorded native round restart did not release the human's admission state. A temporary server-only helper then supplied exactly one real CS_RespawnPlayer call for the validated connected user/serial, guarded by the exact run, map, Warmup phase, zero scores, recording=false and ready=false. Its first synchronous console-capture attempt safely refused without spawning; scheduling that check outside the console callback captured authoritative state correctly. The existing Agent request subsequently started official play normally. Native status confirmed Live on de_dust2, recording=true, ten players and 0–0 at acceptance; the helper was unloaded and its installed binary removed. No ready flags, scores, checkpoints or official-start guards were edited, and the game server/Agent/debug session was not restarted.
- Owner can continue this first map. The live server still has plugin 1.3.15 loaded; further cross-map admissions may encounter the same old callback until the updated Agent installs 1.3.16 during a safe normal startup. Use Agent 1.0.6 for a clean full multi-map retest after this run. This does not resolve the deferred native crash investigation or independently certify the completed report.
- Final Release solution build passed with zero warnings/errors. Backend independently reports Live on map zero (score 1–0 at the later read); confirmed the temporary helper binary is absent. No commit or push.

## 2026-12-21 — Reconcile stale installation marker after data replacement

- Owner's new warmup tournament hit "The server marker belongs to another tournament." The restored database had replaced the earlier development tournament records, but the selected game installation still contained its old .corleon-server.lock for bbd0ba31-296e-4104-9a89-c5f6bc474a09, PID 1224. Verified that tournament was absent from the restored database, PID 1224 was absent and no dedicated server was running. The current run 20f94738-631a-4e42-b3b9-14710a385e48 for tournament db09afa1-b219-4a53-a620-3cc174e73751 was Interrupted at 0–0, with no official-start intent or prior server evidence.
- Preserved the original marker and encrypted current checkpoint under ignored artifacts/stale-server-marker-20261221/. Cleared only the hash/identity-checked old marker under an exclusive installation lease, rechecking process absence. Kept the old private server configuration, all historical captures, current checkpoint and restored tournament data. Ownership guards were not changed or bypassed in source.
- Invoked the supported authenticated recovery operation for the existing new run, then its supported warmup action. Both Agent receipts confirmed success. The first local helper misread the successful receipt's field name (accepted versus succeeded); verified Prepared state and did not repeat recovery, then issued only the pending warmup action. Current dedicated PID 32088 is in aim_warmup, Warmup, 0–0, recording false, with the original new run retained. Launch & Join is available; official start remains gated by player readiness. No official match was started, no debugging session was stopped and no source commit/push occurred.
- Owner's saved plan is official Dust II/Inferno/Mirage with practice aim_warmup/Dust II/aim_warmup. Continue the live random-spawn/protection/transition acceptance on this tournament. Native state evidence is in the ignored recovered-state.json beside the marker backup. This also records a restore follow-up: installation ownership metadata must be reconciled with the restored database before starting a new run.

## 2026-12-21 — Independent warmup maps, random respawns and spawn protection

- Owner closed the previous score fixture and authorized warmup changes: random map respawns; damage protection ending on interaction or after five seconds; a separate warmup map pool; warmup-only maps excluded from official selection; at most one selected warmup map per official slot; and replenishment of shorter lists when practising before every map. Owner clarified that replenishment cycles in selection order (X/Y/X) and movement, firing, use or weapon switching ends protection.
- Added nullable TournamentMap.WarmupMapName with the additive SeparateWarmupMaps migration. New configurations persist an independent ordered warmup sequence, cycle shorter selections and distinguish first-map-only practice from practice before every map. Legacy null mappings retain their original map. Backend rejects aim_warmup as an official map; the frontend lists it only in warmup selection, with official maps still available there. Generated the OpenAPI/Orval client and checked realtime contracts.
- Agent checkpoints now retain warmup-to-official map-load intent separately from official-start intent. Start Match on a different practice map changes to the official BSP, waits for fresh connected/team/spawn readiness and only then consumes the original explicit start request. No practice recording is started. Later maps and Reset return to their configured practice maps; final official preparation disables deathmatch mechanics. Host validation and FastDL cover both map pools. Existing ambiguous official-start recovery guards remain in place.
- Plugin 1.3.15 builds a bounded, collision-checked random spawn pool by expanding through reachable space from native spawn points, checks standing clearance and distance from living players, and avoids water/hurt volumes. If no candidate is usable, native spawn remains. Damage protection uses the server damage hook, expires after five seconds, ends on movement/fire/use/reload/jump/weapon selection, and clears before official play or disconnect. Include files participate in runtime compiler caching and portable publishing.
- Inspected the supplied css-1637-aim_warmup.zip as map data only. Installed its BSP without overwriting existing map files; generated and installed the matching bot NAV locally. The supplied resource file contains comments only and produced a resource-manifest warning during the first tests. Removed only the newly installed, hash-matching sidecar afterwards; its original archive/extracted copy is preserved and it declares no additional resources. Map load/play checks succeeded. No map binary was added to Git.
- Validation: full Release solution build passed with zero warnings/errors; 53 focused domain/Agent/identity regression checks passed; frontend strict typecheck/build/lint, Orval generation and explicit drift check, realtime generation/check and SourcePawn compilation passed. Existing Vite chunk-size and offline-export missing-wwwroot warnings remain. An isolated disposable PostgreSQL container restored the supplied dump, applied the migration, retained all 11 historical map rows with null legacy mappings, and persisted the new X/Y/X mapping. It was removed afterwards. No SQLite migration/provider-readiness claim is made.
- Native acceptance passed on aim_warmup and Dust II: sampled spawns have clear hulls and changing locations, action and weapon-switch cancellation works, real damage is blocked during protection and applies after expiry, native team scores remain 0–0, and the server changes to the official Dust II/Inferno map before recording. Initial aim-map setup hit a harness NAV-output directory/reload issue, corrected in the isolated fixture. A later final-build run lost its RCON connection at warmup startup; its unchanged rerun passed. No new root cause or native-crash fix is claimed. Evidence is under ignored artifacts/warmup-score/0e3fd468, d8ed7e50, 819032b2 and 922b6d5c, with build/test logs under artifacts/warmup-*.
- Published the final local portable Agent 1.0.5 to artifacts/agent/releases/1.0.5/verified-win-x64/CorleonMatch.Agent.exe. Earlier local builds remain separate. No release upload, commit or push. Existing Web/Agent/debug processes and restored application data were preserved; isolated game servers were stopped. The live Web schema/restart, updated Agent installation, browser editor acceptance and full Web/Agent multi-map/reset/recovery acceptance remain pending. Restart Web and Agent with the new code before the owner's bot retest; Web startup applies the additive migration.

## 2026-12-21 — Owner's evening tournament acceptance reports

- Item 8 accepted: owner confirms that after restoring participation following an absence, they spawned correctly when the next round began. Mark next-round spawning after attendance restoration owner-accepted, superseding the earlier uncertainty. This is owner-reported gameplay acceptance; it does not independently reconcile participation-derived statistics or resolve the separate official-map admission bug.
- Item 7 investigation authorized: owner cannot recall the trigger and requested inspection plus a bot tournament retest. Verified no dedicated server or active application run before starting. Created isolated native 2v2 bot tournament fixtures on Dust II, outside application persistence and the selected installation's writable files. Local copied Telegram configuration remains enabled for the real destination, so no Web tournament was created and no test announcement or report was generated.
- Native baseline: the selected installation's plugin reports 1.3.13; the current source/bundled plugin reports 1.3.14. Both completed controlled warmup probes with CT/T native and engine team scores remaining 0–0: before/after native Game Commencing, repeated team wipes, temporary bot exclusion/restoration and subsequent bot activity. The first harness attempt stopped at an invalid textual attendance argument; corrected the harness to the plugin's 1/0 protocol and completed both full runs. No application/plugin correction is justified by this non-reproduction alone; keep the owner's warmup scoreboard defect open.
- Added research/warmup-score-probe.sp and research/run-warmup-score-check.py for repeatable native observation; probe SourcePawn compilation, Python syntax check and diff whitespace check passed. Evidence: ignored artifacts/warmup-score/89d434dc (installed 1.3.13) and 42ad391e (current 1.3.14), each with observations.json and verified-summary.json. Source, game settings, historical data and existing Web/Agent processes were preserved.
- Left only the current 1.3.14 isolated server running for owner observation: PID 28368, run 43e1fb27-7fd7-4058-89b1-a71ccddd7e2f, map de_dust2, Warmup, four bots, recording false, application scores 0–0; loopback connect 127.0.0.1:27195. Bot processing is enabled. This is a native fixture, not a Web/Agent-controlled tournament; an unrostered human can inspect as spectator. The baseline fixture was stopped. Human-client scoreboard observation and reproduction remain pending. The current server's scoped RCON/private configuration is under its ignored artifact directory; do not publish secrets or stop another server when cleaning up this fixture.
- Item 4 accepted: owner confirms the other LAN PCs joined and actually played the server's Mirage map successfully. Mark the practical Mirage missing-map/join/play requirement owner-accepted, superseding the earlier tentative result. This is owner-reported gameplay acceptance; exact download traffic and file hashes were not independently inspected. No map installation, configuration change or new test was performed in this update.
- Item 3 accepted: after the targeted unlink and immediate code-generation/regeneration test, owner reports "works" and confirms in-game registration/linking had already worked before. Mark profile code issuance/regeneration and the prior !link CODE admission flow owner-accepted. The earlier roughly 20-minute generation error was not reproduced in this retest; do not claim a root cause or code fix. No further linkage mutation or restoration was requested or performed by this acceptance update.
- Item 3 test preparation: owner explicitly requested unlinking their connected game identity to test profile code generation. Verified the live local development volume, the scorleon account and its exact LanGame row; no active tournament run or dedicated server was present. Preserved that row in ignored artifacts/game-link-one-pc/identity-before-20261221-193531.json, then deleted exactly that row in a guarded transaction which rechecked absence of active runs. Confirmed zero remaining LanGame links for the account. Telegram linkage, credentials, historical frozen identities and all tournament/report data were preserved. Web and Agent were left running; no code-generation outcome is claimed. Next owner test: refresh the profile, generate a code, then immediately generate another to reproduce the reported restriction and capture its exact error.
- Checklist workflow: after settling or deferring each item, present the next remaining item to the owner without waiting for another request.
- Item 2 (native server start/shutdown crashes): owner explicitly defers investigation until after the other remaining work, when a separate discussion can allocate time. Keep the defect open at the end of the current work list. Owner reports these crashes have never caused an unreliable tournament report in their experience; record this as owner-observed reporting reliability, not independent evidence reconciliation or proof that every crash path preserves complete capture. No crash fix or new investigation was performed for this update.
- Item 1 (repeated game-identity replacement prompts): owner accepts the correction as confirmed by the current automated tests for now. Keep it on the remaining-work list as "test-confirmed; final owner multiplayer acceptance pending." The owner has no other players available for a live retest and will give the final verdict after the next multiplayer session. Do not close the item or record live acceptance based on the automated checks.
- Owner reports approximately three tournaments played tonight and considers the overall application successful, with remaining bugs to address. The owner subsequently directed this session to record reports and list remaining work only; discuss fixes afterwards. No further implementation or runtime mutation is authorized by this reporting update.
- Accepted by owner: second-PC LAN connection; in-game account linking and team admission through !link CODE without a player Agent; absence/withdrawal bot quota behavior without the join/kick loop; all-permission custom-role behavior (previous checklist item 11); dashboard (13); mobile layout/interaction (14); and first-login password change (15). These are owner-reported live outcomes, not independent runtime checks. Role deletion with assigned players (12) was not included in the custom-role acceptance.
- Tentative result: missing-map delivery/Mirage appears to work to the owner because other PCs had differently named Mirage maps. This does not independently establish that a clean client downloaded and loaded the exact server BSP. Retain the result as probable, with exact missing-file download/transition acceptance unconfirmed.
- New code-generation defect report: the owner encountered an error referring to roughly 20 minutes while obtaining a profile game-link code. They require immediate generation of a fresh one-time code without waiting for a previous code's lifetime. Record issuance/regeneration separately from code validity and successful in-game redemption. The exact error text and reproduction sequence are not established; no cooldown cause or corrective implementation is confirmed.
- Failed acceptance: native team scoreboard still increases during warmup. The previous suppression/zeroing implementation is not accepted as fixed, despite successful bot quota behavior. Actual running plugin version and a new runtime trace were not established in this report.
- Item 7 clarification: owner specifically observed the CT team's native round score increasing during warmup. Individual kills/deaths were not checked and are not the concern for this report. T-side score behavior was not established. Keep the unresolved defect scoped to warmup team round scoring; no cause, reproduction trigger or corrective change is confirmed by this clarification.
- Best accuracy: owner reports the missing award affects Operation Northern Bastion only. Keep the existing capture-correlation investigation scoped to that tournament; do not generalize this to all tournaments or invent missing accuracy values.
- Portable Agent distribution/update (16): partly accepted (owner: "ok kinda"); remaining details are unspecified. Telegram Persian announcements/participation (17): owner confirms it works and wants changes, whose details remain unspecified. Defer those questions and all further fixes until the owner resumes the discussion.
- Remaining prior checks not resolved by these reports: live confirmation of the packaged Agent 1.0.4 identity-prompt correction; native start/shutdown crash diagnosis; exact next-round spawning after attendance restoration; independent disrupted-run capture/report and abandoned-attempt reconciliation; and assigned-role deletion protection. Prior owner-accepted reset, pause/resume, uploads/results, reprocessing, avatars/title alignment and auto-balance outcomes remain accepted.

## 2026-12-21 — Owner observation: repeated game identity replacement dialog

- The owner reports that the Agent continues displaying the "Link game identity" replacement dialog while already connected and playing. The dialog shows the correctly linked host ID and asks whether to replace it with a newly reported ID. The shared RevEmu log receiving remote clients' identities is the suspected cause based on the earlier live investigation.
- Acceptance criterion: while hosting or actively participating, the Agent must retain the verified account association and avoid replacement prompts based on other clients' log entries. Agent 1.0.3 includes an active-host guard, but the live recurrence was observed on the existing running build; verification of the new release remains pending. Owner requested recording only. No live process, tournament, account association or backend was changed by this observation.

### Follow-up — Repeated identity prompts corrected in Agent 1.0.4

- Owner subsequently authorized fixing the repeated prompts and requested the cause. Source inspection confirms the reader selected the latest UserConnect identity from shared RevEmu logs, rejecting different IDs only when they shared the newest timestamp. Dedicated-server connections can write remote players into these logs. The dialog decision key included each candidate ID, so successive players caused fresh replacement questions. The exact running Agent version from tonight was not independently established.
- Background synchronization now preserves an established account link without offering replacement. Replacement confirmation is reachable only after an explicit successful Agent settings save, with no active operation or local dedicated server. Serialized synchronization prevents overlapping prompts/requests; account and observed-identity checks run again after asynchronous work and confirmation. No existing account association was changed.
- Extracted the bounded log reader for regression coverage. It rejects multiple distinct accounts anywhere in the scanned log tails, including different timestamps and different log files, and still accepts repeated observations of one account. Identity observation pauses while a local dedicated server is running. Mixed/shared logs can leave automatic identity detection unavailable rather than guessing which player is local.
- Validation: full Release solution build passed with zero warnings/errors; all five identity-log regression tests passed; SourcePawn compilation and portable Agent 1.0.4 publishing passed. Executable: artifacts/agent/releases/1.0.4/win-x64/CorleonMatch.Agent.exe. README describes the revised linking behavior. Live hosting/client confirmation and installation/update remain pending. No process restart, release upload, database mutation, commit or push was performed. Preserved the unrelated frontend lockfile change.

## 2026-12-21 — Live warmup host identity correction

- The real production tournament `fb420665-7028-4333-993e-c1290c37eb0f` was in warmup on run `cbebb8be-c035-48ba-8017-addae704deb9`. The host's saved game ID differed from the identity authenticated by the dedicated server. Observed the shared RevEmu client log receiving remote players' identities. Existing account and frozen-roster guards correctly rejected a replacement during the tournament.
- With the owner's explicit approval to reinitialize warmup only, backed up PostgreSQL and the Agent checkpoint. Confirmed the real run was in warmup with no official recording, no captures and zero scores, and the authenticated host ID was unclaimed. Corrected only the administrator's LAN-game link and two unplayed roster snapshots in a guarded transaction, recording an audit entry. Updated the copied local checkpoint, restarted only the Agent, recovered the existing dedicated server and reset the current warmup through the supported Agent operation. Verified the same tournament run and dedicated-server PID remained active, both clients retained their team assignments, and the host played in the assigned CT team. Docker was kept running.
- Added an Agent guard against automatic identity linking/relink prompts while a local dedicated server or owned operation is active, because the shared log cannot safely identify its local client in that situation. Release solution build and SourcePawn compilation passed. Published portable Agent 1.0.3 for later installation. The new guard has not been exercised on the live Agent, which remains on its current build during the tournament.

## 2026-12-21 — Production data and disposable tournament trial

- The owner designated the Docker production data as final and important, and wants a trial tournament with two human players and bots whose data can be removed after testing. At the time of this decision, production contained ten user accounts and one upcoming real tournament, `fb420665-7028-4333-993e-c1290c37eb0f` (عملیات پولاد سربلند), with zero report snapshots. Telegram announcements were enabled for the real group.
- The trial must be distinctly identified and its exact tournament ID recorded if created in production. Existing archive behavior retains historical results, so archiving alone does not satisfy a request to remove trial data. Any eventual cleanup must be scoped to that tournament's database records and its unshared storage objects, including analysis output, after verifying the run has stopped and backing up the relevant records. No cleanup or additional tournament creation has been performed pending the owner's selection of players and environment.
- Owner subsequently created the production trial `ede2784c-f6c2-499b-a85b-1ec64c38b581` (عملیات پولاد سرخ), with two ready human participants and Mirage/Inferno warmup enabled. Start Warmup was blocked by the local Agent's interrupted development checkpoint for tournament `df4c34b2-1784-4361-b79b-be3643254bdf` on Aspire port 5072. Confirmed no dedicated server or active production run, preserved the original development data and moved its exited-server ownership marker to `Data/operations/development-detached-20261221/` under LocalAppData/CorleonMatch. Restarted the portable Agent with a separate `Data-Production` storage folder. Its session, game installation, storage and tournament list synchronized, and the production remote operation status returned Ready with `canStart: true` for the trial. Actual warmup launch is pending owner action. No production tournament data was deleted or altered.
- Owner started warmup and joined from the host, but a second LAN PC could not connect. Verified the game server's actual UDP endpoint and SourceTV listener, and found the existing Source-specific firewall rules applied only to the Public profile. Added a Private-profile local-subnet UDP rule for the verified `srcds_win64.exe` on ports 27015–27054. The live server responded to a Source UDP query at its LAN address; FastDL served the full Mirage BSP length. The active warmup was preserved, pending confirmation from the second PC.

## 2026-12-21 — Production match analysis

- Production analysis remained pending because isolated extraction was disabled and the executable hash was missing. With owner approval, verified a narrowly extended Moby seccomp profile in a disposable non-root container. The bubblewrap process had no effective capabilities, no external network routes, no application directory or runtime secrets, a read-only demo and an isolated writable output directory. A known demo extracted successfully under the production resource limits.
- Configured the production environment with the validated profile and native extractor SHA-256. Backed up PostgreSQL and recreated Web only after confirming there was no active tournament run. The Release build passed, Web returned HTTP 200, and the production dispatcher picked up the pending revision. Revision `f8156850-8aa6-4b11-80fa-8990798a8c0f` terminated with `InvalidDataException`; report generation for that capture remains unresolved. The owner requested to proceed with another tournament without further deployment interruption.
- Reproduced the Mirage failure using the saved recording. The 64 MiB intermediate file limit stopped a complete 68,700,766-byte extraction. Raised the shared intermediate limit to 128 MiB while retaining the 64 MiB published result limit and existing isolation. The Release build and six focused extractor tests passed. Recreated Web with no active tournament run and reprocessed through the administrator API. Revision `d90deb7b-2518-4ba4-82f9-a36ebc2bd447` succeeded and recorded its result object and statistics.
- Operation Northern Bastion's draft Results API returned successful analysis for Mirage. All 16 official rounds reconciled. The Best accuracy award remained unavailable because 102 impact events in official rounds 3–8 had no matching firearm discharge from the same shooter and tick in the saved capture. Other verified combat metrics remain available.

## 2026-12-21 — Agent server address setup

- Redesigned the first-run server address dialog using the existing Agent logo, dark native title bar, input and button styles. The English and Persian layouts explain the HTTPS requirement for remote servers and show the default Docker localhost URL. The configured server address still uses the existing validation and storage.
- SourcePawn compiled and the Release solution build passed. Rendered and inspected both localized WPF layouts. Published the single-file Windows x64 Agent version 1.0.2 at `artifacts/agent/releases/1.0.2/win-x64/CorleonMatch.Agent.exe`; live first-run connection and release upload remain unverified.

## 2026-12-21 — First-login password change

- Creating a player or resetting an account generates a temporary password and requires the player to choose a replacement at next login. The web session is restricted until that change, with current-password verification, Identity password policy and antiforgery protection. Existing sessions with a replaced security stamp are rejected.
- Updated the live Docker deployment after backing up its database. The additive migration marked the nine existing accounts issued generated passwords for a change and exempted the seeded `scorleon` administrator. Previously distributed passwords are valid until each player changes theirs. The administrator's Persian display name is also configured for Docker and Aspire seeds.
- Release solution build, frontend typecheck/build/lint and Orval generation/check passed. An isolated Docker/PostgreSQL HTTP test verified login with temporary password, blocked profile access, CSRF/current-password/unchanged-password rejection, successful change, old-password rejection, new-password login and administrator reset. Four focused account, admission and Telegram PostgreSQL regressions passed. Verified the deployed migration, all ten account flags, administrator login/logout and the live SPA bundle. A real player's completion in the browser remains pending.

## 2026-12-21 — Persian Telegram announcements and participation buttons

- Telegram announcements, results, highlights, linking replies and test messages now use Persian independently of the website language. Tournament announcements show the Jalali date and retain the stored UTC time. The announcement shows readiness counts and offers Ready and Withdraw buttons while participation is open.
- The server verifies the current bot, message and destination, resolves the sender's linked CorleonMatch account, and applies the existing participation rules. Unlinked users receive a private Persian alert. Existing tracked messages can be updated in place, and the publisher attempts to close legacy polls.
- The Release solution build, frontend build and lint, and PostgreSQL regression with a simulated Telegram bot passed. The regression covers unlinked rejection, stale message rejection, authorized readiness and withdrawal, count refresh, and button removal on tournament completion. The owner reported that the feature works. Delivery to the real Docker destination is pending its configuration and test.

## 2026-12-21 — First Docker deployment on the Windows LAN

- Published Web on TCP 8081 because another local service occupies 8080. Docker publishes Web on all host addresses, and PostgreSQL and MinIO remain on the internal network. Documented startup and how to find the current LAN address after DHCP changes in README.md.
- With the owner's approval, set the trusted Ethernet connection to Private and added a Windows Firewall rule for TCP 8081 from the local subnet. Docker Desktop already starts at Windows sign-in.
- The first image build hit an Ubuntu package download failure over HTTP. The HTTPS build with retries succeeded. Vite reported the existing large-chunk warning, and npm reported an advisory about the esbuild install script policy.
- Backed up the existing production PostgreSQL volume before startup. The application applied the pending migrations and retained the existing user. PostgreSQL and MinIO passed their health checks. Web served the login page and compiled JavaScript on the LAN address, including after a Web container restart. The login page also returned HTTP 200 from a separate Docker container through the host LAN address. Anonymous access, missing CSRF rejection, administrator login, session lookup and logout passed. A separate physical LAN device, a Windows reboot and actual DHCP reassignment remain unverified.

## 2026-12-20 — Checklist implementation and acceptance

| Checklist item | Implementation | Remaining live acceptance |
| --- | --- | --- |
| Missing maps, including Mirage | Native downloads and automatic restricted FastDL for oversized maps; missing host Mirage restored | Real dedicated server successfully loaded restored Mirage and served the exact BSP length through FastDL. Owner's separate-client download and map transition remain unverified. |
| Optional in-game account linking | Own-profile 20-minute single-use codes and `!link CODE`, host-observed identity and initial frozen identity binding; legacy form retained | Updated Web/Agent/plugin, profile popup and actual game-chat redemption/admission |
| Settings | Persistent custom roles with all existing grants selectable, Telegram configuration/polls/notifications and audit logs | Owner verified role assignment and audit logs. Revised permission selection requires owner retest; assigned-role deletion and real Telegram bot/group acceptance pending. |
| Players-page technical description | Removed | Browser presentation |
| Reprocess busy state | Prevent repeated submissions, spinner and error-state handling | Browser interaction |
| Unplayed statistics state | One accurate localized page state | Owner verified an unplayed tournament; passed. |
| Draft statistics notice | Removed from current source | Browser presentation |
| Auto-balance unrated players | Provisional average rating for balancing | Owner verified rated/unrated auto-balance; passed. |
| Dashboard | Real monthly rankings including bots, highlights and favorite weapons | Browser populated/empty/error states |
| Readiness, absence and reset | Every-map warmup, strict readiness, temporary attendance, permanent warmup withdrawal and in-place map reset | Same-process dedicated-server warmup reset smoke passed after owner's shutdown report. Owner's connected-client retest, live-play reset, attendance and transitions unverified. |
| Participation statistics | Explicit round participation and survival evidence with v15 analysis | Live absent/rejoin evidence and previously recorded reports |

All checklist implementations are committed locally in focused feature commits. Solution build, frontend strict TypeScript build, lint, Orval drift check and SourcePawn compilation passed. The full backend suite passed 200/200 against the isolated PostgreSQL test database, temporary MinIO and retained demo fixture. Actual game client, remote LAN, browser visual acceptance and real Telegram delivery are still outstanding. Existing historical captures have not been reprocessed by this work.

Visual Studio's root ClientApp TypeScript configuration now explicitly uses the same ES2022 target, ES2023/DOM libraries and strict checking as the application project. The project already runs both application and tooling TypeScript checks before the Vite production build. Root TypeScript compilation, `npm run typecheck`, frontend build, lint, 17 report tests, three statistics tests and API drift check passed. Visual Studio's live error list has not been inspected since the configuration change.

## 2026-12-20 — Remaining job: missing custom maps and Mirage naming

- [ ] Owner reports the Mirage map/version and naming used by the project are not part of the default game installation. Players may therefore lack the required map; this can apply to other maps as well. Treat this as an owner-reported compatibility/distribution requirement, not a verified inventory of stock maps.
- Ensure players can obtain/install the exact required map when it is missing, with the correct game map identifier and filename. Review Mirage's display name versus its actual installed identifier/version and apply the same missing-map handling to other affected maps. Preserve existing maps and user content; do not silently replace a different installed map version.
- Decide and verify the supported delivery path, including players joining without a locally installed Agent, before claiming automatic installation works. No installation mechanism selected or implemented in this entry.
- Recorded for later investigation and implementation under session-only reporting mode; no map inspection, download, installation or validation performed.
- Follow-up feasibility: CS:S supports native missing-file downloads from the game server (`sv_allowdownload 1`) and faster HTTP-based downloads through `sv_downloadurl` (FastDL). Both allow players to obtain the server's map and required resources when connecting, including players without CorleonMatch Agent, provided client download settings permit it. The current Agent checks that the tournament BSP exists on the host and generates a per-tournament server configuration without explicit download settings. Evaluate direct server downloads first for LAN play and FastDL if transfer speed is inadequate. Verify a client with no copy of the exact custom map joins successfully and subsequently loads it, including during map transitions. Existing same-name map version conflicts and host-side map availability require separate handling. Source: https://help.bisecthosting.com/hc/en-us/articles/41024368340123-How-to-Set-Up-FastDL-for-a-Counter-Strike-Source-Server. No runtime configuration or map files changed, and automatic download has not been tested with the project's game build.
- Owner approved the native game-server download approach for LAN play. Implement and verify it first, with FastDL as a possible fallback if direct transfers prove inadequate.
- Implemented explicit native downloads in the Agent's generated server configuration (`sv_allowdownload 1`, empty FastDL URL). Debug solution build passed. Client download, host Mirage inventory and map-transition acceptance remain pending.
- Host inventory confirmed `de_mirage.bsp` (111,867,815 bytes, about 107 MiB), so the documented 64 MiB direct transfer ceiling is insufficient. Added an Agent-owned, LAN-address-bound FastDL endpoint automatically for tournaments with a selected BSP above 64 MiB; only exact selected map filenames are served. Direct native transfers use the 64 MiB setting for smaller maps. The HTTP regression passed for a large fixture, including HEAD, ranged GET and unrelated-file rejection. Debug solution and 106 focused tests passed. Actual CS:S client download across the LAN and Windows firewall reachability remain unverified. Reference: https://sourhost.net/en/docs/fastdl/downloads-table/
- [x] Owner's live test stopped before server startup with `Tournament operation: Missing tournament map: de_mirage`. The Agent refused to create the server, so the client download path could not be exercised. Investigate host-side map availability and identifier/path resolution in the Agent's selected installation, including the mismatch with the earlier inventory observation. The host cause was confirmed and corrected below. Client download acceptance remains open.
- Confirmed the selected host installation `D:\Counter-Strike Source` contained no Mirage BSP. The matching original `de_mirage_csgo_new.bsp` (111,867,815 bytes) and NAV were present in the separate local `D:\Counter Strike Source v.34` installation. Restored byte-identical copies as the existing catalog identifier `de_mirage.bsp` and `de_mirage.nav` in the selected host installation without overwriting existing files; preserved the map attribution. Verified hashes and launched a real dedicated server on `de_mirage`. FastDL HTTP HEAD reported the exact expected BSP length. The Agent's missing-map message now identifies the host path and explains the host-side prerequisite. Client download across the LAN remains pending; use a separate game installation/computer missing the map while keeping the host copy installed.

## 2026-12-20 — Agreed optional in-game account linking without player Agent installation

The original MOTD design in this entry was superseded by profile-issued codes on 2026-12-21. Live admission worked after an Agent-assisted relink on 2026-12-22. End-to-end profile code redemption remains unverified and is in Phase 2.

- [x] Selected tournament participants can view the server IP:port in their authenticated Web panel and connect from the game console. Add an optional admission flow for players without a linked game identity or a locally installed Agent; preserve existing linked-player and Agent flows.
- The connecting unlinked player initially remains a spectator. An in-game panel requests their CorleonMatch username and password. Submit those credentials together with the game identity observed by the trusted server integration to the backend; the backend verifies credentials, account eligibility and membership in the tournament before linking the identity and admitting the player to the assigned team. Do not treat the game identity or a password alone as the account selector.
- Cancel leaves the user spectating; invalid credentials or ineligible membership must not grant playing access. Keep the interaction simple: owner does not require password masking or a one-time linking-code alternative. Credentials must not be persisted or logged. Linking must respect identity ownership and occupied roster slots; use a scoped admission operation compatible with the existing restriction on relinking during ongoing tournaments.
- Server-host integration remains necessary; this removes the Agent installation requirement for the joining player, not the host. Coordinate the optional path with existing roster admission without changing the other established flows.
- Status: feasibility reviewed from current code and SourceMod APIs; implementation, actual in-game panel behavior and end-to-end acceptance remain pending. Recorded only under session-only reporting mode; no code or runtime changes.
- Implemented the Web console connection command for eligible participants, a host-generated short-lived hashed admission ticket and an in-game MOTD login form during Prepared/Warmup. The backend checks the host's ownership, observed game ID, account password with Identity lockout, active roster eligibility, role grants and unique identity linkage. Credentials go directly to the Web form; the Agent/plugin carry only the observed game ID and scoped link ticket. Cancel remains spectator; `!link` reopens the panel. Match roster creation now reads the existing LAN-game identity provider, and first linkage fills only unassigned identity fields in the current and future map snapshots. Completed maps and logical team assignments are preserved. Solution build, SourcePawn compile, PostgreSQL regression (including wrong credentials, outsider, consumed ticket, prior-map preservation and live-phase rejection), frontend type check/build/lint and Orval generation/check passed. Local HTTP form validation confirmed antiforgery rejection, invalid ticket, cancel and anonymous ticket-creation rejection. Actual CS:S embedded Web panel and roster admission are pending live verification; remote clients must reach the trusted HTTPS origin configured by the host Agent.

## 2026-12-20 — Remaining job: finish the settings page fully

- [ ] Owner requests full completion of the settings page. Record as remaining work for later review and implementation; specific unfinished controls, expected behavior and acceptance details have not yet been enumerated. Preserve the approved layout and existing configuration/data; do not infer new settings or speculative features from this request.
- Owner confirmed that all three existing settings tabs are in scope: roles and permissions, Telegram integration, and audit logs. The controls must be fully functional.
- Owner confirmed administrative permissions remain reserved for Administrator. Custom roles should control only the supported non-administrative permissions.
- Implemented persistent custom-role creation, editing, deletion and assignment with real member counts and audit events. System roles are protected, assigned roles must be reassigned before deletion, and administrative grants (including tournament creation and cross-owner management) are reserved for Administrator. Effective grants are resolved from stored memberships and enforced by tournament, player, reports and Agent use cases; navigation and account forms use the same permission catalog. Full backend suite (198 tests, including role persistence and denial of restricted operations), frontend strict type checking, build, lint and Orval contract checks passed. Live browser verification remains pending.
- Owner confirmed Telegram polls must synchronize readiness for verified linked accounts. Implemented persistent Telegram bot token protection, chat/topic, proxy, enablement and individual notification settings, with administrator-only reads/writes, safe audit events, and explicit test connection and test message actions. PostgreSQL migration and focused account/settings test passed with an offline test token, including absence of plaintext in stored values, audit and test logs. Frontend type check/build, lint and API contract checks passed. Telegram account verification, poll processing and automatic announcements/results/highlights still require implementation; actual Bot API calls require the owner's configured Telegram bot.
- Implemented Telegram profile linking via a private bot start URL with a single-use hashed ten-minute ticket, self-unlinking, and authenticated Telegram account mapping. Telegram update receiver processes non-anonymous poll votes through the same permission, capacity, version, roster and audit rules as panel participation; unlinked voters and replayed updates cannot change readiness. Tournament announcements, polls, completed-map scores and eligible published awards use destination-specific persisted message references, including poll closure and announcement updates. PostgreSQL migrations, full backend suite (199 tests including an offline Bot API simulation of linking, polls, withdrawal, duplicate-update rejection, completion notifications and awards), solution build, frontend build/type check, lint and Orval contract checks passed. Actual Telegram calls, proxy connectivity and live group behavior remain unverified until bot credentials are configured. The Web application uses long polling and the bot must be dedicated to this integration rather than another webhook/poller.
- Implemented the Audit Logs tab against persisted audit records, with server-side paging, search, resource/action/date filters, and ordering. Player account changes and tournament creation, updates, participation changes, start, completion and cancellation/abort/archive actions write safe records. Passwords and credentials are excluded. All 198 backend tests passed against the isolated PostgreSQL test database, temporary MinIO and retained demo fixture. Frontend build and lint passed. Live browser verification remains pending.
- Session-only reporting mode applies: no investigation, implementation or validation performed in this update.

### Owner acceptance feedback and revised permission policy

- [x] Custom role creation/editing: the owner cannot select some existing permissions. Every existing permission, including administrative permissions, must be available for assignment to custom roles. This supersedes the earlier Administrator-only permission reservation. Permission grants must work through the actual authorized backend operations and their corresponding UI controls. Implemented as described below, with the owner retest pending.
- [x] Assign a custom role to a player: owner reports this works.
- [x] Administrative permission assignment: the owner reports the same restriction on selection and requires unrestricted permission selection for custom roles. This is part of the role-policy correction above.
- [ ] Delete a role with assigned players: no test outcome reported yet.
- [x] Perform administrative actions: owner confirms the audit logs are visible and working.
- Owner requested recording these findings before discussing the remaining tests. No application changes were made in this update.
- Correction implemented after owner request: custom roles can select and persist all existing permissions, including administrative grants. Existing account, role, Telegram, audit, tournament and Agent operations now authorize against the actual stored permission rather than the Administrator role name. System role protection, assigned-role deletion protection and active-run ownership remain intact. Role-management tabs and action controls follow the relevant grants. The isolated PostgreSQL suite passed 200/200, including a custom role with all grants invoking role, account and audit operations without Administrator role membership; the restricted-role denial checks still pass. Frontend type checking, build, lint and Orval contract checks passed; owner retest pending.

## 2026-12-20 — Requested UI-copy removal: players-page evidence description

- [x] Remove the players-page description reported by the owner: "Draft evidence reports, ordered by kills. Each match is one completed map. Periods use original evidence receipt dates; gameplay timestamps are unavailable. Side filters require per-round evidence. Unknown metrics remain blank." This is another instance of disallowed internal reporting detail in routine UI copy; do not replace it with another technical disclaimer. Preserve the player count and page functionality.
- Source screenshot: `C:/Users/sinac/AppData/Local/Temp/codex-clipboard-3ec4e33e-bcee-4ccb-b18f-7b53b1b5cbbe.png`. Record matching English/Persian removal for later implementation under session-only reporting mode; no investigation, UI changes or validation performed.
- Removed the remaining players-page description and both locale keys. Player count and management controls remain available. Frontend build and lint passed; browser acceptance pending.

## 2026-12-20 — Requested reprocess button busy behavior

- [x] After clicking "Reprocess tournament", show an animated spinner in the button and prevent another trigger while reprocessing is in progress. Do not add extra visible text; retain the existing label. Ensure the busy/disabled state follows the actual operation and clears appropriately on completion or failure.
- Source screenshot: `C:/Users/sinac/AppData/Local/Temp/codex-clipboard-39688cd8-9117-4c11-8af1-2ebb424cd022.png`. Recorded for later implementation under session-only reporting mode; no investigation, UI changes or validation performed.
- Existing source already animates the button icon and disables repeat requests during mutation and Pending/Processing analysis. Also disabled the action when the result query fails, because the current processing state is unavailable. Build and lint passed; browser interaction pending.

## 2026-12-20 — Requested tournament statistics page state when no analysis exists

- [x] Owner created an unplayed tournament and observed repeated "Pending analysis" messages across awards, player performance, team comparison, map charts and weapon performance. This incorrectly suggests analysis is pending even though the tournament has not been played.
- When the tournament has no report/analysis, replace the statistics panels with one page-level state explaining the actual reason in a few words, derived from tournament/report state. Distinguish an unplayed tournament from an analysis genuinely queued/running, missing match evidence or a failed analysis. Show a loading indicator only when loading/processing is actually occurring; keep the explanation concise and user-facing.
- Apply English/Persian localization and preserve the populated report layout when analysis exists. Source screenshot: `C:/Users/sinac/AppData/Local/Temp/codex-clipboard-0bc83abe-dcd8-4519-834d-e8f3bae93e0e.png` (temporary attachment; requirement recorded here independently).
- Recorded for later implementation under session-only reporting mode. No investigation, UI changes or validation performed.
- Existing source already used a single report-state card and a conditional loading animation. Corrected detection of unplayed maps so creating a frozen roster snapshot alone is insufficient to imply play; active and interrupted matches now have concise localized states. Build, lint and statistics tests passed; browser acceptance pending.
- [x] Owner confirmed the unplayed-tournament Statistics page works as expected.

## 2026-12-20 — Requested UI-copy removal: draft statistics notice

- [x] Remove the user-facing text: "Draft statistics; unavailable metrics are shown as —." Owner explicitly requests its removal. Recorded for later implementation under session-only reporting mode; no UI changes or validation performed.
- Current source review confirms the notice is absent from both translations and the statistics page. No browser verification performed.

## 2026-12-20 — Owner observation: auto-balance feels incomplete

- [x] Owner reports that auto-balance feels incomplete. Specific missing behavior, expected outcome and reproduction details have not yet been provided. Record as a follow-up for later review, not a confirmed implementation defect. No investigation, implementation or validation performed under session-only reporting mode.
- Owner approved using an average rating for players without a recorded rating as the current balancing policy. The provisional value is for team balancing only; it must not be presented or persisted as an earned career rating.
- [x] Owner confirmed auto-balance with rated and unrated players works as expected.
- Implemented estimates from rated roster members, then the rated player population, then a neutral 1.0 when no ratings exist. Auto-balance keeps the existing exact equal-size calculation and displays an estimated combined rating when needed. Frontend type check/build, lint and all 16 report tests passed, including the new fallback regression. Live Web interaction remains unverified.

## 2026-12-20 — Session-only reporting mode

- Owner accepts the dashboard-copy removal already performed. For the remainder of this chat session, record the owner's reported observations and requested follow-ups only; do not investigate, implement fixes or run validation unless the owner explicitly resumes that work. Return to the recorded items later. This is a session constraint, not a permanent engineering rule.

## 2026-12-20 — Remove internal dashboard descriptions

- Owner disallowed the technical footer describing personal draft data, evidence receipt dates and catalog firearm shares. Removed it from both the favorite-weapons and performance panels and removed its unused English/Persian translation key. Loading and connection-error messages remain conditional; no replacement disclaimer added.
- Recorded the durable rule in AGENTS.md: keep implementation/pipeline/development notes in documentation, with concise user-relevant UI help and useful loading/empty/error states.
- Frontend production build (including TypeScript checks) and lint passed; existing large-chunk warning remains. Diff whitespace check passed. Browser visual acceptance was not performed. No commit/push.

## 2026-12-20 — Remaining job: complete dashboard report bindings

- The RPT-025–031 panels are bound as recorded below. Phase 3 retains acceptance of scope, evidence coverage and populated/empty/error states.
- Current source inspection: top players still reads `player-preview-data`; monthly highlights uses hardcoded dashes; skill comparison has an empty dataset and rating/rank placeholders; recent activity has an empty list. Counts, recent matches, personal win rate, weapon shares and performance history already have bindings and must be preserved.
- Bind supported panels to existing real reporting data with clear loading/empty/error/coverage states. Confirm monthly ranking/highlight scope, ties and eligibility; define skill axes/normalization and the activity source before implementing those undefined parts. Do not invent scores or activity. Account for RPT-035's participation limitations when selecting survival/clutch/rating highlights.
- Owner confirmed that bots are eligible alongside human players in the monthly rankings.
- Source review found existing real-data bindings for ratings, highlights, comparison, and map-recorded activity. Corrected the top-player list to use the current localized month, consistently with the monthly rank and highlights. Favorite weapons now use the player's actual five highest-kill firearms from the catalog, with real shares and an empty state; the comparison chart hides its empty graph. Frontend build, lint and report tests passed. Browser acceptance and a broader activity/audit feed remain pending.
- Acceptance pending: real populated/empty/error states, English/Persian and RTL/LTR presentation, and browser visual/interaction review. This entry records remaining work only; no dashboard implementation changed.

## 2026-12-20 — Owner decision: prevent official start before player readiness

- Owner considers remaining dead after missing the warmup/start setup acceptable gameplay behavior in this case, rather than a spawn-system defect requiring repair. The owner's proposed prevention is to lock official match start until all required players have joined. Do not pursue a respawn workaround for this observation.
- Proposed start guard: require live server evidence that every required roster player is connected, assigned to the correct team and spawned before official start becomes available. A fixed warmup duration is not proof of readiness. Enforcement must also cover the authoritative start operation, rather than relying only on a disabled button. Implementation/acceptance remains pending; no start-guard code changed in this update.
- Owner confirmed mandatory warmup on every map and a strict readiness gate for official start, without an administrator override. During warmup, absent players can be managed through Web or Agent before starting the match.
- Add a Reset button beside the match start/warmup control. Owner confirmed that Reset must be available during both warmup and official play. Reset abandons the current map attempt, including its SourceTV recording and logs, and gives that map a fresh beginning. Completed map evidence must be preserved.
- Implemented confirmed Reset controls in Agent and Web, with an explicit Resetting run phase and a persisted reset checkpoint. Live play is paused before reset; the owned server is restarted on the same map with isolated logs and a fresh warmup, the abandoned demo is moved outside upload artifacts, and the original log directory is excluded from new captures. Completed scores and captures remain protected. Solution build, 41 Agent/domain tests, frontend build and lint, report tests, and generated API drift check passed. Live reset/recovery and map-transition acceptance remain pending.
- [ ] Owner reports that clicking Reset during warmup caused a complete shutdown instead of a fresh warmup on the same map. Failed live acceptance. Whether the shutdown affected only the dedicated server, the game client, or the Agent and what run/tournament state remained afterward are not yet reported. Diagnose the reset/restart and ownership recovery sequence before retesting; preserve completed maps and their evidence.
- Agent diagnostics show the old dedicated process exited, the replacement reached fresh warmup, and that replacement subsequently exited with code `-1073741510`. Cause of the later exit is unconfirmed. Replaced routine process termination with an in-place `changelevel` reload of the same map. The previous recording is closed and abandoned, the owned server's log directory and persisted configuration rotate to the new attempt, and the original process/port are reused. Existing pending reset checkpoints remain compatible. A real dedicated-server smoke test on restored Mirage confirmed the same PID and RCON port, successful log rotation, map reload, fresh warmup with zero scores and recording stopped. Solution build passed; full owner UI/connected-client and live-play reset acceptance remain pending.
- Add a button at the top of the Agent tournament view for toggling players as temporarily not playing. This is a reversible operational participation exclusion, independent of permanent tournament membership, and removes excluded players from the readiness requirement. Confirm the exclusion lifetime and re-entry behavior.
- During warmup, the administrator can permanently remove a participant from the tournament through the existing Web Participants tab. The panel does not need the Agent's temporary exclusion action. Preserve previously completed results and roster history. Confirm how a resulting uneven team lineup should be handled.
- Implemented permanent withdrawal from the Participants card for upcoming tournaments and active warmup. During warmup, the owning Agent must confirm exclusion on the actual game server before Web commits the withdrawal. The frozen per-map roster and existing results remain available, and the remaining logical team assignments are preserved. The Agent reconciles withdrawn members before subsequent official starts. Solution build, 42 Agent/domain tests, frontend build and lint, report tests, and generated API drift check passed. The new HTTP request is recorded for live acceptance.
- Distinguish gameplay acceptance from report accounting: the owner's acceptance of absent-player behavior does not establish that the false survival/clutch participation described in RPT-035 is statistically correct. That report limitation remains recorded; no retrospective correction or reprocessing is authorized by this decision alone.
- Owner clarified that workplace players may be absent at tournament start, temporarily leave for a meeting during a map, disconnect unexpectedly, or withdraw completely. Review participation for the whole tournament lifecycle, including mid-match absences and return, rather than solely the initial readiness gate. Final behavior for when exclusions take effect, when returning players may rejoin, pauses, uneven teams, and optional substitutes awaits discussion. No implementation commissioned by this clarification alone.
- Owner raised a reporting integrity concern about transferring players between Alpha and Bravo. Recommended policy for discussion: keep each participant's logical team fixed once official tournament play begins, allow absences and returns within that assigned team, preserve normal CT/T halftime side switching, and handle an uneven lineup without transferring players between logical teams. Any future substitute would occupy a slot on the same logical team with its own identity and participation evidence. Approval of uneven-team and substitute behavior remains pending.
- Owner approved fixed logical teams and authorized implementation in small, revertible commits. Agent attendance control implemented: temporary exclusions persist for the current run until explicitly restored; warmup changes apply immediately and official/paused changes apply at a round boundary. Uneven teams can start provided both retain a playing member and all required members are ready. No cross-team transfers or substitute identity rewriting. Live game and Agent UI acceptance remain pending; permanent Web withdrawal and map reset are separate remaining work.

## 2026-12-20 — RPT-035: missed spawns affect tournament 03 participation statistics

- Owner asked whether the previously reported dead-spawn behavior affected statistics. Read-only inspection of the original tournament 03 journals confirms Inferno has no human-owned events, positions, attacks or spawn events in official rounds 1–4. The human is assigned a team during Restarting but first spawns during Live round 5 at the side switch, matching the owner's account. Dust II has human activity in all eight rounds.
- Saved Inferno report nevertheless assigns the human eight rounds and seven rounds survived, with five kills, one death, two assists, 539 effective damage and rating 1.2933095238095238. With activity only in rounds 5–8, the report incorrectly credits survival in the four unplayed rounds. Round-based rates also include those four rounds: reported ADR is 539/8 = 67.375, versus 539/4 = 134.75 over the four active rounds. The intended participation/denominator policy must be made explicit before correcting ratings and aggregates.
- Raw combat, shot/hit and purchase observations remain real; this finding concerns participation interpretation and derived metrics, not invented combat events. The saved report also assigns the human two lost clutch attempts in unplayed rounds 1 (1v2) and 4 (1v3). These are false participation-derived attempts. Roster-based alive initialization can distort other players' clutch detection and related team metrics as well; full impact is not yet quantified.
- Status: confirmed report interpretation defect, not merely an unconfirmed gameplay observation. Earlier audit passes reconciled the implemented roster-based policy and cannot establish actual human participation correctness. Qualify confidence in tournament 03 Inferno's survival/rating and derived career/team aggregates accordingly. No correction, reprocessing, game start or crash investigation performed in this check.
- Owner agreed that rounds in which an individual did not participate should not count toward individual statistics and observed that the latest night's test appeared to exclude them naturally. Verify this against the current analysis policy and raw evidence before making changes; the earlier saved-report discrepancy remains recorded. Historical reprocessing has not been separately authorized.
- Source implementation: plugin 1.3.8 records complete per-round played/survived evidence for every frozen roster identity; analysis v15 uses it for eligible rounds, survival, side slices and purchase denominators. Verified zero-round absences are excluded from map counts and awards. Missing declared evidence fails closed and legacy captures retain their prior policy pending historical investigation. SourcePawn compilation, solution build, 103 focused backend/Agent tests, 17 report tests, frontend build and lint passed. Live evidence and reconnect/return behavior have not been verified.

## 2026-12-20 — RPT-034 corrected and affected saved reports validated

- Added the CS:S purchase alias `fn57` to the secondary category in `SourceFirearmEvidence.PurchaseCategory`. Kept the change local to purchase classification. Analysis policy is v14, preserving the existing v13 work and distinguishing corrected revisions. Added three focused cases for `fn57`, `fiveseven` and prefixed `weapon_fn57` in the existing evidence-reconciliation tests.
- Initial Debug solution build was blocked by the running Web process locking its DLLs (MSB3021/MSB3027). Following the owner's rerun authorization, used the installed Aspire CLI to stop/start this AppHost with its existing volumes. Final `dotnet build CorleonMatch.sln --no-restore` passed with zero warnings/errors; all 19 `SourceFirearmEvidenceTests` passed. No desktop automation was performed after the owner declined it; CLI resource management made dashboard sign-in unnecessary.
- Reprocessed only the two affected maps through the authenticated/antiforgery-protected retry API with saved request IDs. Both succeeded under v14: tournament 02 Mirage revision `040c3092-e395-4f58-b2da-266d73afe661`; tournament 03 Dust II revision `5b85eded-8b15-42e2-84fe-046d92d16b4d`. API revision lists retain both originals and corrections.
- Before/after comparison confirms exactly two purchase category changes: Clemenza, Mirage round 2, $750; Tessio, Dust II round 4, $750, each from other to secondary. Only analysis revision/policy metadata otherwise changes; player statistics, scores, accuracy, spending, locations and unaffected maps remain identical. History still contains six unique map rows. Aggregate spending remains $920,900; secondary gains $1,500 and other loses $1,500.
- Re-ran the independent six-map journal audit: all player-round categories now match the original journals, with no remaining category discrepancies. Opening/trade/defuse/friendly-fire, weapon/side and purchase total checks pass. Current frontend cross-report checks pass for six maps, 60 player-map rows, 480 player-rounds and 36 teammate pairs. English/Persian rendering of both affected tournament reports and historical profile tabs passes (four selected checks).
- Evidence: `artifacts/fresh-validation-20261219/category-v14/` contains saved request IDs, before/after API snapshots, revision lists, journal/cross-report/before-after audit JSON and rendering outputs. The first strict comparison flagged the expected coverage-policy metadata update; after explicitly verifying only v13-to-v14 policy metadata was changed, the final comparison passes with zero unexpected changes.
- RPT-034 is resolved in source and saved/API reports. Browser interaction/visual acceptance was not performed. Crash investigation remains paused: no game server launch, shutdown experiment or native plugin change for this correction. No commit/push; unrelated existing edits preserved.

## 2026-12-20 — Six-map campaign evidence and report audit

- Current authenticated API reads confirm all six map analyses succeeded under policy v13. Tournament 01's result is unchanged from its prior independently audited v13 snapshot, so its completed checks were reused. History contains exactly six distinct map-match rows, matches the tournament results exactly, and has no remaining page; earlier revisions are not counted again. The saved monitor confirms all three tournaments Completed.
- Exported tournaments 02/03's original objects read-only into the ignored campaign audit folder. Registered byte lengths/SHA-256 and manifest-listed artifacts verified; independently extracted the four demos. Original captures, database state, game installation and running services were not changed.
- Independent demo/native core reconciliation passes for tournaments 02/03: eight official rounds per map, frozen identities/teams, ordered deaths, kills/headshots, effective damage/assists, survival/streaks/clutch wins, plants, side/pistol totals, rational rating/MVP and weapon shares. Enemy deaths: Mirage 57, Nuke 57, tournament 03 Inferno 53, Dust II 56. Original journal checks also match firearm discharges/hits, per-weapon/per-side accuracy, flash throws, purchase debits and spatial cells for all ten players on each map, with no purchase/spatial coverage gaps.
- Telemetry totals (shots/hits; spending; spatial observations): tournament 02 Mirage 580/194; $160,400; 4,855, Nuke 845/254; $163,400; 3,845. Tournament 03 Inferno 626/196; $143,950; 4,367, Dust II 592/210; $150,000; 3,943. Combined six-map spending is $920,900 across 480 player-rounds and 60 player-map rows, involving 11 distinct participants across the rotating rosters.
- Additional independent journal checks pass for all six maps: opening kills/deaths, five-second trade kills using the demo clock, effective friendly fire, defuses, weapon/headshot and side totals, every player-round's spending/side/winner. Two purchase category discrepancies are recorded as RPT-034 below; accurate spending totals do not establish correct categories.
- Actual frontend report functions pass current six-map fixture checks for history deduplication, career inputs/rational rating, profile spending, cups, map/weapon totals, tournament/map/side filters in both languages, economy totals/coverage, all 36 observed teammate pairs and their wins/KD, and dashboard scores/actual owner team. English/Persian tournament statistics rendering and historical profile-tab rendering pass for all three reports (six selected rendering checks). An initial research harness import-resolution failure was corrected in the harness; the final check passes. This was not an application defect.
- Reproducible supplemental auditors: `research/campaign-report-audit.mjs` and `research/campaign-journal-audit.py`. Saved exports, API snapshots, core/telemetry/journal/cross-report audit JSON and rendering outputs: `artifacts/fresh-validation-20261219/campaign-audit/`. Category audit status is DISCREPANCIES, not a blanket pass.
- Limits: browser interaction/visual acceptance was not performed. The owner's pre-side-switch dead-spawn observation remains unexplained; reconciliation of the existing roster-based survival/clutch policy is not proof of correct actual spawn/participation behavior. Native shutdown/map-transition crash acceptance was not rerun and remains open. Missing/unsupported event scenarios and small samples do not establish universal report correctness. No application fix, reprocessing, game start, commit or push.

### RPT-034 — Five-SeveN buy alias classified as other

- Confirmed reporting discrepancy: the raw purchase alias `fn57` is not recognized as a secondary weapon by `SourceFirearmEvidence.PurchaseCategory` / `SourceCombatBreakdown.NormalizeWeapon`. The saved category is `other`; the actual Five-SeveN purchase belongs to `secondary`.
- Affected retained observations: tournament 02 Mirage, Clemenza, round 2, $750; tournament 03 Dust II, Tessio, round 4, $750. Aggregate secondary spending is understated by $1,500 and other spending overstated by $1,500. Total spending, buy bands and winners still reconcile. All other audited player-round categories match the journals.
- Status: resolved by the subsequent v14 correction and saved/API acceptance recorded above. Original finding and revisions/captures are preserved.

## 2026-12-20 — Owner completed all three validation tournaments

- Owner reports all three Report Validation tournaments are complete, with no visible crash or other visible bug except the previously reported dead-spawn behavior before the side switch. The owner now suspects that behavior was not a bug; its cause and whether it was expected remain unconfirmed. Treat it as an observation pending clarification rather than a confirmed defect.
- Verification: owner-reported gameplay outcome only. No new API/report audit, native exit-code inspection or crash-log check performed. This does not establish that the previously reproduced native shutdown defect is fixed.

## 2026-12-20 — Owner observation: repeated dead spawn in tournament 03

- Open, owner-reported gameplay defect in Report Validation 03: the human player entered official play dead and was dead again after the next round began. The owner suspects starting official play without being present in warmup may be related; this is an unconfirmed hypothesis, not an established cause.
- Owner follow-up: the current map appears unplayable for the human player because of this repeated dead-spawn state. Whether the other map in the tournament is playable remains unknown; do not record either map as successfully played by the owner without further evidence.
- Subsequent owner observation: the human player could play after the side switch on the affected map. This updates the earlier apparent whole-map blockage: dead-spawn symptoms were reported before the side switch, with play becoming possible afterward. Cause and other-map behavior remain unverified.
- Verification: recorded from the owner's observation only; no runtime reproduction, log inspection or correction performed. Relationship to the native shutdown crash is unestablished. Preserve tournament data and captures for later investigation.

## 2026-12-20 — Resumable isolated shutdown investigation

- Step 1, recovery: owner authorized isolated crash debugging and requested a durable record of every step. Recovered the interrupted chat and existing results beneath `artifacts/shutdown-isolation-20261220/`; no dedicated server was running. Existing source edits are preserved. Tournament 02/03 remain paused; no commit/push.
- Step 2, recovered evidence: full plugin startup/quit and a minimal purchase-observer plugin reproduced `0xc0000005`; no Corleon plugin and minimal SourceMod controls exited zero. Disabling SourceTV did not help. Removing the purchase observer exited zero, but loses spending evidence and is not an accepted production fix. Previous cleanup variants still failed. Stock extensions loaded SDKHooks then DHooks reproduced the separate `0xc0000374` shutdown failure without Corleon code.
- Step 3, rejected apparent success: `single-default-loader` exited zero because `meta` and `sm` were unknown commands: SourceMod was absent. It is not a successful plugin test. The explicit 64-bit loader did load the plugin and reproduced the fault.
- Next action: reproduce using a freshly compiled, unchanged production plugin; compare supported extension load order in the copied loopback-only server. Save commands, plugin identity, configuration, exit code and timestamps for each test. A clean process exit is insufficient unless SourceMod and the expected plugin were actually loaded. No native binary patches or changes to original tournament evidence.
- Step 4: unchanged production source compiled with SourcePawn 1.12.0.7264 without diagnostics. Both normal startup/quit and DHooks autoload reproduced `0xc0000005`. The first two new runtime checks incorrectly expected `CM_STATUS`; actual logs show valid `CM_STATE` responses and the Operations plugin loaded. Corrected the harness; neither run was a clean exit regardless.
- Step 5: rejected the stock reverse-order comparison as a valid single-variable test: the final extension list contains two SDK Hooks instances after explicit filename loading. Its `0xc0000374` exit does not establish a safe/unsafe order for a normal single-instance installation. Do not copy that explicit-load sequence into production.
- Step 6, next experiment: test an unmodified official SourceMod package in the copied server after backing up its existing SourceMod tree. Vendor stable is 1.12.7267 (listed changes since 7264 are unrelated gamedata); vendor development is 1.13.7520 and includes a DHooks teardown correction. This is a compatibility experiment, not evidence that the upstream change fixes this crash. Sources: https://www.sourcemod.net/downloads.php?branch=stable and https://www.sourcemod.net/downloads.php?branch=dev . Original game installation remains unchanged.
- Step 7: downloaded official Windows 1.13.7520 archive (SHA-256 `45DBEAF6D077E1BA3D093F6582D1E2C142A5367FC4B2A0100A51587F1C224D6F`). Copied the lab's original SourceMod tree to `artifacts/shutdown-isolation-20261220/backup-sourcemod-1.12.7264/`, then overlaid the vendor package in the lab only. Unchanged production plugin loaded and answered `CM_STATE`; shutdown still failed, now with `0xc0000374`. Upgrade alone is not a verified fix. Next: compare vendor package without Corleon, then reduce to the saved minimal plugin before choosing any source correction.

## 2026-12-19 — Authorized runtime resume and saved v13 acceptance

- Owner deferred their other changes and explicitly authorized running the project to continue tournaments 02/03, superseding the preceding no-start hold. Confirmed no active tournament/game server, stopped only Web through Aspire, built its actual Debug configuration with zero warnings/errors, and started Web through Aspire. Existing AppHost, Agent and infrastructure remained running; both remaining tournaments report Ready with Start Warmup enabled. Frontend responds HTTP 200 and passive monitoring remains active.
- Reprocessed tournament 01 through the supported authenticated/antiforgery-protected endpoint with a new saved request ID in `artifacts/fresh-validation-20261219/first-v13-request-id.txt`. Both new v13 revisions succeeded: Dust II `999e1919-ffe8-4f61-a2e2-9a608942b652`; Inferno `e2ae8679-100b-4b58-bb51-1be99686ed32`. Earlier v5/v12 revisions and original captures are retained. Historical API still contains exactly two maps.
- Saved API player statistics exactly match the offline corrected replay. Independent original-journal and demo/native core checks pass: Dust II $150,650/3,362 spatial observations and Inferno $152,500/4,550, with all ten players covered on both maps and unchanged verified combat/accuracy/ratings. RPT-033 saved/API acceptance is now complete. Browser visual acceptance remains unperformed. Live audit outputs are `first-live-v13-telemetry-audit.json` and `first-live-v13-core-audit.json` under the ignored campaign folder.
- Native shutdown defect remains unresolved; no claim that reloading Web fixed SourceMod. No remaining tournament or official game was automatically started. No commit/push.

## 2026-12-19 — RPT-033 source correction and offline verification

- Owner requested addressing the first tournament's problems before the next two, then explicitly instructed not to start the project because further owner changes are forthcoming. No Web, Aspire, Agent or game server was started/restarted in this corrective batch. Existing process IDs were retained. No live reprocessing or normal database/object-storage writes were performed.
- Corrected `SourceServerCombatDecoder` to detach a completed non-live warmup round when Live begins. Its unscored ended state otherwise blocks collection into the pre-native-start buffer. Official freeze observations now enter that buffer; native combat boundaries, identity/side/round corroboration, incomplete-evidence rejection and warmup exclusion remain enforced. Analysis policy is v13 so later authorized reprocessing creates distinct revisions.
- Added two ended-warmup regression cases to the existing firearm/activity tests, covering spending and positions plus excluded warmup spending/positions. Both failed before the correction and passed afterward; all 164 backend tests that do not require external infrastructure passed. Independent offline extraction of the retained first tournament through the corrected production analyzer recovered Inferno's $152,500 spending and 4,550 spatial observations for all ten players. Dust II retained $150,650 and 3,362. All previous per-player combat, firearm accuracy, ratings and other advanced results are unchanged; Dust II's complete extracted player statistics are unchanged.
- The offline replay used a read-only database transaction for existing metadata and an output adapter that writes analysis JSON only beneath ignored `artifacts/fresh-validation-20261219/offline-v13/`. It opened no HTTP host and published no revision/object. Independent raw-journal and demo/native core checks passed against the offline projection, with zero remaining spending/spatial coverage gaps. These files are verification artifacts, not saved API responses or live published reports. Live data remains on the two v12 and two preserved v5 revisions until the owner allows reload/reprocessing.
- Documented matching Debug build/launch commands in README. The stale-build problem came from the bundled CLI resource configuration, not failed statistics calculations; no custom startup guard or new diagnostic endpoint was introduced.
- Release solution build passed with zero warnings/errors; final diff whitespace check passed. The full database/infrastructure suite and live/browser acceptance were not rerun in this no-start batch.
- Read-only inspection of existing crash dump `srcds_win64.exe.23908.dmp` confirms SourceMod's `sourcemod.2.css.dll+0x173f1` instruction `mov rbx, [rax+8]` reading address 8 with RAX zero during shutdown. Stack memory contains SourceMod/SourceMod logic candidates but is not a symbolic unwind. The matching vendor PDB request returned HTTP 403. No symbolic root cause, safe native correction or clean-shutdown acceptance is established. Further isolated reproduction is deferred under the owner's no-start instruction; no guessed teardown patch or third-party binary replacement was made.
- Remaining after owner changes: rebuild the configuration actually launched, reload Web when authorized, reprocess Report Validation 01 with a new request ID under v13, check saved/API/browser coverage, and perform isolated native-shutdown investigation before claiming that defect fixed. The two remaining campaign tournaments and all original evidence remain intact. No commit/push.

## 2026-12-19 — Report Validation 01 completed; first independent audit

- Owner completed tournament `43967ddd-162d-4e9c-80d0-d88bb11d20b2`, run `bf4b7fee-2d73-4754-895e-2d05db371d14`: Dust II 4–4, Inferno 2–6, overall Bravo win. Owner accepts the harder mixed-difficulty bots and wants their genuine performances retained. No difficulty or outcome changes were made.
- Preparation defect found: the Release AppHost launch used existing Debug Web dependencies, so the first two analyses ran older policy v5 despite the current Release build being v12. Earlier Ready/extractor checks did not verify the loaded analysis policy. Preserved original v5 API snapshots/revisions. With no active tournament, stopped only Web using Aspire's resource command, built the actual Debug Web dependency chain (zero warnings/errors), and started Web through Aspire again. Agent/infrastructure remained running. The supported authenticated reprocess endpoint queued two new revisions with saved request ID `b9abda8e-c0b4-41cd-9de7-66b51ec5d9a6`; both succeeded under v12. Dust II revision `4a295d59-2880-480a-88fb-27cc8d657fec`; Inferno `8e8f3cb5-745d-4595-ad57-50272b5e1282`. No game replay, evidence replacement or old-revision overwrite.
- Downloaded all ten registered artifacts from MinIO and matched their bytes and SHA-256 values with database metadata and manifest-listed artifacts. Independent pinned native extraction completed for both original demos. Source journal sequences are continuous (Dust II 8,523 rows; Inferno 8,095), with matching begin/end session and completion counts. Roster receipts include the intended difficulty values for all nine bots and human -1 on both maps; these are requested settings, not measured engine skill.
- Independent demo-event/native-log audit passed for all ten players: 8 official rounds per map, frozen identities/teams, 63/53 enemy kills and deaths, 6,657/5,800 effective enemy HP, assists, survival, clutches, streaks, plants, side/pistol totals, weapon kills/headshots/shares and rational Corleon Rating v1/MVP. The legacy reconciliation script contained fixture-specific assumptions about post-match flashes and unavailable accuracy; adapted its campaign copy to check observed utility tick windows and independently include environmental health deltas, and audited accuracy separately. No production calculation was used as the independent expected core totals.
- Independent CMCAP checks matched every player's firearm shots/hits and per-weapon/per-side breakdowns: Dust II 652/205 and Inferno 574/238. Dust II's $150,650 spending and 3,362 spatial observations (movement plus enemy kill/death locations) agree with saved reports, including observed zeroes and one official flash throw. Inferno's raw journal contains $152,500 spending and 4,550 spatial observations, but published values for both capabilities are unavailable for all ten players: see RPT-033 below. No missing value was silently replaced with zero.
- Owner's independently reconciled tournament totals: 10 kills, 10 deaths, 5 assists, 6 headshots, 1,199 effective enemy HP (74.9375 ADR), 6 rounds survived, one won 1v1 clutch, 3-kill longest streak, 2 HE damage, 59 enemy-hit firearm discharges / 164 total (35.9756%), rating 1.0795119047619048. Vito is MVP; Michael and Vito share 20 kills. These are sample-specific results, not a population skill certification.
- Actual-source component rendering against these v12 tournament and historical fixtures passed four cases, including English/Persian statistics and career/profile tabs; three unrelated controlled-fixture cases were skipped. Browser interaction/visual acceptance was not performed. Reprocessing leaves exactly two historical map rows, not four. The monitor continues recording all three tournaments; Report Validation 02's live operations endpoint is Ready.
- Native shutdown access violation recurred after successful capture finalization: Windows Application Error records `srcds_win64.exe` / `sourcemod.2.css.dll` / `0xc0000005`. Both maps' evidence and reports survived. This remains the previously recorded native defect, not a newly resolved issue.
- Audit artifacts: ignored `artifacts/fresh-validation-20261219/first-evidence/`, `first-core-audit.json`, `first-telemetry-audit.json`, v5/v12 API snapshots and rendering output. No report-reliability verdict is generalized beyond the capabilities checked in this tournament. No application fix for RPT-033, commit or push was made during this audit.

### RPT-033 — Valid first-round freeze observations omitted from Inferno reporting coverage

- Corrected in source, independently verified offline and accepted through saved v13 API revisions after the authorized runtime resume; browser visual acceptance remains pending. Originally reproduced on Report Validation 01: the complete Inferno journal advertises purchase/spatial capability at both boundaries. Official round 1 contains 50 position observations and one purchase observation (first omitted sequence 33) that were absent from both `SourceServerCombatDecoder.Round.CaptureSequences` and `CaptureSequencesBeforeNativeStart`. Other rounds had no such omissions. Player identity, side and official-round fields validate for the raw observations.
- `SourceFirearmEvidence.ReadPlayerActivity` requires those structured observations to appear in native round windows, so it rejects the entire map's spending and spatial coverage. Accuracy and combat remain complete because their observation windows reconcile. Raw data is retained and independently reconstructable; this is a report completeness defect, not evidence that the game must be replayed.
- Investigate native warmup/end-to-official freeze state handling, including `_current` being an ended warmup round when Live begins. Preserve strict identity/side/round and native corroboration requirements. A correction must recover the retained observations as a new analysis revision and retain genuine unavailable behavior for invalid/missing evidence. Continue observing subsequent campaign runs; no pipeline correction was implemented in this audit.

## 2026-12-19 — Fresh three-tournament report validation campaign

- Owner explicitly authorized clearing tournament/report data and preparing three new tournaments with the owner as the only human, then monitoring/report validation before returning to other work. Owner chose eight rounds per map (four per half). Other feature/release work is deferred during this campaign.
- Cleared the active development database's tournament/run/team/participation/map/match/capture/artifact/analysis/round/player-result/statistics-snapshot and Telegram-tournament-message tables in one transaction. Eight old tournaments and 39 successful revisions were present before reset. Archived and removed all 115 objects in the dedicated demo bucket, verifying archived byte lengths and available SHA-256 metadata first. The bucket is empty. No Identity/player/configuration table was reset: fingerprints of 12 preserved tables matched across the reset; one human account, ten bots and the existing linked game identity remain.
- Rollback database dump, original objects/index and old Agent snapshots/operations/capture files are retained outside active storage under ignored `artifacts/fresh-validation-20261219/`. Also archived 27 obsolete game configuration files and 42 old tournament demo/log files or directories. No active run or analysis existed. Historical API returned zero matches after creation; no new run, capture, revision or player result exists yet.
- Created through the authenticated/antiforgery-protected tournament API; each has ten ready participants, the owner as host, two installed maps, 8 rounds/4-round halftime, 120-second rounds, 30-second buy time, 5-second freeze, 35-second bomb time, $800 start money, official friendly fire, recordings, per-map deathmatch warmup with pistols, and explicit official start. Team compositions rotate and all ten seeded bots participate across the campaign. Do not infer balanced outcomes from tier assignments.

| Tournament | ID | Maps | Owner team |
| --- | --- | --- | --- |
| Report Validation 01 | 43967ddd-162d-4e9c-80d0-d88bb11d20b2 | Dust II, Inferno | Alpha |
| Report Validation 02 | ad55def4-2ffd-46ff-9710-083f5780108d | Mirage, Nuke | Bravo |
| Report Validation 03 | efcd8d4d-6efb-4ec5-ab8a-c9fb4079cf5d | Inferno, Dust II | Alpha |

- Started Aspire/Web/Vite against the existing volumes and launched the rebuilt Release Agent through its configured launch profile. The Agent restored sign-in, synchronized the new list, detected the saved game identity and verified local storage. All three live operations endpoints return Ready with Start Warmup enabled. Frontend returns HTTP 200. WSL worker can execute the pinned extractor, whose SHA-256 matches configured development settings. These are preparation checks, not live-match acceptance.
- Installed compiled operations plugin 1.3.7 and matching gamedata, preserving previous copies. Temporarily disabled `competitivehub.smx`, `corleon_hub.smx` and `corleon_hub_official.smx` by appending `.validation-disabled` in their original plugin directory. Restore their original filenames only after this campaign and with no running dedicated server. Original practice binaries and other game settings are preserved. No game server or official match was started during preparation.
- A separate hidden, read-only monitor is running from the ignored campaign folder. It polls the three tournaments, results, history and dashboard every ten seconds; records changed JSON with observation times/checksums; flags basic score/roster/count inconsistencies and failed analyses; stops after all six map analyses complete or twelve hours. Current heartbeat is `artifacts/fresh-validation-20261219/observations/status.json`. This recorder does not issue gameplay/reprocessing commands or certify reports. Restart it explicitly if the computer/session stops it or its time window expires.
- Validation pending: for each completed map verify manifest-listed bytes/hashes, frozen IDs/teams, official round windows and native score; independently reconcile kills/deaths/assists/effective damage, firearm discharges/hits, weapon/headshot splits, opening/trade events, survival/clutches/streaks, objectives, flash/purchase and spatial evidence as supported. Verify derived ratios/ratings/awards and the distinction between zero, unavailable and incomplete evidence. Across tournaments check no duplicate revision counting, actual Alpha/Bravo membership, career/map/weapon totals, filters, rankings/comparisons/economy/chemistry and visible page usefulness in English/Persian. Record unsupported event coverage and small-sample limitations rather than manufacturing examples. Existing unbound dashboard/settings features remain deferred and are not claimed fixed.
- No fresh report reliability conclusion exists yet. The initial monitoring baseline is Upcoming/zero completed maps/zero analyses for all three tournaments. No commit/push.

## 2026-12-19 — Stable mixed bot difficulties

- Owner requested different difficulty levels for the existing bots before the proposed fresh tournament/report validation runs. Implemented fixed ID-based presets: Vito/Michael/Clemenza Expert; Sonny/Barzini/Sollozzo Hard; Tom/Tattaglia Normal; Fredo/Tessio Easy. CS:S has four native tiers; bots share tiers. Unknown bot IDs default to Normal. Presets are source configuration, not editable account settings.
- The Agent writes the difficulty into each map's bot roster; operations plugin 1.3.7 validates it and supplies an explicit difficulty token whenever adding a missing bot. Map changes, replacement joins, names and team assignments do not randomize the assigned tier. Roster receipts include requestedDifficulty for subsequent validation; this records the requested setting, not independently measured engine skill.
- SourcePawn compilation passed without diagnostics. Release solution build passed with zero warnings/errors; diff whitespace check passed. The installed BotProfile.db contains all four difficulty categories and was preserved. Live engine acceptance remains pending the rebuilt Agent's next tournament; no Agent/game was started or restarted. Existing tournament/report data and accounts were not modified. No commit or push.

## 2026-12-19 — Career profiles bound to historical results

- The player directory and profile pages now consume the same completed-map history. Career Corleon Rating v1 is the eligible-round-weighted combination of saved v1 map ratings (equivalent to the aggregate formula); unsupported inputs remain unavailable. Profiles show actual map history and K/D/A, map rating progression, per-map performance, weapon kills/headshot percentages, direct career attributes, and supported combat, survival, clutch and HE statistics. Career comparisons use the known metrics of players visible in the same report. Map MVPs count shared top map ratings; cups count completed, non-drawn tournament wins once for a player who participated for the winning team. Historical result metadata now includes the confirmed tournament outcome.
- No Elo/rating-change or six-axis composite formula is inferred. Per-weapon accuracy, opening/trade, flash/defuse, friendly-damage and economy career measures remain unavailable where the current normalized evidence does not establish them. The history shows the actual per-map rating and the original evidence receipt date.
- Read-only replay through the historical-result handler against the existing database returned two completed maps, 20 roster rows, and all 10 bot careers rated (e.g. Tattaglia 1.43). Each player has two map history rows; both map scores resolve to a tournament draw. Release solution build, focused backend tests, frontend build/lint, historical aggregation and actual-fixture profile rendering checks passed. OpenAPI generation/check passed. No tournament data or analysis revision was modified. Live browser verification remains for the owner after restarting Aspire; no reprocessing is required.

## 2026-12-19 — Player profile navigation and account management

- Resolved the D08 navigation blocker: all shared player identities require their real player ID, tournament participants/team rows/statistics and directory/award links navigate to the corresponding profile. Profile details read the server identity and available basic historical totals; career metric definitions and further bot-specific settings remain separate work.
- Human account creation, personal editing, role/availability changes, password reset and deletion now use Identity-backed commands. Administrators manage other human accounts; players may edit their own personal details. Bots expose profile details without login-account operations. Self-deletion and deletion of players referenced by tournament history are rejected; disabling is available to administrators. Private account details are returned only to the account owner or an administrator. Connected-account linking, avatar upload and self-service password change remain unavailable in these screens until their server operations are implemented.
- Verification: Release solution build, offline OpenAPI generation/check, frontend build/lint, bilingual statistics rendering and directory/profile routing checks passed. The new Wolverine integration test passed against disposable PostgreSQL, exercising creation, privacy/authorization, update, password reset, deletion, and preservation of referenced players. The isolated test database was disposed; normal tournament evidence and accounts were untouched. Updated-Web browser acceptance remains pending the owner's restart. Existing bundle-size and offline WebRootPath warnings remain.

## 2026-12-19 — Firearm accuracy reconciliation (v7)

- Reprocessing now calculates draft accuracy from versioned CMCAP firearm-discharge sequences in reconciled official native rounds. Requires continuous capture, matching frozen identities/teams, exact native firearm-damage agreement, unique same-tick candidate association and matching bullet-impact shooters. Counts each successful discharge once across multiple impacts/victims, excludes friendly damage and non-firearms, and reports zero shots or unavailable evidence explicitly. Captures without this evidence remain unsupported; wider controlled engine/burst acceptance remains pending.
- Offline replay of tournament `086ec9df-8fb2-4089-8084-160822aa0393` recovered Mirage 383 discharges/138 enemy-hit discharges and Nuke 464/180. All ten players have verified draft counts in both maps; combined Best Accuracy is Sonny at 61.22%. No new game/Agent instrumentation required for these captures. Release solution build and 39 focused tests passed. Live reprocessing and page acceptance remain for the owner.

## 2026-12-19 — Statistics reconciliation reliability (v6)

- Tournament `086ec9df-8fb2-4089-8084-160822aa0393`: Nuke's three-HP environmental damage was present in CMCAP but absent from the native attack ledger, causing missing ADR/assists. A respawn entity update arrived eight demo ticks after round-start, causing missing survival, clutches, streaks and rating. Corrected both paths, separated death-order-based streak coverage from opening-roster coverage, and restricted damage reconciliation to official rounds.
- Registered analysis revisions now report their pending/failed state if no successful revision exists. Computed zeroes remain numeric, undefined ratios and unsupported measurements display a dash, and evidence failures retain their error status. Raw shot events still do not establish independently verified firearm accuracy.
- Offline replay used the original Nuke demo, manifest and native logs whose SHA-256 values match registered artifacts. All 10 players now have calculated damage, assists, rating, streak and survival, with 3,314 enemy HP damage, 13 assists and one won clutch. Its generated report has zero IncompleteEvidence statuses; English/Persian rendering passed. Release solution build, 29 focused backend tests, frontend build/lint, statistics tests and API drift check passed (existing frontend bundle-size and offline WebRootPath warnings). Live restart/reprocessing and browser acceptance remain for the owner. Prior captures and revisions were preserved.

## Agent tournament orchestration — done by owner decision (2026-12-19)

- [x] Agent tournament orchestration is marked done at the owner's instruction, including the recorded Agent UI, warmup flow, launch/join, admission/spectator controls, RCON/recovery, AGT-001–AGT-005, halftime/map transitions and phase highlighting.
- Keep the existing automatic end-of-map pause and capture-finalization behavior for now. Combat-only intermission and moving all players to spectators were discussed but are not adopted or implemented.
- This is an owner-directed scope closure, not new test evidence. Historical failed/unavailable checks, unverified live behavior and the unresolved native heap-corruption observation remain recorded below; none is relabeled as a passed test or a proven defect resolution. Associated orchestration follow-ups are closed rather than active work. Resume only if the owner reopens the scope.
- Reporting, evidence/capture certification and general production readiness retain their separate statuses.

## Current direction - 2026-12-18

The owner has paused implementation and experiments for clarification: all existing report families/sections are now retained, with no new reports or speculative features; next agree evidence/extraction requirements and demo versus live-server sources, resolving only definitions needed to make existing reports work; resume implementation only after clarification. Discuss Desktop Agent game orchestration afterwards as a separate agenda. Count maps and tournaments separately with explicit labels. Treat bots as ordinary players in rankings/reports; distinguish management where needed. This current instruction supersedes the earlier continuous-implementation direction. No fabricated statistics or weakened security. Detailed working register: research/report-requirements-clarification.md.

The owner subsequently authorized the specific Agent UI changes D18–D21. That implementation may proceed; broader report/capture and warmup/orchestration changes remain governed by their clarification and verification gates.

The owner subsequently authorized implementation and safe verification of AGT-001–AGT-005, the header connection fallback and chronological map-completion milestones. This supersedes the earlier record-only instruction for these items. The named map item represents map completion, explicitly confirmed in this session. Broader reporting/capture requirements and warmup hotspot design are outside this authorization.

## Business decisions and milestones

- 2026-12-18: Scheduling is informational; only one active tournament may own the server slot. Preserve the slot until confirmed stop/completion.
- 2026-12-18: Original demos and logs are retained; reprocessing creates new revisions rather than overwriting evidence.
- 2026-12-18: Native logs may supply damage when SourceTV omits hurt events. Cross-check when both sources contain observations; distinguish unknown from zero.
- 2026-12-18: Pistol rounds mean first official competitive round of each played half, regardless of equipment.
- 2026-12-18: Automatic video highlights remain deferred. Reporting implementation precedes reliability acceptance; do not stop the entire roadmap for an independent validation gap.
- 2026-12-18: Documentation consolidated into README (operation), AGENTS (engineering rules) and this record. Baseline d3b2f34 preserves the previous documents in Git.

## Regression evidence

Tournament dfcffa88-9b30-4a48-8e59-9478b1b7b93c; run c90349be-36b9-40f0-8579-2c3745cee5b6; Dust2 and Inferno, both 0:4. Both demos and six logs uploaded. Side wins verified as Bravo four CT and four T. ADR appeared after fallback; independent totals and assists remain unverified. Frontend build/lint passed; existing bundle-size warning.

## Implementation history

- 2026-12-17: Operational coordinator, server ownership, native round scores, halftime, pause/resume, recording and recovery implemented. Bounded native smoke passed; full human LAN acceptance remained pending. Decoder hardening and package upgrades completed; historical acceptance 61/61, not evidence for later changes.
- 2026-12-18: Owner-authorized fresh start retained administrator and ten bots; old tournament data cleared and inactive Agent snapshots archived. Fictional preview statistics removed. This was a one-time action, not an instruction to reset again.
- 2026-12-18: Web/Agent operations, real result bindings, dashboard summary, immutable analysis retries and upload guards implemented (d173df3). Abort polling fixed; two-map bot run completed and evidence uploaded. Development extraction configured with pinned WSL binary. Round and kill reconciliation corrected (bde59c7).
- 2026-12-18: Tournament reprocess action (7240d36), team chart selection and defect inventory (1bbaee3), damage fallback and side/pistol statistics (d3b2f34).

## Durable business and data decisions

- Use one global active run across maps; scheduling never prevents an otherwise valid start. Preserve ownership across disconnect/restart and release only after confirmed stop. Commands are not blindly replayed.
- Freeze roster identities and team assignments per match. Official rounds exclude warmup and trailing incomplete rounds. Halftime changes engine sides, not Alpha/Bravo membership.
- Keep original evidence and immutable analysis revisions; stable run/map identity, hash-verified uploads, atomic manifests and idempotent retries prevent duplicates. Scores remain available without analysis. Draft metrics must distinguish unknown from verified zero.
- Enemy kills exclude friendly/self kills; assists use effective enemy damage with the existing 40 HP threshold. Effective damage caps overkill at remaining health. Accuracy needs reliable shot association; do not infer shots from hits. Rating, clutch, streak and utility policies still require explicit definitions.
- Existing approved Web/Agent visual design is preserved; bind real data instead of inventing preview results. Historical reporting uses actual roster membership and latest eligible revisions, without double counting retries.
- Keep production extraction disabled until sandbox acceptance; never weaken isolation to make deployment pass. Preserve paired database/object-storage backups and original evidence.
- Detailed superseded designs, test evidence and previous checklists are recoverable from Git commit d3b2f34 under docs/. Consult only when needed; they are not current instructions.

## Reporting defect register

Use these stable IDs as functional backlog and verification follow-up. Implement independent items without waiting for all reliability checks. A correction can be implemented while acceptance remains pending.

## RPT-001 — ADR and assists unavailable

- [ ] Implemented in d3b2f34; independent ADR/assist verification pending.
- Affected tournament: `dfcffa88-9b30-4a48-8e59-9478b1b7b93c`, Dust2 and Inferno.
- Symptom: ADR is blank in Player performance; effective enemy damage is NULL for every player. Assist calculation is also gated by damage reconciliation.
- Evidence: latest analyses have successful round and kill reconciliation but `damageEventsReconciled=false` on both maps. Native attack logs exist and parse without errors.
- Confirmed cause on Dust2: SourceTV advertises the `player_hurt` schema but contains zero such events; `SourceDamageReconciliation` requires exact agreement with server attack logs. Inferno event inventory still needs direct verification.
- Proposed correction: use validated native server combat logs as the damage source when the demo has no damage observations; cross-check when observations exist. Implemented server-log fallback in d3b2f34. Missing or conflicting evidence must remain unavailable.
- Acceptance: test missing demo damage, conflicting evidence, overkill, friendly fire, session changes and health transitions; reprocess existing captures as new revisions; verify ADR and assists against independently calculated log totals and the web panel.

## Previously corrected defects (acceptance follow-up)

### RPT-002 — Trailing incomplete round invalidates all rounds

- [ ] Correction applied; regression test result and final acceptance still to record.
- Cause: engine opens an extra round after the configured final round; reconciler rejected the entire capture.
- Correction: allow only a trailing incomplete round after all expected completed rounds, subject to existing final score and phase validation. Exclude it from statistics.
- Evidence: reprocessed captures now report successful round and kill reconciliation; user confirmed reports appear.

### RPT-003 — Previous-map round markers invalidate next map

- [ ] Correction applied; regression test result and final acceptance still to record.
- Cause: Inferno log bundle contains four Dust2 markers from the same run; evidence decoder counted them as invalid.
- Correction: exclude valid markers for other maps in the same run while retaining current-map validation.
- Evidence: reprocessed Inferno has zero invalid evidence lines and successful round and kill reconciliation.

## Additional findings — tournament statistics highlights

### RPT-004 — Tournament MVP and rating unavailable
- [ ] Implemented on the tournament statistics page: approved Corleon Rating v1 and shared MVPs, versioned/persisted snapshots. Backend/source acceptance passed; live page restart/interaction acceptance pending.
- Evidence: tournament-result-data.ts returns rating=null; tournament-statistics-page.tsx hardcodes MVP placeholders. No agreed rating algorithm or persisted rating evidence.
- Proposed: agree on versioned rating/MVP policy, minimum coverage and ties; calculate from validated evidence, expose and bind results. Verify independently against fixtures and existing captures.

### RPT-005 — Best accuracy unavailable
- [ ] Historical discharge telemetry remains unavailable. Statistics page now explicitly shows Not recorded, No shots or Incomplete evidence as appropriate; no accuracy is fabricated. Future recording work is in docs/project-roadmap.md.
- Evidence: frontend calculates hits/shots, but current analysis leaves EligibleShots and EnemyHitShots unavailable because there is no stable shot identifier. Dust2 demo has zero weapon_fire events.
- Existing domain policy: uniquely matched enemy-hit firearm discharges divided by eligible firearm discharges. Do not equate damage events with shots or infer misses from missing data.
- Investigate server-side discharge telemetry and shot correlation; verify misses, penetration, multiple victims, shotguns, friendly fire and incomplete coverage. Existing captures may remain unavailable.

### RPT-006 — Best clutch unavailable
- [ ] Implemented revision-scoped reconstruction and statistics-page awards; source/order checks and survival requirements enforced. Live page acceptance pending.
- Evidence: highlight hardcoded to unknown; no persisted clutch metrics in MatchPlayerResult or tournament result contract.
- Proposed: agree on clutch eligibility and ranking; reconstruct alive rosters and round outcomes from validated evidence, including objective wins, disconnects and suicides. Verify against existing captures before publishing.

### RPT-007 — Longest kill streak unavailable
- [ ] Implemented same-map enemy streaks across official rounds; any death resets the streak. Ordered source validation and acceptance reconciliation passed. Live page acceptance pending.
- Evidence: highlight hardcoded to unknown; no persisted streak metric.
- Proposed: agree on reset boundaries (death, round, map), enemy kills and ties; calculate from ordered validated deaths, persist and expose. Verify existing captures.

### RPT-008 — Best utility player unavailable
- [ ] Implemented enemy effective HE-only award and totals; raw flash/smoke evidence preserved independently. Flash/smoke effectiveness remains deferred. Live page acceptance pending.
- Evidence: highlight hardcoded to unknown; no persisted utility metric. Native attack logs may support grenade damage after RPT-001; flash/smoke effectiveness is not established.
- Proposed: agree on utility scoring and coverage, distinguish damage from flash/smoke effectiveness; inspect actual captures before implementation. Never invent missing utility events.

Original audit: team comparison and weapon efficiency contained placeholders. Pistol/side wins were subsequently corrected; weapon kills/headshots now have v3 extraction and bindings. Clutches, utility damage and plants remain open; see the individual records below.

## Team comparison findings

### RPT-009 — T-side and CT-side rounds won unavailable
- [x] Corrected and visually verified: eligible side wins match the final scores across both maps.
- Implemented: count only eligible rounds with known winner and CT team; require matching total and individual team scores. Verify halftime team switch and trailing incomplete rounds in the UI.

### RPT-010 — Pistol rounds won unavailable
- [ ] Corrected; acceptance pending: first official round of each played half, derived from ordered eligible rounds and side transitions.
- Agreed policy: first official competitive round of each played half, independent of equipment. Reject ambiguous side coverage or more than one side transition per map.

### RPT-011 — Team clutches won unavailable
- [ ] Implemented verified clutch wins by frozen team with round deduplication; acceptance tournament Bravo 2, Alpha 0.

### RPT-012 — Team utility damage unavailable
- [ ] Implemented effective enemy HE HP totals with friendly/self/overkill exclusion; acceptance tournament verified zero, no utility award.

### RPT-013 — Bomb plants unavailable
- [ ] Implemented official plant records reconciled between demo and native logs; counts regardless of round outcome. Acceptance tournament Bravo 3, Alpha 0.
- Proposed: reconcile available objective evidence, attribute plants to the correct team and eligible round, exclude warmup/post-match events, and verify against existing captures. Missing objective coverage must remain unknown.

### RPT-014 — Weapon efficiency unavailable
- [ ] Statistics page upgraded to dynamic top-five Weapon Performance, kills/headshot counts/percentages and shares of all kills. All weapon records remain revision-scoped; acceptance reprocessing/source reconciliation passed.
- Evidence: tournament-statistics-page.tsx hardcodes kills and headshots to null for AK-47, M4A1, AWP, Desert Eagle and USP; progress bars are also hardcoded to zero. MatchPlayerResult exposes overall kills/headshots but no weapon breakdown.
- Existing reconciled death evidence includes weapon and headshot information; historical captures are promising for recovery without new recordings.
- Proposed: persist revision-scoped weapon aggregates from eligible reconciled enemy kills; normalize weapon identifiers, expose tournament totals and bind actual values/bars. Agree on headshot count versus percentage, bar denominator, weapon selection and ties. Preserve null for incomplete coverage and distinguish verified zero from unknown.
- Acceptance: verify per-weapon kills/headshots against original logs and demo evidence, exclude friendly/self/world and noncompetitive deaths, reconcile aggregate totals across all weapons and maps, reprocess existing captures and verify web panel.

### RPT-015 — Performance by map restricted to three players
- [ ] Corrected in UI; verification pending.
- Original behavior: selected top three by kills regardless of metric.
- Agreed behavior: Alpha/Bravo radio selection, all members of selected team, existing kills/KD/ADR controls, distinct series colors. Default Alpha. No telemetry changes.

### RPT-016 — Players catalog career statistics unavailable
- [ ] Implemented visible-history map counts, KD and win rate with nullable sorting in PlayersPage; rating remains unavailable. Live acceptance pending.
- Proposed: separate career report query, aggregate latest eligible analysis per map without counting reprocessing revisions twice, define match count/win rate and publication policy, reuse rating policy RPT-004, bind real nullable values and sorting. Verify bot and human identities, missing coverage and zero-match players.

### RPT-017 — Player actions disabled for all accounts
- [ ] Open — PlayersPage passes readOnly and self=false unconditionally to PlayerActions, including the signed-in administrator. Account mutations are not bound to the catalog.
- Proposed: audit actual account endpoints and each action; enable supported navigation independently of mutations, enforce administrator/self authorization server-side, distinguish bots from human accounts, implement missing operations rather than enabling mock mutations. Verify administrator, ordinary user, self and bot cases.

## Cross-tournament Reports module

### RPT-018 — Shared report data source and filters disconnected
- [ ] Implemented authorized paged history and bound Reports filters to real data, with latest successful revision per map and round-side slices. Live acceptance pending.
- Proposed: shared authorized report query layer with actual historical matches, roster identities, latest eligible revisions, explicit coverage/publication, date/tournament/map/side filters and live filter options. Prevent duplicate counts after reprocessing; distinguish unavailable/loading/error from verified empty and zero. Side filtering requires round-side evidence, not a single side per map.

### RPT-019 — Rankings report empty
- [ ] Implemented descriptive combat leaderboard, counts and kills; ratings and rating history remain unknown pending RPT-004. Period/side and live acceptance pending.

### RPT-020 — Player comparison report empty
- [ ] Implemented historical combat comparisons and selection; skill axes, rating and consistency remain unknown. Live acceptance pending.

### RPT-021 — Weapon analytics report empty
- [ ] Implemented catalog-firearm kills/headshots and specialists independently of missing shots; accuracy and kills per 100 shots remain unknown. Requires v3 reprocessing and acceptance.

### RPT-022 — Map analytics report empty
- Map counts, player combat and side splits are implemented. The reporting branch adds calibrated kill/death heatmaps where supported. See Phase 1 for live acceptance.

### RPT-023 — Economy report empty
- Economy uses covered player-map and round records for spending, purchase categories and spend-band win rates. Older captures can lack item categories. See the v11 evidence record and Phase 3.

### RPT-024 — Team chemistry report empty
- [ ] Implemented descriptive frozen-lineup pairs, map outcomes (including draws), sample control and nullable combat metrics. Tie/sample semantics recorded below; live acceptance pending.

## Dashboard findings

### RPT-025 — Summary metrics and trends incomplete
- Live counts, readiness and personal completed-map win rate are bound. The unsupported growth placeholder was removed. Dashboard acceptance remains open.

### RPT-026 — Favorite weapons empty
- The five slots now show actual favorite weapons from covered report data (`4c32dca`). Dashboard acceptance remains open.

### RPT-027 — Match performance history empty
- [ ] Implemented personal completed-map counts/win rate for observed days in the last 30 local calendar days using original evidence receipt dates. Gameplay timestamps and live acceptance remain pending.

### RPT-028 — Monthly top players empty
- Monthly top players use shared Corleon Rating places and the current Jalali report period. Verify boundary, eligibility and tie behavior.

### RPT-029 — Recent activity empty
- Recent activity shows the five latest dated map records visible to the user. Verify ordering and coverage. Any broader activity feed requires a scope decision.

### RPT-030 — Player skill comparison empty
- Skill comparison uses ADR, headshots, opening duel success, clutch rate and accuracy from visible results, normalized against the best covered value. Verify scope and missing evidence.

### RPT-031 — Monthly highlights empty
- Monthly highlights show most kills, best clutch and longest streak from the current report month, with tied winners and unavailable states. Verify coverage and RPT-035 implications.

Dashboard acceptance: preserve working recent matches and live counts, verify next tournament and readiness against actual state, bind shared reporting data, and distinguish verified empty/zero from missing evidence.

### RPT-032 — Recent match outcome assumes Alpha membership
- [ ] Corrected from frozen map roster, with neutral nonparticipant outcomes, draws and stable map identity; live acceptance pending.
- Proposed: derive personal outcome from actual historical roster/team and authoritative map score; show neutral outcome for nonparticipants, distinguish draws, and use stable map match identity for row keys. Verify Alpha and Bravo wins/losses and nonparticipants.

## 2026-12-18 — Historical reports and combat breakdowns (uncommitted)

- Implemented RPT-014 extraction/persistence/API/UI for enemy weapon kills and headshot counts, plus per-round CT/T combat slices. Normalize case and weapon_ prefix; exclude friendly/self/world kills and ineligible rounds. Weapon bars show fraction of all enemy kills; retain approved five slots. Unknown coverage stays nullable; v3 reprocessing is required for old captures.
- Implemented RPT-018 authorized paged history, one row per completed map, latest successful draft revision. Bound Reports filters, combat rankings/comparison, map analytics, weapon analytics and descriptive pair chemistry (RPT-019–022/024); catalog career counts/KD/win rate use this same visible history (RPT-016). Rating, rating changes, skill axes, shots and accuracy remain unavailable. Missing metric coverage propagates instead of becoming zero.
- Reporting semantics: a match means one completed map; win rate counts map wins / played maps, including draws in the denominator. Descriptive leaderboard order is enemy kills descending, stable identity for ties; no official rating publication. Pair order is win rate, sample size, KD, identity, with the existing minimum-sample control. Dates use original capture receipt (not scheduled/play time or reprocessing time); undated maps appear in all-time only. Visibility follows existing tournament host/admin/participant authorization.
- Implemented RPT-032 personal recent-match outcome from frozen roster, neutral for nonparticipants, draw support and stable tournament-map keys.
- Added combat regression fixtures and HTTP report requests. PostgreSQL nullable-column migration generated offline, not applied. SQLite migration/provider acceptance pending. Code generation completed; consolidated compilation, tests and frontend checks pending at this milestone. Live HTTP/browser/game acceptance and independent evidence reconciliation deferred by owner instruction.

- Dashboard follow-through: personal map win rate, fixed-slot firearm shares and last-30-day observed-date performance now use the shared history. No rating/skill/clutch values were synthesized. Side filters affect combat metrics; wins remain whole-map outcomes. Community totals cover only tournaments visible to the requesting user.
- Validation: final solution build passed (0 warnings/errors); frontend production build and lint passed (existing large-bundle warning); offline Orval generation and explicit api:check passed. Infrastructure tests excluding PostgreSQL fixtures: 51 passed, including three new combat/publication tests. An earlier broader filtered run had 50 passes and 4 fixture-initialization failures because CORLEONMATCH_TEST_CONNECTION is unset; no database was started or modified. PostgreSQL/MinIO integration suite, migration execution, HTTP/security acceptance, browser/game acceptance and independent capture reconciliation remain pending.
- Added npm run test:reports using Node 24 built-in test support (no new dependency/framework). Five source-level report tests passed: identity/outcome, map deduplication, unknown-vs-zero, halftime side slices and Gregorian custom dates in both locales. A Moment-Jalaali strict-ISO parsing defect found by these tests was corrected in the shared date utility.

### Follow-up — strict Wolverine historical-handler generation

- Corrected the missing targeted IRepository<MatchCapture> service-location opt-in. The new history handler reaches EF Core's scoped DbContextOptions factory, matching the existing explicit repository exceptions; the global NotAllowed policy remains unchanged.
- Added HistoricalResultsHandlerGenerationTests with the real EF repository registration graph and anonymous authentication. Reproduced the exact InvalidServiceLocationException before the fix; after the fix the handler compiles and reaches its authorization check. The isolated in-process Wolverine test opens no database connection or HTTP listener.
- Targeted regression test passed (1/1); solution build passed with zero warnings/errors. Live authenticated report HTTP acceptance remains pending. No commit, push or database mutation.

### Follow-up — complete solution visibility

- Synchronized CorleonMatch.sln and CorleonMatch.slnx: both now include all nine .NET projects, including Infrastructure.Tests and Realtime.Contracts.
- Added all four native extractor files under a src/CorleonMatch.NativeExtractor solution folder, plus repository configuration/docs, operational scripts and research/fixtures (81 solution items total). Project-owned source/frontend/test files remain in their normal project trees. Native compilation retains its existing pinned-dependency build scripts; it is not implicitly executed by dotnet build.
- Removed the stale nonexistent .env solution-item reference; ignored secrets, generated outputs and the preserved original solution backup are not added as solution items.
- Verified project membership parity, unique/existing file references and complete native source visibility. Solution build passed including Infrastructure.Tests, zero warnings/errors. Native compilation and test execution were not requested for this solution organization change.

### Investigation — flash evidence for the tournament statistics page

- Read-only artifact investigation of tournament dfcffa88-9b30-4a48-8e59-9478b1b7b93c: copied/hash-verified two demos, manifests and four native logs; offline diagnostic extraction only, no reprocessing/revisions or original-data changes. Both demos structurally complete with zero property/event decode errors.
- Actual player_blind/flashbang_detonate instances: zero in Dust2 (101 decoded events), Inferno (92), and the retained original bot fixture (284). player_blind schema contains victim userid only.
- Dust2 has positive FlashDuration 6.43196726 and 4.77554226 plus max alpha255 at tick19983, **after final completed round end18331**, in the trailing incomplete round. Exclude these from official metrics. Inferno contains no flash-duration/alpha observations; do not infer verified zero.
- Projectile thrower handles exist and yield a Tom ownership candidate, but grenade-type/effect association is not independently established. Duration/max-alpha are engine parameters, not measured full-white duration/intensity. Self/friendly fixture classification and synthetic enemy/ambiguity tests pass; live enemy and overlap attribution remain unverified. Production does not yet retain blind events or reconstruct entity effects.
- Detailed evidence, limitations and recommendations: research/flash-evidence-investigation.md; reusable raw-record inventory: research/analyze-flash-evidence.py. No production implementation performed.

### Approved tournament statistics implementation — active

Owner approved Corleon Rating v1, shared awards, survival-required clutches, map-bound cross-round streaks, enemy HE-only utility, dynamic weapon performance and explicit evidence states. Scope is the statistics page only; computations/evidence/snapshots remain reusable. Owner explicitly authorized additive migrations and acceptance-tournament reprocessing. The requested docs/project-roadmap.md is the active phase roadmap (explicit exception to the prior documentation boundary). Implementation is in progress; no acceptance claim yet.

### Tournament statistics phase — implemented, backend/source acceptance complete

- Active roadmap and detailed evidence: docs/project-roadmap.md. Implemented reusable backend metrics, independent Rating v1 formula, immutable analysis/tournament report snapshots, clutch attempts, ordered streaks, validated plants, HE totals, raw flash/smoke observations, dynamic weapon performance and English/Persian contextual help/evidence states. Only the tournament statistics UI was changed in this phase.
- Applied additive PostgreSQL migration; no data reset. Three supported acceptance reprocess runs retained all prior results/artifacts and intermediate revisions. Final target revision count 16 (10 prior), report snapshots 6; repeated requests did not duplicate jobs. Independent original capture reconciliation passed for 10 players, 53 enemy kills, 55 deaths and all reported metrics. Final backend suite 83/83 passed, frontend build/lint/contracts/presentation tests passed, actual component server rendering passed in both languages.
- MVP Sonny 1.67; most kills Sonny/Vito 10; streak Sonny 4; clutch Michael/Sonny 1v2; Bravo eight rounds, four T/four CT, four pistol wins, two clutches, three plants. HE damage verified zero; accuracy Not recorded. Post-match flashes preserved but excluded.
- The last live Web check was attached to Visual Studio and served its old contract. Did not terminate the active debugger. Debug build was blocked by those locks; Release solution build passed. Owner must restart Web before live page/tooltips/touch/responsive acceptance; these checks remain pending, not verified by server rendering. No game/Agent/dev-server launch or browser automation. No commit/push.

- Final environment change: a subsequent full integration rerun was blocked before test execution because the existing PostgreSQL/MinIO containers had stopped. No containers or application servers were started. Earlier full-suite 83/83 results remain valid recorded evidence; Release build and final focused statistics checks were performed independently. Live acceptance remains pending normal owner startup/restart.

- After Web/infrastructure stopped externally, the final normal Debug solution build passed too (zero warnings/errors), alongside the successful Release build. Final focused statistics tests: 15/15 passed after the roster/lifetime guard checks. No process termination or server startup was performed.

### 2026-12-18 — Firearm accuracy investigation (approval pending)

- Fresh hash-verified offline extraction: Dust2/Inferno contain zero fire/hurt/impact/reload events. Scratch probe exposed 582/565 temporary-entity messages omitted by production extraction; bullet decoding/completeness remains unproven, so historical recovery is not ruled out. No accuracy estimated.
- Added reproducible research probe/inventory and three regression tests; prior weapon-fixture replay passed. Findings and concrete capture proposal: research/accuracy-evidence/findings.md. Existing SourceMod/SDKHooks preferred; no new dependencies, production capture changes, report changes or reprocessing.
- Owner approval required before extending capture architecture and isolated live server experiments. Misses, automatic/burst fire, shotgun pellets and penetration are not newly engine-verified; full matrix remains pending.

### 2026-12-18 — Report requirements clarification

- Source-inventoried 13 report/consumer surfaces across tournaments, dashboard, player careers, rankings/comparison, weapons, maps/heatmaps, economy, chemistry and team balance. Recorded visible fields, data bindings/placeholders, shared definitions and unresolved decisions in research/report-requirements-clarification.md. Static inspection, not live verification.
- Owner decisions: review every family before retaining/removing it; separate map/tournament counts; include bots as ordinary ranked/reporting players without separate default populations. Possible removal of the bot concept remains deferred.
- Feature work and isolated experiments are paused. Report-family decisions, source feasibility, capture certification and Golden Tournament readiness remain pending; Agent orchestration is a later discussion.

- Clarification D06: owner retained all five tournament-statistics sections (awards, player leaderboard, team comparison, map-by-map performance and weapon performance). Remaining definitions/evidence questions stay open; no implementation authorized by this scope decision.

- Clarification D07: owner retained the personal dashboard reporting selection. Metric definitions, ranking/comparison population details and source requirements remain to clarify; operational dashboard information belongs to the later orchestration discussion.

- Clarification D08: career-profile review is blocked by hardcoded readOnly directory actions and preview-store-based detail lookup. Own-profile route can expose the layout with placeholder metrics; career sections remain unapproved. Future work must bind real player identities/data and explicit unavailable states; no feature fix applied during clarification.

- Clarification D09 supersedes further retention review: keep every existing report family/section, including career profiles, and make current functionality work with real data. Add no reports/widgets/speculative metrics. Career access/data-binding defects remain repair requirements. Continue evidence/extraction clarification before implementation; Agent orchestration is discussed afterwards.

### 2026-12-18 — Demo-preferred report evidence contract

- Mapped all retained report families to 24 raw-evidence groups, preferred sources, supplements and remaining definitions in research/report-evidence-map.md. Prefer original demos; specify live capture for missing/unproven facts so agreed reports can be recomputed after upload without reenacting matches. No new reports/features authorized.
- Reread saved Dust2/Inferno native JSON: actual deaths, starts/ends, plants, teams, origins and life/health evidence; no fire/hurt/impact/grenade-effect events. Temporary entities, user messages and muzzle-flash parity remain unproven recovery leads. Whole-demo observations are not official totals; zero observed events do not prove mechanism coverage. No new native runs or live experiments.
- Proposed raw bundle, generation-aware identities, ordered journal, transaction/shot association evidence, lifecycle markers, upload/retention guarantees and independent per-capability certification. Current framing/continuity validator is a foundation, not complete certification. Existing upload allowlists/size limits must be handled if journals require new artifacts.
- Definitions still open: career rating/change, radar normalization/consistency, flashes, buy classifications/averages, spatial precision and a few achievement/opening/trade denominators. Source worksheet documented; experimental source validation and final capture-contract acceptance remain pending. Only documentation changed; implementation stays paused. Agent orchestration follows separately.

- Clarification D11: server crash during a map requires replaying that map as a separate attempt, retaining interrupted evidence. Normally completed maps are not replayed because post-capture evidence checks fail; preserve results and expose affected report limitations. Separate malformed/truncated files, omitted/conflicting events, unsupported capability and recoverable transfer failures.

- Clarification D12: hard capture-readiness gate before official tournament/map/replay start. Known required capture faults must be resolved and relevant validation must pass; readable files/hashes alone do not prove readiness. Checklist and readiness test design remain pending. D11 completed-map/replay policy is unchanged.

- Clarification D13: owner approved preserving complete local evidence and automatic retry of temporary upload failures. Backend disconnection must not interrupt a started tournament; the Agent must orchestrate an accepted tournament locally, including map continuation when local capture/storage checks pass, and reconcile after reconnection. Initial offline starts, local controls, ownership/recovery and conflict handling remain orchestration design topics; authorization is preserved.

- Clarification D14: owner approved leaving a healthy server/capture running across Agent crash/restart; reopened Agent must recover local ownership/progress and reattach without duplicate server startup or blind command replay. Server-crash map replay remains D11. Extra engine-round opening versus extra completed/scored round is an active orchestration clarification.

- Clarification D15/D16: no further gameplay after the official round limit; SourceTV drain versus immediate pause needs validation. Warmup bypass confirmed in source: plugin and Agent accept official start from Prepared as well as Warmup. Required-stage enforcement is needed; whether warmup is universal or required only where configured remains to clarify. No feature changes during discussion.

- Clarification D17: warmup must clear dropped guns after deaths and respawn humans/bots at varied valid points around contested shared combat areas, rather than only team bases. Shared active hotspot is a proposed design; map support, navigation/placement safety, rotation/protection, cleanup lifecycle and transition verification remain open. Official spawn/equipment rules are unaffected. No implementation during clarification.

- Agent UI clarification D18–D21: fixed five-item-height active-tournament container (max five, empty height retained); completed/current/pending phase distinction; real live player death states; remove Assigned team label above participant-only Launch & Join and join it to the existing action group. No feature changes while discussion continues. Five-item selection must preserve visibility of an owned running tournament.
- D22: owner approved the shared active warmup-hotspot direction and dropped-weapon cleanup. Reliability/report definition responsibility delegated to the agent; report scope remains existing functionality only, with no claimed readiness before verification.

### 2026-12-18 — Agent UI implementation (D18–D21)

- Fixed tournament container reserves five 32px item rows with spacing/padding, retains empty height/message, and caps active items at five. Ordering preserves a listed locally owned tournament before other ongoing/upcoming entries.
- Phase projection now distinguishes observed completion, current and pending/unknown stages. Real archived map results, recorded warmup observations and confirmed side-switch evidence drive completion; history is saved in existing protected checkpoints, including ended runs. Small viewports follow the current stage. Conflicting/invalid archives do not fabricate completion.
- Team rows display a localized dead label/strike-through from fresh plugin snapshots (run/map/tick/round, player ID, connection serial and alive state). Missing/malformed/stale snapshots fail closed to unknown. This live path is local to the hosting Agent; forwarding to other participant Agents remains pending and is not inferred from backend roster membership.
- Removed Assigned team heading over Launch & Join; participant-only button joins the primary action group ahead of recovery controls. Permissions preserved. SourceMod status protocol extended additively; bundled plugin version 1.2.0 compiles using installed SourcePawn 1.12.0.7264, output retained only in ignored artifacts.
- Final Release solution build passed with zero warnings/errors; all 10 targeted AgentPresentationTests passed (including invalid/conflicting archives). SourcePawn plugin compilation also passed. Normal Debug solution build blocked by active Agent/Web/Visual Studio DLL locks; processes left running. No game/Agent/server launched, no tournament started, no browser/GUI acceptance performed. Visual/live server acceptance remains pending.

- Owner revised the Agent tournament-list limit from five to four. Updated selection cap, fixed container height (154 DIPs for four existing row slots plus border/padding) and regression assertions; empty height and owned-tournament priority retained. Release solution build and all 10 targeted Agent presentation tests passed; visual acceptance remains pending.

### 2026-12-18 — Mandatory warmup action flow

- Replaced separate Agent Start Warmup/Start Match buttons with one phase-aware primary action: Start Warmup from Upcoming/Prepared, Start Match only from actual Warmup. No automatic official start. Pause/resume, participant joining and recovery permissions remain unchanged.
- Direct official-start requests from Prepared are rejected in the Agent and SourceMod plugin; queued all-bot starts also require Warmup. Plugin source version 1.3.0. Configuration preflight requires warmup enabled for every map and BeforeEveryMap for multi-map tournaments, with a localized explanation before server startup. Existing records/flags are preserved, not silently rewritten; incompatible configurations must be corrected before starting.
- Release solution build passed with zero warnings/errors; SourcePawn compilation passed; all 20 targeted Agent presentation/protocol/warmup-policy tests passed. No running Agent/server was restarted, no game/tournament launched. Visual and live end-to-end warmup acceptance remain pending. Warmup dropped-gun cleanup/hotspot spawning remain separate pending work.

### 2026-12-18 — Startup recovery / RCON readiness diagnosis

- User-started tournament a54310a3-2970-4ac8-93dc-6cc90249901e timed out after 45 seconds. Owned server PID 4492 remained alive and unconfigured (cm_status Idle, empty run ID); requested marker port 27015 differed from actual process-owned TCP RCON listener 27016. Native status/tv_status confirmed actual SourceTV 27017. Missing mapspawn/MOTD fallback and SourceMod updater output did not identify this Agent timeout.
- Read-only probes reproduced the unsafe type-0 RCON completion assumption: an empty probe acknowledgement could precede command output. Replaced with unique command-stream echo termination, retaining fragmented/redirected output until the nonce instead of accepting an empty reply as completion.
- Startup/recovery now discover nearby TCP listeners owned by the verified server PID only, authenticate with existing private RCON credentials, verify status/map for startup, adopt the actual endpoint and preserve process identity in the ownership marker. Actual SourceTV port is read from status when available. Mutating commands are not retried on uncertain responses. Startup timeout now reports retained process/ownership explicitly.
- Verification: Release solution build zero warnings/errors; all 26 targeted Agent/protocol tests passed (including ownership isolation, displaced ports, expected-map mismatch, fragmented/early acknowledgements, authentication and invalid-frame rejection). Read-only live .NET acceptance confirmed requested27015 -> ownedRCON27016 / SourceTV27017 / Idle using the updated source. Initial live discovery returned no match; a later read-only probe succeeded; final updated response-fragment handling also passed. No claim that all transient startup failure modes are exhausted.
- No running Agent/server was stopped/restarted/configured, no ownership marker edited live, no official play started and no raw captures changed. Current Debug Agent is still the old loaded code. Actual recovery/configuration with the updated Agent remains pending; do not blindly start a second server. Full integration suite and live recovery acceptance were not run.

### 2026-12-18 — Client launcher selection and insecure-mode report

- Owner requires Counter-Strike_Source.exe as the client entry point. Confirmed Launch & Join previously chose cstrike_win64.exe/cstrike.exe/hl2.exe directly and passed engine flags/hijack. Changed to require the installation's Counter-Strike_Source.exe with its working directory and no unverified engine/security arguments. Missing launcher fails clearly; already-running clients are not replaced or hijacked.
- Launcher argument forwarding is unverified and prior notes document raw -game launch failures. Cold launch now uses the correct wrapper; manual connect instructions are shown in the Agent using the freshly authorized, validated endpoint. Automatic join through this wrapper remains unverified/unsupported; do not claim a launched process has joined or authenticated successfully. Server roster remains admission truth.
- Current rev.ini (81 bytes, Loader ProcName=cstrike_win64.exe) matches both pre-host Agent backups byte-for-byte; it was not rewritten. Existing client console insecure-mode warning is in a file last written 2026-12-08, so it is not evidence of the current attempt's exact cause. No active CS:S client was found during inspection. Prior Hub launch script has -insecure explicitly, but it is unrelated project behavior and was not changed; no claim that the owner used it for this failure.
- Release solution build passed with zero warnings/errors; all 29 targeted Agent/protocol/launcher tests passed. No game launched or closed, no launcher/Steam/VAC settings changed, no server security disabled and no installation files repaired. A fresh complete client restart through Counter-Strike_Source.exe and current secure-join output are still needed to verify the reported insecure-mode issue. The source launcher bug is corrected; security/session resolution is not claimed.

### 2026-12-18 — Persistent tournament controls and spectator launch

- Owner revised the action group: all five buttons remain visible, arranged as Start Warmup/Start Match across the first row, Pause/Resume on the second, and Launch & Join/Recover Server on the third. Command availability disables actions according to permissions and operational state; the primary button retains its phase-dependent text.
- Launch & Join no longer requires an Alpha/Bravo assignment. Signed-in Agent users may discover/read non-archived ongoing tournaments and receive join eligibility; fresh active-run readiness and endpoint validation remain required before launch. The existing server plugin assigns unrostered clients to spectators and blocks playing-team selection. Operator permissions and roster assignment are unchanged. Console connection instructions also display for spectators; automatic connection through the installation launcher remains unverified.
- Verification: Release solution build passed with zero warnings/errors; all 26 selected AgentPresentationTests/SourceRconTests passed. These checks do not certify the new spectator authorization path or visual layout. No Agent/Web/server restarted and no game launched; live spectator admission and UI acceptance remain pending.

### 2026-12-18 — Manual client insecure-mode failure remains open

- Owner clarified that manually opening Counter-Strike_Source.exe also produces insecure mode. The Agent launcher-selection fix does not establish a repair of this separate client/session problem.
- Read-only installation inspection: no active CS:S client/launcher or Steam process at inspection; rev-client.log contains recent startup/shutdown entries but no fresh security failure reason. cstrike/console.log remains last written 2026-12-08. rev.ini is unchanged and matches both Agent backups. No current process launch flags/loaded-module state were available to identify the cause.
- Fresh manual reproduction with client left running is required for process/command-line/module inspection. No game launched or terminated; no installation binaries/configuration replaced, no Steam/VAC/security settings changed, and no authentication workaround attempted. Do not claim insecure mode fixed without current acceptance.

### 2026-12-18 — Requested Strogino-specific web research

- Searched Strogino/Bruss support and the exact insecure-mode error. Official bruss.org.ru/support.bruss.org.ru/forum.bruss.org.ru pages were inaccessible through the search/open tools; no accessible authoritative Strogino thread proving the exact current-error remedy was found.
- Found a Strogino-specific older configuration example at https://forum.manjaro.org/t/cs-source-strogino-portal-under-wine/25669 with ProcName including -steam. It concerns a Wine Steam.dll loading error, not this exact Windows insecure-mode error; do not present it as a tested fix.
- Modern RevEmu client setup instructions at https://se7en.ws/download-revemu-bir3yk-latest-version/?lang=en specify ProcName=cstrike_win64.exe -steam -silent in [Loader]. Fresh local check still shows ProcName=cstrike_win64.exe only. This is a concrete documented configuration mismatch and a proposed minimal repair to test after preserving a byte-for-byte backup, not proof of the current error's cause or restored secure authentication.
- No game/launcher configuration changed, binaries downloaded/replaced, VAC disabled, game launched or server interrupted during this research. Restoring documented loader arguments and fresh manual acceptance remain pending.

### 2026-12-18 — Dead first-startup recovery

- Owner reports the manual game-launch issue fixed; this is user-reported acceptance, not an independently observed secure-session test.
- Read-only check found updated Debug Agent active but original dedicated server PID 4492 gone, with stale Starting ownership marker. Protected checkpoint d2f33de9-bb9c-475b-91b7-55760ae258ef is Interrupted/map0/0–0, LaunchAttempted=true, OfficialStartMapIndex=null; required warmup settings are all enabled.
- Fixed Recover Server's dead-first-startup branch: reattach if the verified original startup server remains alive; otherwise permit a replacement only under first-map/no official-start/no score/no demo/no official-or-ambiguous native-evidence guards. Preserve interrupted artifacts; existing global process/ownership checks prevent duplicate startup. No invented previous Prepared/Warmup evidence and no automatic official play. This does not implement arbitrary mid-match replay.
- Final Release solution build zero warnings/errors; all 37 targeted presentation/protocol/launcher/startup-policy tests passed. No server/tournament started, no checkpoint or live ownership marker changed by this investigation. User must reload the updated Agent and explicitly invoke Recover Server; actual recovery remains pending.

- User connection acceptance: connect 192.168.1.103:27017 succeeded after recovery. Read-only inspection found current server PID 24976 listening on game/RCON 27017, and the Agent had already displayed that same authorized connect command. Earlier 27016 guidance was stale after restart/port selection. Use current confirmed endpoints, not fixed examples. This confirms user-reported connectivity, not complete match/capture certification.

## Agent and spectator defect register — 2026-12-18

### AGT-003 — Gameplay continues after map completion before switching maps

- [x] Done by owner decision on 2026-12-19. Historical scope/report: Open; owner-reported during the current tournament. Dust II had finished, but gameplay continued on Dust II for a short period before the map switch.
- Owner follow-up: the same post-completion gameplay occurred again on Inferno, with kills visibly continuing after the map had ended. Reported on both Dust II and Inferno; this is user-observed continued combat, not merely a stationary view during a transition. Whether those kills belong to an additional round, affect official scores/statistics, or enter recorded evidence remains unverified. No live inspection or intervention performed for this follow-up.
- Expected: once the official map limit/outcome is reached, prevent further playable rounds while finalizing capture and transitioning to the next map.
- Evidence limitation: exact duration, whether another round actually started/completed, whether any additional round was scored or recorded, and the active phase during the delay are unverified. Distinguish continued gameplay from delayed capture or map-transition timing; do not assume an extra official round was counted.
- Recording only at the owner's request: no investigation, code changes, server commands, process restarts or tests performed for this report. Diagnose and verify the end-of-map boundary in later authorized work.
- 2026-12-18 owner follow-up: the pause before the map switch worked this time on Dust II — gameplay did not continue after the map completed. This is user-observed acceptance for the Dust II transition only; remaining map transitions and broader behavior are not yet confirmed by this report.

### AGT-001 — Launch & Join does not automatically connect

- [x] Done by owner decision on 2026-12-19. Historical scope/report: Implemented; updated Agent button acceptance pending. Owner reproduced launch-only/no-join in both client states. Cold launcher handoff and direct running-client IPC were subsequently verified against the current warmup server; details below.
- Expected: one Launch & Join action connects to the currently authorized actual endpoint, launching through Counter-Strike_Source.exe only when needed. An already-running client must not require a second copy/restart. Preserve roster admission, spectator permissions and security settings.
- The previously documented manual-console fallback does not satisfy this requirement and must not be reported as a completed automatic-join fix. User-reported reproduction; no new runtime verification during this recording task. Exact wrapper-supported cold/running handoff remains to investigate.
- Acceptance: cold client, running client, already connected to intended server, endpoint changed after recovery; verify server-observed admission/role, not merely process start or command display. No direct-engine/insecure-mode workaround.

### AGT-002 — Spectator camera remains fixed; match cannot be followed

- [x] Done by owner decision on 2026-12-19. Historical scope/report: Open — recurrence after map switch reported by owner. Earlier source fix and current-map repair do not establish a durable cross-map fix. Initial live diagnosis found an unassigned client, not a match freeze; details below.
- Owner follow-up: the spectator problem reappeared after the map switch following Dust II. Cross-map acceptance has failed by user observation. The destination map, current observer/team state and recurrence cause have not been independently inspected; do not assume the previous cause or repair still applies. Recorded only; no runtime intervention, code changes or tests for this follow-up.
- Expected: an admitted spectator can follow active players and use the permitted observer camera controls under the agreed tournament rules. Spectator access must not grant playing-team membership or other unauthorized permissions.
- 2026-12-18 owner diagnosis of the exact spectating-mode problem: on entering the server while not assigned to a team, the game shows no team-selection prompt. After dismissing the OK dialog, the spectator bug appears: free camera can be set and the spectator can move around the map, but cannot follow a player. Pressing "m" (self team-select) and picking a team fixes it. Recorded only; no investigation or fix.
- 2026-12-18 owner-specified expected spectator behavior: a client on neither Bravo nor Alpha is a watcher only and should be able to watch whichever team they choose. A client that is part of a team, while dead, should be able to watch only their own team and only in first-person mode. Deathmatch should have a similar function, but since players respawn quickly that state needs no special handling. Design context: the current Agent is built around a LAN host where players are usually near each other and can assist each other or press "m" themselves — this is context, not a substitute for the expected behavior.
- Context: last successful user connection was to the game endpoint 192.168.1.103:27017. Whether this observation was through in-game spectator mode or SourceTV is not independently established; do not assume they are the same path or diagnose the whole match as frozen.
- Acceptance/investigation: establish active match versus paused state, client observer mode/target and allowed camera restrictions; verify target switching and movement across deaths, respawns and map transitions in the intended spectator path. Root cause and fix unverified. No camera/server settings changed while recording this report.

### AGT-004 — Bomb is missing after halftime team switch

- [x] Done by owner decision on 2026-12-19. Historical scope/report: Open; owner-reported after the halftime team switch. The bomb was missing from the game after sides changed.
- 2026-12-18 owner follow-up: the bomb returns after the affected round finishes. This is a user-reported recovery on the following round; the halftime defect remains open. Recorded only; no investigation, code changes or runtime intervention performed.
- Expected: the bomb should be available to the correct Terrorist-side player at the start of the second half when the map configuration requires it.
- Evidence limitation: the affected map, round number, player inventory, bomb spawn state and whether the bomb was dropped, removed or never assigned are unverified. No live inspection or intervention performed for this report.
- Investigation: inspect halftime switching, player respawn/loadout reset and bomb spawn/assignment handling; verify the first second-half round in a real match without changing official scores or evidence.

### AGT-005 — Dropped guns remain on the ground during deathmatch (warmup)

- [x] Done by owner decision on 2026-12-19. Historical scope/report: Open — owner reports this was previously reported and was not fixed; dropped guns are still visible on the ground during deathmatch. Whether this refers to the warmup deathmatch phase only is the owner's wording; the earlier approved D22 direction was shared warmup hotspots plus dropped-weapon cleanup, which PROJECT.md at 2026-12-18 recorded as still pending separate work.
- Expected: dropped weapons are cleared from the ground after deaths during deathmatch/warmup play. Official spawn/equipment rules are unaffected (D17/D22).
- Evidence limitation: affected map, round/phase, drop source (human versus bot deaths), and cleanup mechanism are unverified. Recorded only; no investigation, code changes, server commands or tests performed.

### 2026-12-18 — Pre-official join and spectator repairs

- AGT-001 root cause: Launch & Join only opened the wrapper and displayed a console command. Cold start now passes the existing [Loader] ProcName as one explicit -launch value plus the validated +connect endpoint, preserving rev.ini and its session/security flags. Local binary inspection and an actual cold launch confirmed the installed wrapper supports this form. User approved its Windows UAC prompt; server observed a new connection to 192.168.1.103:27017.
- An open game receives a process-targeted WM_COPYDATA connect command, with installation/session/window/PID checks and a bounded send. It never launches a second game/wrapper. Limited-access process-image queries support this elevated installation. Windows returned access denied for ordinary-to-elevated IPC; a short-lived elevated Agent helper accepts only structured IP/port connect requests, runs before normal Agent initialization, and exits. Full Agent privileges, game security settings and Windows message filtering are unchanged. Direct helper returned success; original client PID 5984 remained and server observed reconnect from userid 25 to 36. Wrapper-based -hijack experiment did not provide independent receipt evidence and was removed from the implementation.
- AGT-002 root cause: admission returned early for a pending/unvalidated Steam account, leaving the human on team 0 while jointeam was blocked. Now unmatched/unvalidated humans enter team 1; zero accounts never match roster entries, verified roster membership remains required for play, and repeated admission does not reset an existing spectator. Post-admin-check admission handles later identity readiness. Operations plugin source is 1.3.1.
- Current server PID 24976 was not restarted and its loaded match-control plugin was not reloaded. A narrowly guarded research helper repaired only unassigned human clients; live state changed team 0/no target to team 1/living target, with observed modes 4/5/7 and target changes. A temporary opt-in watcher supports only loaded operations 1.3.0 and repairs unassigned clients after normal admission has run. It remains in this process only; its own deployed .smx was removed to prevent future auto-loading. New operations source provides the permanent fix for future server launches. No playing-team client is moved, no camera cvar changed, no official start issued.
- Final verification: Release solution build passed with zero warnings/errors; 45 targeted presentation/RCON/launcher/helper/startup-policy tests passed; operations and diagnostic SourcePawn compilation passed. Initial test-attribute and diagnostic enum compilation errors were corrected before these final checks. Live transport/cold connection and spectator state were checked independently of builds. Warmup remains 0–0/unpaused/not recording. Running Agent was left untouched; loading the new Agent button code, owner camera acceptance and map-transition/official-play regression remain pending. This does not certify broader capture reliability or authorize starting the Golden Tournament automatically.

### 2026-12-18 — Agent defect fixes prepared

- AGT-001 now waits for the game process after a cold `Counter-Strike_Source.exe` launch and resends the validated endpoint through the existing targeted IPC handoff when wrapper startup is slow. AGT-002 now repairs only missing or invalid spectator targets, preserving an existing valid observer target across normal ticks and map transitions. AGT-003 now pauses the server immediately after the final official round while TV drain and capture finalization complete, preventing another playable round before map change.
- Release Agent build passed with zero warnings/errors; the focused launcher and startup-policy tests passed 19/19. No live Agent, server, map, or tournament was started for this change, and SourcePawn compilation was unavailable because no local `spcomp` executable was present. Reloaded plugin/Agent acceptance remains pending.

### 2026-12-18 — Agent UI requests recorded; implementation pending

- [x] Done by owner decision on 2026-12-19. Historical scope/report: Connection fallback placement/copy: owner reports that clicking Launch & Join displays the IP/port console instruction inside the controls section (attached screenshot shows `In game console: connect 192.168.1.103:27017`). Move this fallback next to the tournament name in the header. Clicking it should copy the full usable `connect IP:port` command for manual use if Agent joining fails; use the current authorized endpoint, not the screenshot's fixed address.
- [x] Done by owner decision on 2026-12-19. Historical scope/report: Match Phases ordering/highlight: owner reports the displayed order is Warmup -> de_dust2 -> Halftime Switch -> Warmup, with Halftime Switch turning green while the official map is still running. Owner requests chronological progress rather than a completed later step appearing beyond an unfinished earlier step.
- Owner's proposed per-map structure: Warmup -> Halftime Switch (pending until it happens) -> dust_2 (pending after the first halftime switch, until the map finishes). Working interpretation for confirmation: the named map item represents map completion; halftime precedes that completion item, and the next map's warmup follows it. Mark actual completed milestones only; distinguish pending/current progress without prematurely marking map completion.
- Recorded only at the owner's request to first record and confirm. No UI/code changes, runtime inspection, server commands or tests performed. Exact presentation/wording of current versus pending phases awaits confirmation of this interpretation.


### 2026-12-18 — Authorized Agent defect/UI implementation and bounded verification

Implementation status (supersedes the record-only status above):

- AGT-001: serialize join actions, reuse a starting wrapper/running engine, wait up to 45 seconds for the validated game process's supported command window, and refresh realtime authorization again before targeted IPC. A cold client still initializes through Counter-Strike_Source.exe and its configured ProcName. Timeout is reported as failure rather than a successful process launch. Installation/session checks and the connect-only elevation helper remain enforced.
- AGT-002: the previous repair changed team/camera properties but did not complete the welcome/team-selection command lifecycle. The plugin now sends the native joingame/jointeam-1 path for unmatched clients and reapplies admission one frame after a real welcome/OK command. Entry state resets on map changes. Only the synchronous plugin-generated spectator command bypasses the jointeam listener; playing-team roster checks remain enforced. Watchers retain valid chase/first-person/free-camera choices and can target either roster side. Dead roster humans are constrained to living teammates in first person, including the short warmup respawn interval. Human client acceptance is still required to establish that this fixes the reported recurrence.
- AGT-003: inspected and retained the prepared final-round immediate engine pause and delayed SourceTV/capture finalization. Verified the native pause and timer mechanism on three maps; this is not official final-round, demo-completeness or final-map completion acceptance. Existing owner acceptance remains Dust II only. No claim that previously observed extra combat affected official statistics.
- AGT-004: halftime previously stripped every equipment slot after respawning, including C4, then restored only knives/pistols. Now switch all roster players before respawning/resetting loadouts, clear old C4, and assign one C4 to a living new T-side player on bomb-target maps after every inventory reset. Alpha/Bravo score calculations and capture boundaries are unchanged.
- AGT-005 / D17 / D22: warmup deathmatch now uses post-drop deferred cleanup plus a periodic sweep of unowned weapon entities, covering both human/bot hooks and death drops. Held weapons and C4 are preserved; callbacks recheck the phase and entity reference so cleanup does not cross into official play. Native testing exposed a weapon-drop callback with entity -1 during death stripping; it is now guarded. Hotspot/respawn positioning was not redesigned.
- Header fallback: moved the connection command from controls to beside the tournament name. Click re-fetches authorized tournament/run data before copying the full command, with English/Persian success/failure feedback. No address is hardcoded. Layout, keyboard button behavior and RTL title alignment are preserved in source; manual visual acceptance remains pending.
- Match Phases: owner confirmed Warmup -> Halftime Switch -> named map completion -> next Warmup. Halftime completion requires observed/checkpoint proof, never the score boundary alone. A map becomes green only with the full final-round result or a valid archived result. Restarting/known scored interruption retains the unfinished current map; unobserved historical milestones remain unknown. Transition/recovery regressions cover these distinctions.

Verification status:

- Final Debug `dotnet build CorleonMatch.sln` and Release solution build passed, each with zero warnings/errors.
- Final focused xUnit run passed 58/58: AgentPresentationTests, GameClientLauncherTests, SourceRconTests and StartupRecoveryPolicyTests. Includes chronological completion/halftime/recovery and endpoint-command validation regressions. These are not live connection/camera tests.
- Production operations 1.3.2 and the isolated native regression harness compiled with SourcePawn 1.12.0.7264 without diagnostics. The compiled production plugin is copied into Debug/Release Agent output; normal Agent startup/recovery installs it when safe. The installed game plugin was not replaced manually.
- Isolated native fixture on loopback, with separate game/config/log directories, passed 30 assertions across de_dust2, de_inferno and de_nuke. Exercised real bot death/drop/respawn cleanup, held-gun/C4 preservation, disabled cleanup outside warmup, exactly one living-T bomb after the real halftime-reset function, and a timer completing while the native engine remained paused. Two map changes succeeded. No cm_start, Live phase, recording, backend tournament, original evidence or official score was used by the fixture.
- Initial fixture checks failed: same-frame entity-deletion assertions and pause configuration needed correction; the invalid death-drop entity was a real implementation defect and was fixed before the final native run. An early fixture startup/reload attempt also exited. Preserve these failures separately from final passing assertions.
- The final fixture exited with `0xC0000374` after quit. A separate control using the unmodified HEAD operations plugin reproduced `0xC0000374` on shutdown. This establishes a baseline reproduction in this installation, not its cause or safe production shutdown. Native heap-corruption investigation remains unresolved.
- Reproducible native fixture source: research/agent-bug-regression.sp (includes production functions; never deploy this test plugin to a tournament server). Local evidence: artifacts/agent-bug-regression/summary.json, native-results-v3.log, baseline-native.log, baseline-exit.json and cstrike/logs/lab-console.log. Earlier attempts remain preserved in the same fixture directory.
- No ClientApp/API contracts changed, so npm/Orval regeneration was not applicable. Full database/infrastructure/statistics suites were not rerun for these Agent changes. Final diff whitespace check passed.
- Existing PROJECT.md and docs/project-roadmap.md edits were retained. No commits, pushes, resets, credential changes, official starts, active-session termination or tournament-data changes. Final process inventory shows no remaining game/Agent/Web/dedicated-server process; Visual Studio was preserved.

Historical unverified live acceptance (orchestration follow-ups closed by owner decision on 2026-12-19; no new tests claimed):

1. Start the updated Agent/Web through normal ownership/recovery. In a ready warmup, exercise Launch & Join once with a closed client and once with the same already-running client; confirm actual connection/identity/role at the server, no duplicate game PID, and the recovered/current endpoint. Check header copying and feedback in English/Persian and at the normal window size. This session had no ready authorized backend endpoint and did not launch a human client.
2. With an unassigned human watcher, dismiss the initial OK dialog and follow players on both teams without pressing M. Repeat across map transitions, deaths and reconnects. With roster humans, verify dead own-team first-person restrictions, including attempts to change target/mode; human death-drop cleanup remains to observe.
3. The owner explicitly starts official play when ready. Verify the first second-half round has exactly one usable bomb, final-round combat stops immediately on subsequent maps, final-map completion exits safely, and SourceTV/demo/native capture ends and uploads completely. Builds and the isolated fixture do not certify those official lifecycle boundaries.


### 2026-12-19 — AGT-002 teammate cycling correction

- Owner reports a roster member can watch only one teammate. Required behavior is first-person cycling through every living member of the same team, never a fixed teammate or an enemy.
- Source inspection found that an invalid/native enemy target was repaired to the first living teammate every time. This could repeatedly snap native cycling back to one player; the precise live input sequence was not independently captured.
- Operations 1.3.3 adds explicit forward/reverse cycling for spec_next/spec_prev and mouse attack/attack2 edges while a roster human is dead and observing. Cycling wraps through living roster teammates, skips enemies/dead/invalid slots, and retains first person. Held mouse buttons do not repeat cycling; native attack cycling is consumed only for these dead roster observers. Unassigned watchers and living-player inputs remain on their existing paths. Valid current targets are retained and observer mode is written only when a correction is needed.
- Added six native-fixture assertions for forward/reverse traversal, wraparound, enemy exclusion, first-person preservation and skipping a dead teammate. Production and fixture SourcePawn compilation passed; these new runtime assertions have not been executed because the owner's Agent/Web/client/server session is active. The earlier 30 native assertions apply to 1.3.2 and do not certify this correction.
- Follow-up verification: Release solution build passed with zero warnings/errors; the existing focused Agent suite passed 58/58. Debug solution build was blocked by the active Agent/Web/Visual Studio file locks (MSB3027/MSB3021); those processes were preserved. Neither the existing xUnit suite nor SourcePawn compilation proves live teammate cycling.
- The installed/running server plugin was not replaced or reloaded. No duplicate server, official start, client input, match data or debugging interruption. Load operations 1.3.3 through normal Agent/server startup at a safe match boundary, then verify both mouse cycling directions and spec_next/spec_prev with at least two living teammates, deaths and a map change.


### 2026-12-19 — Confirmed pending-milestone highlighting

Implementation:

- Owner clarified and approved the exact highlight sequence: current Warmup -> Halftime Switch after official start -> named map completion only after the actual halftime switch -> next Warmup after map completion, repeating through Match End. Future milestones are neutral; only the active incomplete milestone is highlighted as Pending. Completed milestones remain green only with real completion evidence.
- Updated AgentTournamentPresentation to select halftime before a proven switch, retain Alpha/Bravo scores on the neutral map item throughout the first half, and highlight the map only after observed/checkpoint halftime proof. Merely reaching the halftime round count does not move the highlight. Final-round completion advances to the next Warmup or pending Match End; Match End turns green only after confirmed completion and valid results for all maps. Recovery can show a pending end from current final-map completion without inventing missing historical results.
- TournamentViewModel now labels the highlighted non-score milestone Pending and leaves future milestone detail blank. Map score text stays on its map item, including while that item is neutral. Layout and existing colors are unchanged.

Verification:

- Final Release solution build passed with zero warnings/errors; focused Agent suite passed 72/72. Fourteen added cases cover the owner's complete sequence, both map scores before/after halftime, one highlighted milestone, pause/interruption/checkpoint recovery, valid finalization and incomplete/missing result evidence. Existing expectations were updated to the approved meaning.
- Diff whitespace check passed. The owner Agent/Web/Visual Studio processes were preserved; no server or official play started, no client input or live plugin reload. Debug build was not retried against the active file locks recorded in the preceding follow-up. No SourcePawn/ClientApp/API change in this phase-only follow-up, so their compilation/generation was not rerun.
- Changed in this follow-up: AgentTournamentPresentation.cs, TournamentViewModel.cs, AgentPresentationTests.cs, PROJECT.md and docs/project-roadmap.md. All earlier working-tree edits retained. No commits/pushes.
- Archived verification note after owner closure on 2026-12-19; live visual acceptance was not established. Previously proposed check: at a safe point, run the updated Release Agent (or stop/rebuild/restart the normal Debug Agent), then verify the exact highlight sequence while scores remain visible. No application was restarted automatically.


### 2026-12-19 — Owner closed Agent tournament orchestration

The owner instructed: keep the pause for now and mark everything related to Agent tournament orchestration as done. Updated project/roadmap closure statuses accordingly. Retained all previous implementation and verification records, including unexecuted live checks and the unresolved native exit observation. The alternative intermission/spectator proposals are not approved implementation work. This update changes documentation only; no code, runtime, tournament data, credentials, commit or push was changed/performed.


### 2026-12-19 — Web tournament result in banner

- Moved the existing run phase and Alpha/Bravo score from Operations center to the tournament banner metadata row, immediately after the rounds count, with the existing Trophy icon and semantic primary styling. Uses the same live run data and existing translations/locale number formatting; no score or aggregation semantics changed. The score is direction-isolated for Persian RTL; the metadata row retains responsive wrapping.
- Operations center retains operational status, errors and action controls without repeating the score. No result entry is invented for tournaments without a run. Updated tournament-details-page.tsx and tournament-overview-page.tsx; previous documentation edits preserved.
- Verification: npm run build (including TypeScript) and npm run lint passed. Existing large-bundle warning remains. Diff whitespace check passed. Live browser/responsive visual acceptance was not performed; running Web/Visual Studio were not restarted. No API, Agent orchestration or pause behavior change; no commit/push.


### 2026-12-19 — Tournament controls beside the banner

Implementation:

- Removed the Overview Operations center card. The shared tournament header now places a five-control panel beside the banner at desktop widths (three grid columns for the banner, one for controls), and immediately below the banner on mobile/tablet. It remains mounted across all five tournament tabs. Only ongoing, unarchived tournaments with an active run and management permission show the panel; otherwise the banner uses the full width.
- The panel contains only the Agent controls: Start Warmup / Start Match, Pause, Resume, Launch & Join, and Recover Server. No visible heading, phase/status copy or supplementary status message. Buttons preserve the Agent layout (full-width primary, two paired rows) and disabled opacity (50% primary, 42% secondary), with wrapping labels for English/Persian.
- Moved the existing Agent command availability decisions into TournamentOperationalCoordinator.Controls, used by both WPF commands and a new transient SignalR ReadOperationControls request. The existing authorized operations GET response now includes these flags; offline/older/multiple Agents fail closed. Web does not infer recovery readiness from the persisted phase alone. Remote execution rechecks the same rules; join uses the existing Agent game launcher on the signed-in Agent computer. Commands remain transient and are never automatically retried.
- Updated Agent realtime/view-model wiring, shared operation contracts, application/Web operations handlers, frontend tournament controls/layout/query code, English/Persian resources, the offline-generated OpenAPI/Orval models, and the existing TournamentOperations.http acceptance requests. Earlier working-tree edits were preserved.

Verification:

- Release solution build passed with zero warnings/errors. The required default Debug solution build failed with MSB3027/MSB3021 because the running Agent/Web/Visual Studio lock output files; those processes were preserved.
- npm run api:generate, npm run api:check, npm run build (TypeScript and Vite), and npm run lint passed. The existing large-bundle warning remains. The first lint attempt overlapped api:check replacing generated files and failed on temporarily missing files; rerunning lint after generation completed passed. The offline exporter emitted the existing missing-wwwroot warning.
- Existing focused Agent presentation, game-launcher and startup-recovery tests passed 66/66. These do not establish end-to-end remote control parity. Diff whitespace check passed.
- Live desktop/mobile/RTL visual acceptance, HTTP/SignalR control snapshots, and real button actions remain unverified. Updated Web and Agent processes must be restarted at a safe session boundary before acceptance; an older Agent cannot supply control flags. No active server/client commands, process restarts, data reset, commit or push were performed.


### 2026-12-19 — Restore controls for eligible upcoming tournaments

- Corrected the tournament header visibility guard: upcoming and ongoing tournaments now show the panel when unarchived and manageable by the signed-in user. An active run is no longer required to reveal Start Warmup. The previous ongoing/active-run guard prevented eligible tournaments from being started through the Web.
- Agent-provided button availability remains authoritative. Archived, completed, cancelled, aborted and unauthorized tournaments retain the full-width banner without a controls panel. No backend, Agent, API contract or runtime data changes in this correction.
- Verification: npm run build (TypeScript/Vite), npm run lint and diff whitespace check passed. Existing bundle-size warning remains. Live browser verification was not performed; running application sessions were preserved.

### 2026-12-19 — Wider tournament control panel

- At the existing lg breakpoint, changed the shared tournament banner/control grid from four columns to three: banner spans two columns and controls one. Mobile stacking and visibility rules are unchanged.
- Verification: npm run build and npm run lint passed; existing bundle-size warning remains. Live browser visual acceptance was not performed.

### 2026-12-19 — Adaptive tournament banner proportions

- Updated the approved proportions: stacked below 1024px; equal banner/control columns from 1024px; three banner columns and one control column from 1536px. Hidden controls still leave the banner at full width.
- Verification: npm run build, npm run lint and diff whitespace check passed. Existing bundle-size warning remains; live browser visual acceptance was not performed.

### 2026-12-19 — Tournament list ordered by creation

- Changed the Web tournament catalog query to sort by CreatedDate descending, CreatedTime descending, then Id for deterministic ties, before the existing 100-item limit. Newly created tournaments appear first regardless of scheduled play date; frontend filtering preserves this order. Scheduled date presentation and Agent operational shortlist ordering are unchanged.
- Verification: Release solution build passed with zero warnings/errors; diff whitespace check passed. Required default Debug solution build failed with MSB3027/MSB3021 due to running Web/Agent/Visual Studio output-file locks; sessions were preserved. Live database/HTTP/browser ordering remains unverified. No contract, migration or frontend changes; no commit/push.


### 2026-12-19 — Read-only audit of Operation Sable Eagle reports

- Audited tournament 35b77156-da06-4fa5-aceb-8362ffe982b4 through the signed-in statistics UI, authorized API GETs, read-only PostgreSQL revision diagnostics, retained MinIO analysis objects and local Agent captures. Full findings and proposed work: research/report-audit-35b77156.md.
- Both saved analysis jobs succeeded, but every statistical round is ineligible. Dust II has one unmatched demo round-end despite four reconstructed completed rounds. Inferno has one unmatched end, only three reconstructed completed rounds plus an unfinished fourth, and 25 demo deaths versus 26 server combat kills. Both have resolved rosters, valid team mappings, complete server/combat logs and structurally complete native parsing. Round reconciliation fails first, blocking combat metrics; the UI correctly renders the resulting nulls.
- Verified all eight manifest-listed demo/log files locally against size/SHA-256 and all ten input-file upload receipts including manifests. Both retained analysis-object hashes match their keys. Structured telemetry also contains facts, but its reporting capabilities remain uncertified; no raw count is promoted to a statistic.
- Proposed next work: offline event-level investigation of unmatched ends and Inferno final-round/death discrepancy; only then a demonstrated targeted fix and verified reprocessing. Dust II assist coverage and general firearm accuracy remain separate gates. No new match is needed yet; no application fix or reprocessing was authorized/performed by this audit.
- No code, capture, database data, running game or configuration changes. No tests/builds, commits or pushes. Owner started the usual application session for inspection. Previous unrelated documentation edits preserved.


### 2026-12-19 — Corroborated startup boundary in statistics extraction

- Owner authorized following the Sable Eagle audit through a demonstrated fix and validation. Repeated private native extraction proved that each leading unmatched event is #Target_Saved (winner 3, reason 11) before the first official round; matching native logs place it inside initial Restarting->Live, at score 0–0.
- Added narrowly corroborated startup-end handling, retained raw leading ends in diagnostics, and advanced analysis policy to tournament-statistics-v5. Other unmatched/duplicate/mid-match ends, missing official rounds, and contradictory scores remain rejected. Added recorded-sequence regressions using the existing xUnit suite. No plugin/pause/orchestration behavior change.
- Offline actual extraction/policy validation against retained MinIO inputs and read-only frozen database rosters recovers Dust II: four eligible rounds, all ten basic combat rows, 26 enemy kills/27 deaths/one team kill. Damage remains known for nine players; world damage absent from the native attack ledger leaves one player and assists incomplete. Inferno still lacks its terminal kill/round-end in the decoded demo and remains unavailable; complete tournament totals cannot be claimed.
- Validation: 68 focused tests passed; Release solution build passed with zero warnings/errors; Debug solution build blocked by active Web/Agent/Visual Studio file locks. Original captures/revisions and running game/Agent were preserved. Updated-Web reprocessing/live verification pending the owner's normal restart. Full evidence/limitations: research/report-audit-35b77156.md. No commit/push.


### 2026-12-19 — Verified v5 reprocessing against saved Sable Eagle captures

- After the owner restarted Web, created one authorized fresh-CSRF retry revision per original map analysis. Both completed under tournament-statistics-v5: Dust II fcadf125-bef9-4e13-a596-2c8106c33129; Inferno d3c191b1-0ac8-40b2-a955-6914617c5f21. Two revisions per map confirmed; originals remain.
- Live API confirms Dust II's four eligible rounds and all ten basic combat rows, matching offline checks. Human Dust II row: 8 kills, 1 death, 4 headshots, 904 effective enemy damage. Inferno remains unavailable because the terminal demo event gap is unresolved. Full tournament statistics correctly stay incomplete rather than summing only the recovered map.
- Signed-in browser acceptance: v5 visible in Matches, Dust II official round outcomes available, Inferno outcomes unavailable; Statistics performance-by-map now has Dust II data, while complete tournament totals/awards stay incomplete. Returned to Statistics. Updated the existing MatchAnalyses.http contract notes.
- No automatic game/server start, Agent/plugin input, pause/timing change, data reset, original revision/capture overwrite, commit or push. User performed Web restart; final code verification remains Release build plus 68 passing focused tests and whitespace check. See research/report-audit-35b77156.md for precise evidence and remaining limits.

### 2026-12-19 — Controlled four-bot reporting acceptance

- On Dust II, four scored rounds finished 3–1 to Bravo. Independently compared the retained demo and native logs with the live report API. Four scored rounds, both official plants, the ordered opening kill/death, and enemy HP damage reconciled. The explosion and Fredo's official defuse were captured as round outcomes. Per-player defuse, friendly damage and trade counts remain absent.
- One tournament reprocess created one new successful v8 revision while retaining the original. The report statistics matched across revisions and the source revision list referenced only the new revision. Browser rendering was not checked.
- Native pre-match crash recovered after setting aside unrelated practice plugins. The run required probe adjustment, and the structured capture remains incomplete at its startup and trailing round boundaries. The test plugin was removed from the game installation and the practice plugins restored. See research/controlled-bot-tournament-2026-12-19.md for evidence and limits.

### 2026-12-19 — Player defuses, teammate damage, trades and flash throws

- Added evidence-backed nullable profile counts under analysis policy v9. Trade kills use a five-second same-round window. Profile totals with partial coverage show how many maps contributed.
- A second controlled four-bot match verified Michael's one official defuse, Barzini's 5 teammate HP damage, and the inside/outside trade-window cases. Fredo has one defuse, 7 teammate HP damage and three trades across four maps after the two targeted historical backfills and the new capture replay.
- The flash-throw counter passed the event-level regression. The controlled match recorded no verified throw. Both purchase attempts had zero debit and production spending remains unreported. The scripted damage did not verify firearm accuracy.
- Release solution build, focused backend tests, frontend build and lint, report tests, contract drift and saved-result checks passed. Debug build was blocked by the active Web, Agent and Visual Studio output locks. Browser verification awaits loading the new Web build. See research/controlled-bot-reporting-2026-12-19.md.

### 2026-12-19 — Live flash and spending statistics

- The game plugin advertises flash and purchase coverage in both ends of a capture. Optional DHooks pre/post observation records actual balances and debit for the native buy operation. Analysis v10 uses official telemetry rounds and calculates known zeros for covered captures. Profile spending is total verified debit divided by covered player-rounds.
- Controlled Dust II tournament `61dcbd91-7364-4a5f-9b77-b49e3428c597` completed 1–1. Tom's flashbang cost $200, his rejected AWP purchase cost $0, and the flash throw and detonation were captured. The v10 revision `f3b3cef6-1fee-4012-854e-23b90144860a` stored 1 throw and $200 in 2 rounds for Tom and zero for the other three bots. Replay retained the original analysis. Existing Mirage and Nuke maps remain uncovered for these two metrics.
- The actual profile component rendered 1 throw and $100.00 per round with 1 of 3 maps covered. SourcePawn compile, Release build, 34 focused backend tests, 10 report tests, frontend build and lint, and API drift check passed. The active debugging session locked Debug build outputs and was left running. The updated Web build is required for browser acceptance. The test game server stopped and the practice plugins were restored.

- The Economy report now uses verified map-level purchase debits. Totals, spending per covered player-round, and cost per kill use the same covered player-map rows. Item categories and buy-type win rates remain open. The controlled capture rendered $200 total spending and $100 per round for Tom. Frontend build, lint, report tests, and component rendering checks passed.
- The Comparison report replaces the empty skill radar with damage per round, headshot rate, opening duel success, clutch win rate, and accuracy. Comparison accuracy uses verified shot totals and labels contributing maps. The saved Tom fixture renders 30.8% with 2 of 3 maps covered. Frontend build, lint, report tests, and saved-data rendering passed. Browser rendering was not checked.

### 2026-12-19 — Remaining report evidence (v11)

- Weapons and career weapon reports now aggregate reconciled firearm discharges and enemy-hit discharges by weapon and side, including weapons fired without a kill. The accuracy and kills-per-100-shots denominators use the same verified player-map records and show coverage. Retained Mirage and Nuke captures replayed successfully with 383/138 and 464/180 shots/hits respectively, matching the original aggregate totals.
- Economy uses verified per-player round purchase debits and actual round winners. Spend bands are below $1,500, $1,500–$3,999, and $4,000 or more, covering actual purchases; carried equipment is outside this calculation. Purchase categories use the observed CS_OnBuyCommand alias inside the debit detour, with missing item amounts reported separately. Replayed the retained Dust II capture: eight player-rounds, $200 spent, Tom's $200 CT win and $0 T loss. Earlier paid purchases without item names have no category evidence.
- Plugin 1.3.6 captures live living-player positions every second and enemy death/kill locations. Spatial reports bin world coordinates into 128-unit cells and display covered maps and side filters. The top-down view combines elevations and has no calibrated map texture. Older captures without qualified positions remain unavailable. Rankings show the latest two comparable map ratings' difference within the chosen filters.
- Release solution build, SourcePawn compile, 36 focused backend tests, 14 report tests, seven rendering tests, frontend build and API contract check passed. The frontend build retains the existing large-chunk warning. Offline replay and rendering were verified; live use of the new purchase alias and position capture awaits a new match with the rebuilt Agent. Existing captures and running processes were preserved. Reprocess older eligible evidence after restarting Web to obtain weapon and round purchase breakdowns.

### 2026-12-19 — Controlled v12 report acceptance

- Ran a four-bot, four-round Dust II match with genuine bot combat and purchases, no scripted damage or injected report data. Bravo won 3–1. Tournament `fc4d1b1e-953f-4406-a249-43cd6b859ba6`, run `92cf0312-61f2-4cf2-b1f6-2846d6b314f1`, map match `36a6f707-a15d-4f51-87d5-8b1179493e7b`.
- The first v11 result had complete firearm accuracy, ratings and opening duels but rejected purchases and positions. Native `Round_Start` is written at freeze end; the structured official round starts before purchases and movement during freeze. The startup restart also replaces a preliminary native round. Policy v12 retains pre-start capture sequences and corroborates only purchases and position observations within the existing verified official round windows. Native combat and accuracy boundaries remain intact. Added regression coverage for both freeze and startup cases.
- After the owner restarted Aspire, reprocessing produced successful v12 revision `332f7b6f-a5f2-421b-be7c-954c18c74401`, retaining v11. Compared the persisted API output directly to official CMCAP rows: $62,550 total debits and categorized spending across 16 player-rounds, 187 firearm discharges and 39 enemy-hit discharges, four opening kill/death pairs, 696 movement samples and nine enemy kill/death location pairs. All grouped counts matched. The actual historical report data yielded M4A1 23/74, AK-47 13/95, AUG 0/2 and P90 3/16 hits/shots, buy-band wins of 0/1, 4/6 and 4/9, and Tom's latest map rating change of +0.17.
- Release solution build and all 36 focused backend tests passed. Confirmed the live historical API uses v12, and exercised the actual frontend report calculations against the resulting data. Browser visual acceptance was not performed. The game server stopped and all three existing practice plugins were restored. No further match is needed for this capture.

### 2026-12-19 — Broader stability acceptance

- Owner authorized creation of the isolated `corleonmatch_test` database in the existing Aspire PostgreSQL instance. The normal tournament database was used only through the authorized tournament API. The complete backend/integration suite initially passed 184/185; the real-demo recovery fixture defaulted to an absent Ubuntu WSL distribution. Corrected the fixture to use the configured test distribution and reran successfully (185/185). Frontend report, statistics and rendering checks passed (24/24).
- Started a ten-bot tournament on Inferno and Nuke with normal starting money, four rounds per map and mandatory per-map warmup. Invalid test warmup configuration was rejected correctly; corrected the upcoming tournament through its update API. The Web control panel now explains the existing per-map warmup prerequisite for incompatible configurations.
- Pause was confirmed live, but the first resume returned `AgentOperationFailed` without a server command or operational error. The next resume succeeded. `ExecuteAsync` previously returned false whenever a periodic status poll owned its semaphore; it now marks the operation busy and waits for synchronization with a ten-second bound. Release build passed. Live confirmation of the corrected Agent requires loading the new executable after the ongoing test finishes.
- Inferno completed 2–2, uploaded and analyzed successfully under v12, including the pause/resume and halftime switch. All ten players had firearm, purchase and spatial coverage. Independently matched 369 discharges/173 enemy-hit discharges, $60,650 in debits and categorized spending, four opening kill/death pairs and 1,569 spatial observations. The Agent transitioned to Nuke, acquired the ten bots for warmup, and started official play through its normal controls.
- The consecutive ten-bot tournament `ab3474cd-aa6a-4657-9bce-94b88d1d986b` completed Nuke 4–0 and the overall run completed automatically. Both v12 map revisions succeeded. Nuke matched 478 discharges/148 enemy-hit discharges, $52,750 in debits and categorized spending, four opening kill/death pairs and 2,085 spatial observations for all ten players. The owned game server logged exit code -1 after the completed shutdown; the Agent retained the completed state and both uploaded captures.
- With owner approval, restarted only the idle Agent using the Debug build and the configured launch-profile API endpoint; Web and AppHost process IDs remained unchanged. In a separate two-bot Dust II match, the revised command gate passed eight successive pause/resume cycles (16/16 acknowledged operations), with the live run reporting Paused and Live respectively after each command. No operator retry was needed.
- The pause/resume tournament `a85633f2-a0c8-44f5-8a32-ecc6109a30ac` finished 1–1, uploaded and analyzed successfully under v12. All live report data reconciled: $1,300 categorized debits, 16 firearm discharges/nine enemy-hit discharges, one opening kill/death pair, and 228 spatial observations. Verified both preceding maps and this map through the actual API and retained native captures. All 24 frontend report/statistics/rendering tests, frontend build and lint, and Release solution build passed. Existing frontend bundle-size warning remains.
- Windows Application Error records confirmed the Nuke shutdown warning as an access violation (`0xc0000005`) in `sourcemod.2.css.dll` after the scored map and recording completed. The application retained both analysis revisions and completed the next tournament. This is a remaining native shutdown observation; its cause has not been isolated. All test servers stopped, practice plugins restored, and the restarted Agent reattached to the original Visual Studio debugging session without restarting Web or AppHost. No ongoing tournament remained.

### Open native defect — SourceMod fault during dedicated-server shutdown

- Status: open for further investigation. On 2026-12-19 at 20:56:19 local time, Windows Application Error event 1000 recorded `srcds_win64.exe` faulting in `sourcemod.2.css.dll` version `1.12.0.7264`, exception `0xc0000005` (access violation). The Agent observed exit code `-1` after its shutdown request.
- Reproduction context: ten-bot tournament `ab3474cd-aa6a-4657-9bce-94b88d1d986b`, run `cd3a7010-a941-4fbb-bf1e-67e0f3153264`, second map `de_nuke`, map match `e3758e4f-4fb9-495b-8ebe-8d1a7df7dfe3`. CorleonMatch plugin 1.3.6, official result 4–0, practice plugins temporarily set aside. The capture was finalized before the shutdown fault; analysis revision `efd3f748-d8ed-42ef-9ead-e8425e351215` succeeded and its raw counts reconciled. The next tournament also completed.
- Investigation: reproduce on an isolated server with the same game and SourceMod versions, capture Windows Error Reporting crash dumps and the final native/Agent logs, and obtain a symbolic stack trace around SourceMod and plugin teardown. Compare graceful shutdown with the CorleonMatch plugin loaded and with a minimal plugin set, then isolate extensions and hooks one change at a time. Preserve original match captures. Earlier isolated shutdown testing observed a separate `0xc0000374` heap-corruption exit; any relationship to this access violation remains unverified.
- Acceptance: the server exits cleanly after completed and interrupted matches, repeated map transitions and subsequent tournaments remain operational, and capture finalization and ownership release remain intact. Root cause and corrective action remain pending.

### 2026-12-19 — Human-and-bot tournament acceptance

- Owner completed Operation Winter Watchtower (`028beb35-0ab8-43fe-94be-98982ac61f3f`), run `0377a9be-1a38-4ce4-a94f-5c4024766c83`. One human and nine bots played eight eligible rounds on Inferno (Alpha 6–2) and Mirage (Alpha 7–1), with the run completing normally. Both v12 analyses succeeded and the historical API returned both maps with complete rating, firearm, purchase and spatial evidence for all ten players.
- Independently compared the retained official captures with the saved reports. All eight manifest-listed files passed byte length and SHA-256 checks. Inferno matched 907 shots/261 enemy-hit shots, $153,550 in categorized debits, 4,516 spatial observations and eight opening duel pairs. Mirage matched 805/277, $135,750, 3,418 observations and eight opening duel pairs. The human player recorded 30 kills, five deaths, 77 enemy-hit shots in 229 firearm discharges and eight opening wins without an opening death. No clutch attempt was recorded for that player.
- The SourceMod native shutdown access violation recurred in Windows Application Error at 21:31:23 local time after Mirage's capture was saved. Both analyses and historical results were retained; this confirms the open shutdown defect remains reproducible without a loss of completed tournament evidence. Read-only verification; no reprocessing, runtime restart or tournament data changes performed.

- Isolated shutdown step resumed-production-baseline (2026-12-20 00:43:47 local): mode=full, SourceTV=1, DHooks preload=False, exit=0xc0000005, expected runtime verified=False, accepted=False. Evidence: `artifacts/shutdown-isolation-20261220/resumed-production-baseline/`.

- Isolated shutdown step resumed-preload-dhooks (2026-12-20 00:44:01 local): mode=full, SourceTV=1, DHooks preload=True, exit=0xc0000005, expected runtime verified=False, accepted=False. Evidence: `artifacts/shutdown-isolation-20261220/resumed-preload-dhooks/`.

- Isolated shutdown step resumed-stock-reverse-order (2026-12-20 00:45:01 local): mode=no-corleon, SourceTV=1, DHooks preload=False, exit=0xc0000374, expected runtime verified=True, accepted=False. Evidence: `artifacts/shutdown-isolation-20261220/resumed-stock-reverse-order/`.

- Isolated shutdown step vendor-1-13-full (2026-12-20 00:46:29 local): mode=full, SourceTV=1, DHooks preload=False, exit=0xc0000374, expected runtime verified=True, accepted=False. Evidence: `artifacts/shutdown-isolation-20261220/vendor-1-13-full/`.

- Isolated shutdown step vendor-1-13-control (2026-12-20 00:47:00 local): mode=no-corleon, SourceTV=1, DHooks preload=False, exit=0x0, expected runtime verified=True, accepted=True. Evidence: `artifacts/shutdown-isolation-20261220/vendor-1-13-control/`.

- Isolated shutdown step vendor-1-13-extension-control: incomplete (TimeoutExpired); inspect saved failure/process files. No acceptance claimed.


### 2026-12-20 — Agent tournament header polish

- Moved the copyable connection instruction immediately after the phase badge, allowing the metadata row to wrap when needed. The tournament title now has the full available header width.
- Gave the connection and Attendance controls a compact borderless style, subtle surface hover, pressed state and visible keyboard focus. Attendance now fits its navigation row and both controls honor content padding. Existing copy and attendance commands are preserved.
- Validation: Release solution build passed with zero warnings/errors; git diff --check passed. Debug build was blocked by output files locked by the running Agent/Web and Visual Studio. Existing processes were preserved. Live visual, hover and clipboard acceptance remain unverified; the running Agent requires reload to display the change.


### 2026-12-20 — Consistent Agent action buttons

- Standardized all six tournament controls with 13-pixel outline icons, 11-pixel semibold labels, matching icon spacing and vertical alignment. Added reset, launch/join and recovery icons using the existing icon resources. Shared local styles keep typography and icon dimensions consistent; the primary start action retains its established accent. Commands and enabled states are unchanged.
- Validation: Release solution build passed with zero warnings/errors; git diff --check passed. Live visual acceptance remains unverified; reload the Agent to display the updated controls.


### 2026-12-20 — Replace Agent status placeholders with operational values

- Audited all Agent views and view models. Preserved the existing cards and connected Result Cache to the selected run’s preserved capture manifests, actual file sizes and missing/changed-file detection. Uploads now displays transport bytes for the current file, an awaiting-receipt state, confirmed file counts restored from scoped durable receipts, and deferred/idle/unavailable states. Sending all bytes does not report a confirmed upload. Scope checks isolate queue status by backend, account, storage and run.
- Last Sync now shows its actual synchronization state beneath the existing fetch timestamp. Server and SourceTV cards derive idle/start/live/recording values from coordinator evidence, including clearing recording status when inactive. Disk capacity and capture status refresh locally every five seconds without network polling. Replaced dash-only identity/map/phase fallbacks with explicit unavailable or unselected states. Added English/Persian telemetry copy and localized byte, percent and time formatting. Removed a duplicate translation dictionary key that could prevent localization initialization.
- Validation: Release solution build passed with zero warnings/errors; an isolated WPF-capable verification harness passed 22 checks for idle/new-run states, local capture counts, receipt restoration without network, run/account isolation, measured progress versus confirmation, deferred state, changed files, unavailable storage, server/recording transitions, disk/sync values, transport byte preservation, cancellation and Persian formatting. Harness: artifacts/agent-telemetry-check/. No new test framework or external infrastructure was used. Source audit found no remaining sample-value, dash-only or Not monitored indicators in views/view models. git diff --check passed.
- Remaining verification: live visual acceptance and a real HTTP upload with the updated executable have not been performed. The running Agent/Web/debugging sessions were preserved; reload the Agent to use the changes. No commit, push or persistent tournament-data changes.


### 2026-12-20 — Correct read-only upload progress binding

- Fixed the runtime exception when opening the tournament screen: WPF RangeBase.Value defaults to two-way binding, while TransferStatusViewModel.Progress has a private setter. Set the upload progress binding explicitly to OneWay, along with its read-only indeterminate state. Other new telemetry bindings target display-only TextBlock/ToolTip properties.
- Extended the isolated harness to construct and lay out the compiled TournamentView with its actual theme resources, assert its progress binding mode and verify that a source progress change reaches the rendered ProgressBar. All 24 checks passed. Release solution build passed with zero warnings/errors; git diff --check passed. Existing running processes were preserved.


### 2026-12-20 — Stabilize official-start readiness during warmup combat

- Owner observed Start Match repeatedly enabling/disabling; the absent-human start block worked as intended. Source inspection identified simultaneous current-life checks for every required player, including bots, so normal warmup deaths revoked readiness. Owner authorized the correction.
- Plugin 1.3.10 now records each current client’s valid spawn on its assigned team during this warmup, independently of alive/dead state. Readiness survives warmup deaths and clears on disconnect, client-slot reuse, roster-slot change, team change, exclusion, map/config reload and a fresh warmup. The authoritative cm_start operation uses the same rule and still requires both logical teams, all required connected members and SourceTV. Official play retains its normal round restart.
- Agent status snapshots carry a separate nullable ready field. Start controls and command execution require explicit server readiness, correct identity/team and existing snapshot freshness. Older plugins without the field fail closed instead of guessing readiness from alive state. Updated the existing operating guide.
- Validation: 44 AgentPresentationTests passed, including repeated death/respawn stability, unready/missing readiness rejection, legacy-plugin rejection, wrong-team/missing-player rejection and attendance handling. SourcePawn 1.12.0.7264 compilation passed without diagnostics; Release solution build passed with zero warnings/errors; git diff --check passed. The compiler was found in the preserved SourceMod backup after the selected game installation path did not contain it.
- Live acceptance remains pending: load the updated Agent and bundled plugin in a fresh server session, join/spawn during warmup, observe readiness through deaths, then verify disconnect/rejoin and official start. Existing running processes and active warmup were preserved; no installed runtime plugin replacement, commit or push.


### 2026-12-20 — Disabled Start after reset: deployed plugin mismatch

- Owner reported Start Match remained disabled after an in-place reset. Read-only inspection found the current run in Warmup on Dust II, zero scores, ten connected player rows and no exclusions. This alone does not establish per-player readiness.
- Confirmed the source and Debug Agent bundled plugin are byte-identical to the newly compiled 1.3.10 artifact, while the selected installation E:/Counter-Strike Source still contains a different, earlier corleon_match.smx (23:38 versus bundled 23:53 local modification time). Reset uses changelevel and does not run InstallPluginAsync; the newer Agent requires explicit ready evidence absent from the older protocol. Repeating Reset cannot install the corrected plugin.
- Operational next step: finish/abort this disposable test through normal controls, allow the owned dedicated server to stop, and start a fresh test with the updated Agent so normal startup installs the matching plugin. Existing processes were not stopped and runtime files were not replaced. Live 1.3.10 readiness acceptance remains pending.


### 2026-12-20 — Owner accepted warmup readiness and recovery

- [x] Missing required human blocks official start before joining warmup.
- [x] Owner reports Recover resolved the disabled Start Match state after reset. This supersedes the earlier recommendation that a fresh tournament was necessary; the exact recovery transition was not independently inspected.
- [x] Owner confirms Start Match remains enabled through warmup deaths and respawns.
- [x] Owner confirms disconnect disables Start Match, and reconnecting/spawning restores it.
- Warmup start-readiness acceptance is complete for these owner-tested behaviors. This does not close separate attendance/withdrawal, live-play reset, map-transition, reporting or native-shutdown acceptance. No runtime changes, commit or push in this update.


### 2026-12-20 — Attendance action styling and themed scrolling

- Owner requested consistent Attendance action styling and reuse of the existing themed scrollbars. Replaced the oversized padding-ignoring actions with 28-pixel buttons, 11-pixel semibold labels, 13-pixel pause/restore outline icons, aligned action-column widths, effective padding, restrained hover and keyboard-focus states. Attendance labels retain localization and commands.
- Attendance now uses the existing SlimScrollViewer/SlimVerticalScrollBar theme used by rosters, logs and dropdowns. Source audit confirms all explicit Agent ScrollViewer controls use this theme; the status tournament list has scrolling disabled. No replacement scrollbar theme introduced.
- Validation: Release solution build passed with zero warnings/errors; the existing 24-check isolated telemetry/compiled-view harness passed; git diff --check passed. Live popup visual acceptance and the pending warmup absence/restore test remain unverified. Existing processes were preserved; no commit/push.


### 2026-12-21 — Last-human absence blocked by suspended bot replenishment

- Failed live acceptance: owner marked themselves absent while disconnected but Start Match remained disabled. Persisted state and a read-only cm_status query confirmed Warmup, zero connected roster players, zero scores and one effective/requested absence. Logs showed all bots removed after the last human left (Punting bot, server is hibernating); the absence command itself was confirmed.
- Source cause: OnClientDisconnect sets waitForHuman, and Tick previously returned unconditionally while it remained set. Changing attendance did not release this wait, so no remaining bots could reconnect or become ready. Plugin 1.3.11 now releases that wait once every human roster member is effectively absent, allowing the existing roster bot creation path to resume. A disconnected required human still retains the wait; readiness and both-team checks remain enforced.
- Runtime inspection queried only the selected server’s hibernation/bot variables and status, resolving its private RCON credential in memory without printing it. This game build has no sv_hibernate_when_empty command; no guessed cvar configuration was added. No runtime commands, attendance, plugin installation, current map or processes were mutated by this investigation.
- Validation: SourcePawn 1.12.0.7264 compilation passed without diagnostics; Release solution build passed with zero warnings/errors; git diff --check passed. Native bot repopulation after the last-human absence remains pending live acceptance with plugin 1.3.11. Current installed plugin was preserved. The warmup absence/restore test remains open.


### 2026-12-21 — Owner reports warmup attendance test working

- [x] After the last-human absence diagnosis/correction and supplied retest steps, owner reports that it works. Record owner acceptance of the warmup absence/start-readiness behavior. The exact executed sequence, use of the spectator workaround versus a refreshed 1.3.11 server, and installed runtime version were not independently confirmed; do not treat this report alone as proof of disconnected-only bot repopulation under 1.3.11.
- Next acceptance test: temporary exclusion and restoration during official play, effective at round boundaries with the same logical team and continued scoring. Separate reset, withdrawal, transition and report checks remain open. No runtime changes in this update.


### 2026-12-21 — Start Match native crash; recovery safely blocked

- Failed live acceptance during transition from warmup to official play, before the mid-match absence test could begin. Owner clicked Start Match and srcds_win64.exe PID 33324 exited -1 at 00:10:25 local. Windows Application Error confirms sourcemod.2.css.dll 1.12.0.7264, access violation 0xc0000005, offset 0x173f1. This matches the earlier fault location, but does not establish an identical cause. The new occurrence is at official start, not a confirmed shutdown.
- Run 7e0cfece-31ac-4217-b206-cad5ab01eb93 remains interrupted on Dust II, map index 0, 0–0. Protected checkpoint records OfficialStartMapIndex=0, LastEvidence=Interrupted and LastServerEvidence=Warmup. The Agent persisted the start intent before sending cm_start and lost the RCON connection without confirming Live. Recovery deliberately rejects this ambiguous-start condition. No start marker/checkpoint was cleared, no recovery guard was relaxed and no automatic restart or data reset was performed.
- Agent preserved interrupted logs locally and reports incomplete capture with zero verified official rounds. No demo is listed in the latest interrupted manifest; this does not prove that the start command never executed. Current selected-installation, Debug-bundled and source plugin binary hashes match the compiled 1.3.11 artifact, excluding the previous old-plugin mismatch for this occurrence.
- Preserved the native crash dump, Windows event, current Agent log and exact plugin source/binary under ignored artifacts/start-match-crash-20261221-001025/. Original dump remains at LocalAppData/CrashDumps/srcds_win64.exe.33324.dmp (42,467,942 bytes). Dedicated server is no longer running; Agent remains open. No matching native debugger is currently available through the checked debugger path/commands. Native stack/root cause and a corrective fix remain pending.
- Mid-match attendance/return acceptance is blocked, not passed. Diagnose the native start crash before another official-start attempt; any abandonment/restart of this attempted map must preserve its evidence and use explicit supported operator action.


### 2026-12-21 — Owner accepts subsequent short-tournament attendance flow

- Owner created a subsequent four-round tournament, requested absence in round one, later restored participation after additional rounds, rejoined the team while dead, and observed the next map load. Exact round-boundary timing was unclear to the owner. Owner considers the flow acceptable.
- [x] Mid-match absence/restore controls and subsequent team admission accepted by owner for this short run; play continued and the map transitioned. This updates the earlier blocked attendance acceptance with the subsequent owner report.
- [ ] Return spawning at the next round boundary remains unverified: the report does not establish whether the player joined during an already active round, whether a full later round began while they remained dead, or whether the map ended before another spawn opportunity. Do not record this as proven correct spawning or a confirmed new spawn defect.
- This acceptance does not resolve the separately captured native start/shutdown crash or verify participation-derived reporting. No runtime inspection, restart or application changes were performed for this update. Next independent manual check: pause/resume during official play without resetting scores.


### 2026-12-21 — Owner passed Pause / Resume acceptance

- [x] Owner reports the supplied official-play Pause / Resume test passed: pause stops gameplay and the round timer with Paused status; resume continues the same game state without resetting scores, repeated for two cycles. Owner-reported acceptance; no independent runtime inspection performed in this update.
- Next manual test: connected-client warmup Reset, confirming the same map returns to fresh warmup, zero scores, stopped recording and usable readiness/start controls. Perform on a disposable test map because Reset abandons its current attempt. The earlier native crash remains unresolved.


### 2026-12-21 — Owner passed warmup and official-play Reset

- [x] Owner reports Reset works correctly during both warmup and official play. Record acceptance of those two operating modes; this supersedes their previously pending connected-client reset acceptance. No independent runtime inspection performed in this update.
- Completed-map preservation across a subsequent-map reset remains a separate check, along with exclusion of abandoned attempts from final reports. The previously captured native start/shutdown crash is not resolved by these successful resets.
- Next manual test: complete map one, record its score, reset map two during warmup, and confirm map one remains intact while only map two returns to fresh warmup.


### 2026-12-21 — Owner passed completed-map preservation across Reset

- [x] In response to the map-one preservation/map-two reset checklist, owner reports this was already tested and is correct. Map one included the owner’s absence. Record completed-map preservation as owner-accepted; no independent runtime inspection performed.
- This confirms preservation behavior, not correctness of participation statistics for the absent player. Participation-derived reporting and abandoned-attempt exclusion remain separate verification items.
- Next manual test: permanently withdraw a bot through Web Participants during warmup; confirm the bot leaves, no longer blocks readiness, and remaining team assignments are preserved. Use a disposable participant because withdrawal is permanent rather than temporary attendance.


### 2026-12-21 — Fix participant withdrawal button navigating to profile

- Failed live withdrawal acceptance: owner reports the Web remove button navigates instead of opening confirmation. Source cause: the button was supplied through PlayerIdentity.trailing and rendered inside its profile Link.
- Moved the remove button beside the player link in the existing participant row and set type=button. Name/avatar/status retain profile navigation; the independent remove action opens the existing confirmation dialog. No event-cancellation workaround or shared-component redesign.
- Validation: frontend production build with strict TypeScript checking passed; npm run lint and git diff --check passed. Existing large-bundle warning remains. Browser interaction and actual withdrawal/server reconciliation remain pending owner retest; no participant was removed by this change.


### 2026-12-21 — Theme portal-based confirmation dialogs

- Owner confirms the participant action functions after the link fix, but its confirmation appears white. Source cause: the dark theme class existed on the page layout; Radix portals mount under body outside that subtree, inheriting the light root tokens.
- Applied the existing dark/scheme-dark classes to the HTML document root so dialogs and other portals inherit the approved theme. Preserved all theme tokens and generated primitives. The withdrawal dialog also receives the current localized text direction.
- Frontend production build with strict type checking, lint and git diff --check passed; existing bundle-size warning remains. Browser theme acceptance remains pending a full page refresh. No participant or tournament data changed.


### 2026-12-21 — Warmup unassigned-bot replacement loop after withdrawal

- Owner observed nonstop bot join/kick messages and a rising native CT scoreboard during warmup. Read-only inspection of run 8b6b7a28-557d-4624-9e82-160bc0f0eb8d, Mirage map index 1, confirmed plugin 1.3.11 in Warmup, official score 0–0, eight admitted bots plus the owner, and corleon-bot-05 effectively/requestedly absent. Engine bot_quota remained 9 in normal mode. Each excluded-slot replacement was rejected as Unassigned tournament bot and automatically recreated.
- Corrected the live transient quota to 8 only after verifying the expected run/map, Warmup/non-recording state and exactly eight admitted bots. Subsequent inspection confirmed quota stayed 8, admitted bot user IDs/serials remained unchanged, and the join/kick spam ceased. No reset, plugin reload, server restart, official-start request or tournament-data mutation was performed. Existing scores/captures were preserved.
- Plugin 1.3.12 synchronizes engine quota after exclusions and bot disconnects, rejects surplus bots with a corrected quota, and reconciles quota before roster replenishment. One pending admission is reserved; bulk roster initialization and last-required-human waiting are protected from quota callbacks.
- The current game exposes mp_ignore_round_win_conditions and it was 0 in warmup. Added phase-scoped native warmup win suppression after the initial Game Commencing transition, normal win-condition restoration at load/start/stop, and native warmup score zeroing. The owner-reported native HUD score was not independently read; official application scores were verified 0–0. No win-condition cvar was changed on the running older plugin because it lacks the corresponding official-start restoration.
- Validation: SourcePawn 1.12.0.7264 compilation passed without diagnostics, 44 AgentPresentationTests passed, Release solution build passed with zero warnings/errors, and git diff --check passed. Live quota repair verified; automatic quota reconciliation and native score suppression in 1.3.12 still require live acceptance after normal deployment. The separate native SourceMod crash remains unresolved.


### 2026-12-21 — Routine uploads accepted; disrupted-run acceptance remains

- [x] Owner reports ordinary uploads have succeeded repeatedly and need no repeated basic upload acceptance. This is owner-reported acceptance of the normal upload path.
- Remaining completion/report check targets the existing disrupted tournament with resets, temporary absences/returns, withdrawal and recovery, rather than a new clean tournament. Verify only final eligible map attempts are uploaded/analyzed as completed results; abandoned/interrupted attempts remain preserved without duplicate scores or statistics. Compare participation and completed-map preservation against retained evidence, not memory of fast round transitions. No new outcome or disrupted-run success is established by this update.


### 2026-12-21 — Owner accepts disrupted-tournament completion and results

- [x] In response to the disrupted-run completion/upload/report checklist, owner reports that this also passes. Record owner-reported acceptance of final completion/results after resets and attendance/withdrawal/recovery activity. No independent API/capture audit performed in this update; do not treat this acceptance as independently reconciled participation, awards or abandoned-attempt accounting.
- Remaining technical follow-up: compare retained captures and attempt history against persisted reports, including absent rounds and the withdrawn bot. The earlier native SourceMod crash and unverified deployment of the automatic 1.3.12 quota/score correction remain separate open items.
- Next manual test: reprocess this completed tournament, verify busy/spinner/disabled behavior, and ensure the resulting reports retain the same map count and scores without duplicates.


### 2026-12-21 — Owner passed reprocessing interaction and duplicate prevention

- [x] Owner reports the completed-tournament reprocessing checklist passed: busy spinner/disabled state prevents another submission, availability returns after analysis, and map counts/scores remain unchanged without duplicate results. Owner-reported acceptance; no independent capture/API comparison performed in this update.
- Next manual check: dashboard populated state and English/Persian layout using the newly completed results. The native crash, 1.3.12 automatic quota/native-score live acceptance, and independent disrupted-run report reconciliation remain separate open items.


### 2026-12-21 — Correct dashboard summary placeholder/loading states

- Dashboard language/populated-state acceptance exposed misleading Awaiting data footers and empty bars despite loaded player counts, active tournaments and personal win rate. Source cause: DashboardStatCard always rendered an unwired optional growth placeholder and a zero-valued bar when progress was absent. These were not actual query loading indicators.
- Preserved all summary cards and their live values. Removed the unsupported growth footer and fabricated count bars; percentage bars now render only from actual win-rate/readiness values, including verified zero. Pending/error messages follow the relevant dashboard/history query. Readiness without a next tournament explicitly says No upcoming tournament; personal win rate without eligible completed maps says No completed maps. Added matching English/Persian strings. Backend readiness currently refers to the upcoming tournament, not an already completed tournament.
- Validation: frontend production build with strict TypeScript checking, lint and git diff --check passed; existing bundle-size warning remains. Browser populated/empty/error and language acceptance remain pending owner retest. No API/data or approved theme changes.


### 2026-12-21 — Persian badges, banner, tooltips and player-name alignment

- Owner supplied five Persian presentation findings. Added one shared BotBadge atom with non-shrinking/no-wrap layout and Persian-safe line height/padding, reused across player lists and tournament participant badges. Preserved the existing translated bot label.
- PlayerIdentity and the player profile heading now keep locale-based text alignment while isolating the unchanged player name in bdi dir=auto, so Latin names remain readable without moving to the opposite edge of RTL rows/banners. Isolated Alpha/Bravo within localized team headings.
- Dashboard banner text restores correct RTL alignment while retaining the approved artwork and English branding direction. Replaced the corrupted Persian description with مرکز مدیریت و برگزاری مسابقات.
- Added a shared localized chart-tooltip wrapper and used it across dashboard, tournament statistics, player progression and report charts. Tooltips inherit the selected language direction independently of the charts’ deliberate LTR plotting coordinates; generated shadcn primitives remain unchanged.
- Validation: frontend strict TypeScript/production build and lint passed; git diff --check passed. The first rendering-suite invocation failed because STATISTICS_RENDER_REPORT was unset (two passed/four skipped). Re-ran using the retained real first-tournament-v13 report and category-v14 historical rows: four rendering tests passed, zero failed, three telemetry-fixture-specific tests skipped. Existing large-bundle warning remains. Browser visual verification of glyph clearance, alignment and hover tooltips in both languages remains pending owner retest. No data, identities, assets, palette or API contracts changed.


### 2026-12-21 — Implement editable, persistent profile pictures

- Owner reported the profile picture control was disabled and requested an avatar-mounted edit button, file selection preview and persistence after Save/refresh. Replaced the exposed disabled file input with an accessible pencil button on the avatar and a hidden PNG/JPEG/WebP picker. Selection previews through a temporary object URL; Save uses the existing personal-profile update operation. Pending saves block repeated submissions/selection and report failures. Preview URLs are released when replaced, saved or unmounted. Added English/Persian copy and logical overlay positioning. Settings and the profile banner now display the persisted image URL.
- Extended the existing profile update contract with optional base64 image bytes, capped its HTTP request at 3 MiB and validated decoded uploads at 2 MiB with PNG/JPEG/static-WebP header/dimension checks (maximum 4096 × 4096). Existing self/users.manage checks and antiforgery remain enforced. The existing AvatarObjectKey stores an immutable private object reference; a new private avatar bucket uses the existing MinIO configuration. Profile metadata exposes an authorized same-origin image URL with a changing version. GET enforces the same visibility policy and sends the detected image type with nosniff/no-store. Failed storage does not replace the saved reference. Old objects are retained; no automatic deletion or schema migration.
- Regenerated OpenAPI/Orval models and image query/hooks; documented the image response as binary and taught the common transport to return Blob for image responses. Added Visual Studio Players.http requests for saving/reloading/retrieving an image, obsolete versions, missing/bot avatars and CSRF/invalid-content expectations. Existing generated primitives, assets and theme were preserved.
- Verification: seven focused avatar tests passed, including validation boundaries and real PostgreSQL corleonmatch_test + existing local MinIO persistence across fresh scopes, replacement/version changes, omission preserving the image, storage failure preserving the prior reference and anonymous/unrelated-user denial. A broader account run passed eight and failed two: existing game-admission test encountered IX_TournamentRun_ActiveSlot conflict in the populated test database; Telegram poll test failed its readiness assertion. Those failures were not resolved or represented as a full-suite pass. Only isolated test accounts/objects were created; normal user/tournament data was not modified.
- Release solution build passed with zero warnings/errors; frontend strict TypeScript/production build and lint passed; npm run api:generate and explicit api:check passed. Existing frontend bundle-size and offline-export missing-wwwroot warnings remain. Initial lint warnings from the image URL effect/helper export were corrected. git diff --check passed. Live browser file-picker/preview/save/refresh acceptance and HTTP execution remain pending a rebuild/restart of the running Web application; the existing debugging processes were preserved. No commit/push.

### 2026-12-21 — Reuse saved player avatars across Web

- Shared player identities now display saved profile pictures in the directory, tournament participants/teams/statistics, dashboard leaders and reports. The signed-in account header also uses the saved picture, and profile/settings retain their saved-image behavior. Existing two-letter initials remain the fallback for absent or failed images; no unrelated icons were replaced.
- Added optional avatar URLs to the existing player catalog using one bulk Identity lookup. The authenticated layout loads that authorized catalog once; shared rows observe its React Query cache without individual profile requests. The current user's header reads the existing self-profile query. Existing save invalidation refreshes both catalog and profile metadata. Preserved permissions, private storage, theme and unrelated changes.
- Verification: frontend production build/typecheck and lint passed; explicit api:check passed after generation. Release solution build passed with zero warnings/errors. Seven focused avatar validation/persistence tests passed against the current local PostgreSQL test database and MinIO, including catalog URLs following replacement and bots retaining no picture. Rendering suite passed four tests (directory/profile/header images and initials included), with three unavailable telemetry-fixture tests skipped. Initial integration invocation used stale Aspire container addresses; refreshed discovery and reran successfully. Existing frontend bundle-size and offline-export missing-wwwroot warnings remain. Browser visual/save/refresh acceptance remains pending; running Web/debug sessions were preserved. No commit/push.

### 2026-12-21 — Tournament detail title follows locale alignment

- Moved automatic content direction from the tournament heading onto an isolated bdi around its name. The heading now inherits Persian RTL/English LTR alignment while preserving the name's original reading order.
- Frontend production build/typecheck and lint passed; existing bundle-size warning remains. Browser visual confirmation remains pending.

### 2026-12-21 — Owner passed profile-picture and tournament-title acceptance

- Owner reports the supplied acceptance checklist works: avatar selection previews immediately, Save persists through refresh, the saved image appears in the account header, player directory and tournament participant/team lists, and players without images retain initials. Persian tournament title alignment also passed the checklist. This is owner-reported browser acceptance, not an independent runtime inspection.
- Remaining follow-ups include live plugin 1.3.12 quota/native-score verification, next-round spawning after return from absence, independent disrupted-run capture/report reconciliation, and investigation of the native server crashes. These are not closed by the avatar/layout acceptance.

### 2026-12-21 — Phone access over the development LAN

- Owner requested phone access despite a changing PC IP. Kept relative browser API/realtime/avatar URLs and local infrastructure connections. Vite now binds to 0.0.0.0; Aspire's frontend endpoint is proxyless with matching public/target port 5173 and wildcard target host. No machine IP is embedded in configuration. A router DHCP reservation is recommended for a stable bookmark; changing IP otherwise only changes the browser address.
- README documents same-LAN phone access, AppHost restart, and Private/local-subnet firewall scope for TCP 5173. No firewall/router changes, data changes or process termination were performed.
- Release solution build passed with zero warnings/errors; frontend production build/typecheck and lint passed (existing bundle-size warning). An attempted separate Vite smoke instance was refused by its existing-project lock; preserved the active process. After the Vite config reload, requests via the PC's current LAN address to the existing Vite target port returned HTTP 200 for / and /api/auth/csrf. Fixed 5173 Aspire routing requires an AppHost restart; phone login, realtime and avatar acceptance remain unverified. No commit/push.

### 2026-12-21 — Mobile tournament-name controls

- Moved the EN/FA name-generation buttons into a shared row below the full-width name input on mobile. At the sm breakpoint and above, the input and buttons retain their inline layout; logical flow preserves English/Persian order.
- Frontend production build/typecheck and lint passed; existing bundle-size warning remains. Phone visual confirmation remains pending.

### 2026-12-21 — Responsive checkbox participant picker

- Replaced tournament editor team-card participant popovers with a centered desktop dialog and the existing shared bottom sheet below the sm breakpoint. Each player's checkbox adds/removes them from the current team while keeping the picker open. Existing other-team assignments are visible and disabled, preserving the previous rule that adding a participant does not silently move them between teams. Existing card removal controls remain available; read-only mode has no picker.
- Added player search, persisted avatars/initials, bot badges, an empty-search state, themed scrolling, keyboard-accessible native checkboxes and localized English/Persian titles/help. Team selection remains in the existing form state and is persisted by the existing tournament Save/Create operation.
- Frontend production build/typecheck and lint passed; existing bundle-size warning remains. Desktop/mobile browser selection, scrolling, focus and final Save/Create acceptance remain pending. No new dependency, API or data mutation. No commit/push.
- Also changed Persian friendly-fire copy to تیر به خودی, including the warmup label, per owner preference; build and lint passed for that wording change.

### 2026-12-21 — Separate mobile typography change after checkpoint commit

- Per owner instruction, committed the prior LAN/tournament-editor/localization work as 11be242 before any font-size changes. No push was requested or performed for that checkpoint.
- Applied mobile-only Tailwind font-token overrides at the HTML root below 640px, covering authenticated/anonymous pages, shared components and portaled dialogs/sheets in both languages. Standard xs/sm/base sizes become 11/12/14px and lg/xl/2xl/3xl/4xl become 16/18/20/24/28px at the normal browser root size. Small buttons follow the mobile text-sm token. Already-small fixed 10px chart/navigation/avatar labels remain unchanged. Kept the root rem unit/layout dimensions and desktop typography unchanged; text inputs/areas retain 16px on mobile to avoid iOS focus zoom.
- Uses only Tailwind utilities in index.html, without custom CSS, generated primitive edits or runtime viewport state. Frontend production build/typecheck and lint passed; existing bundle-size warning remains. Mobile visual/readability acceptance remains pending. Typography changes remain uncommitted for review.

### 2026-12-21 — Follow-up mobile inputs and profile banner

- Owner found mobile inputs still oversized. Replaced the earlier 16px input/textarea exception with the shared mobile text-sm size (12px at the normal root size), including tournament search and profile forms. This supersedes the earlier input-size decision; browser zoom behavior has not been independently retested.
- Reduced the profile-banner avatar from 80px to 48px on mobile, with smaller initials and spacing; preserved the desktop 96px avatar and original desktop typography/spacing.
- Frontend production build/typecheck and lint passed; existing bundle-size warning remains. Mobile visual acceptance remains pending. Changes remain uncommitted.

### 2026-12-21 — Compact chart axis gutters and Persian K/D

- Owner reported excessive chart space on the left on mobile. Numeric Y axes previously reserved Recharts' default 60px or fixed 24–72px regardless of the labels. Switched numeric axes in player progression, rankings/comparison/maps/economy reports, dashboard performance and tournament statistics to Recharts' supported automatic measured width. Removed redundant 4px left margins in report progression charts. Kept intentional weapon-name category-axis spacing, localized numbers and LTR plotting coordinates unchanged.
- Shortened the Persian reports.kd label from نسبت کشتار به مرگ to K/D, matching the existing profile/report labels.
- Frontend production build/typecheck and lint passed (existing bundle-size warning). Existing retained-report rendering suite passed four tests, with three telemetry-fixture-specific tests skipped. git diff --check passed. Actual phone/desktop axis-label clipping and plot-width visual acceptance remain pending. No commit/push.

### 2026-12-21 — Scroll crowded mobile bar charts within their cards

- Owner approved horizontal scrolling rather than shorter lists or a chart-orientation change. Added a shared ScrollableChartContainer molecule for vertical/grouped bars and the dashboard's mixed bar/line chart. Applied it to ranking performance, player combat comparison, map activity/side kills, spending history and dashboard performance. Category count and grouped-series count determine the minimum mobile plot width; the desktop layout remains fluid. Horizontal weapon bars retain their existing category layout because their categories run down the Y axis rather than crowding the X axis.
- Cards stay within the viewport, with themed horizontal scrollbars, keyboard-focusable scroll regions and localized swipe help only when the chart overflows. Width responds to filtering and resizing; fixed a stale swipe hint found when dense data was filtered to one category. Uses Tailwind utilities and an intrinsic SVG sizing spacer, preserving the generated ChartContainer primitive and avoiding inline styling/new dependencies.
- Browser smoke verification used an isolated temporary chart fixture because the in-app browser had no authenticated application session. At a 390px viewport, ten two-series categories produced a 952px chart inside a 324px scroller while document width remained 390px; horizontal scrolling reached 628px. One category returned to 324px with no hint or page overflow. At 1280px, the chart fit the 1214px card without a scrolling region. Restored browser sizing, closed the temporary tab and removed the fixture. Actual phone gestures/tooltips and authenticated-page visual acceptance remain pending.
- Frontend production build/typecheck and lint passed (existing bundle-size warning). Existing retained-report rendering suite passed four tests; three telemetry-fixture-specific tests skipped. No API/data changes, commit or push.

### 2026-12-21 — Simplify dashboard empty-readiness and win-rate copy

- Per owner request, the readiness summary shows only its existing dash when no upcoming tournament supplies a value; removed the redundant empty-state footer while preserving actual loading/error messages. Changed the Persian personal map win-rate label to درصد برد نقشه ها.
- Frontend production build/typecheck and lint passed; existing bundle-size warning remains. No commit/push.

### 2026-12-21 — Stack monthly-highlight cards on mobile

- Dashboard monthly-highlight cards now use one column below the sm breakpoint and retain three columns on larger screens. Loading/error text spans the available grid without creating implicit mobile columns.
- Frontend production build/typecheck and lint passed; existing bundle-size warning remains. Mobile visual acceptance remains pending. No commit/push.

### 2026-12-21 — Prepare single-PC in-game admission acceptance

- Owner proposed using the existing Agent solely for hosting, suppressing automatic account/game identity sync, temporarily unlinking their LAN game identity and manually connecting the same PC's CS:S client. Implemented an opt-in HostingOnly Agent launch profile using CORLEONMATCH_AUTO_LINK_GAME_IDENTITY=false. The shared sync method returns before reading/linking identities when disabled, covering startup, identity-change and reconnect paths; normal profile/default linking remain enabled. Startup logs identify disabled automatic linking. Hosting/control/upload synchronization remains active.
- Release solution build passed with zero warnings/errors. Backed up exactly one LanGame connected-account row for the existing scorleon account to ignored artifacts/game-link-one-pc/identity-before-20261221-031116.json; no linkage or match snapshot was deleted or altered. A fresh test tournament must be created after unlinking; historical frozen identities remain preserved.
- Owner explicitly authorized restarting Agent and preparing the test. Automatic approval review rejected the combined process stop/start command with only blocked-by-policy detail; no restart occurred. Inspected the existing minimized Agent through computer use and found its connection-check-failed screen. Owner then instructed not to use computer use and to ask them for desktop actions; no further computer use. Current Agent remains running with the original sync behavior, so unlink is deferred until the owner exits it and the hosting-only process is confirmed running.
- The configured localhost:5072 backend endpoint was unavailable during preparation; the running Web process listened on loopback port 20674. Confirm the reachable endpoint before restarting the test Agent. No server/game launch, account deletion, credential change, historical reprocessing, commit or push.

### 2026-12-21 — Single-PC admission test: targeted unlink completed

- Owner confirmed the Agent was closed and asked whether a reset was needed. No database or tournament reset is required. Read-only checks confirmed zero Agent/dedicated-server processes and a reachable backend at localhost:20674 (HTTP 200 for csrf).
- A hosting-only process launch was rejected by automatic approval review with only blocked-by-policy detail; no process was launched. Per owner direction, no computer use was performed in this follow-up. Owner must launch the built Release Agent with CORLEONMATCH_AUTO_LINK_GAME_IDENTITY=false and the reachable backend URL before testing.
- Executed the explicitly authorized targeted unlink against the existing development database, restricted to the backed-up row ID, user ID, original external ID, LanGame provider and SCORLEON account. Exactly one row was removed. Original JSON backup remains under artifacts/game-link-one-pc/identity-before-20261221-031116.json; a local result record was saved beside it. No user/account/password/session, Telegram linkage, historical match snapshot, tournament or report was reset or deleted.
- Next: owner launches hosting-only Agent and confirms the disabled-auto-link log, creates a fresh disposable tournament with self plus bots, starts warmup and manually connects through the CS:S console. Verify spectator/cancel, then successful login and assigned-team admission. Do not start the normal auto-linking profile before this acceptance; that would restore linkage and invalidate the unlinked-player test.

### 2026-12-21 — Profile-issued, one-time game-link codes replace the MOTD flow

- Owner's one-PC warmup test reached the account-linking MOTD but it was blank, with no usable inputs. This is failed acceptance of the embedded-panel flow, not successful admission. Owner then approved a code generated from the player's own profile action menu: popup, copyable !link CODE, immediate consumption after successful linking and a 20-minute expiry. This supersedes the earlier username/password-in-panel requirement. Owner is AFK and explicitly prohibited further computer use; no UI automation, process restart, live plugin replacement or current-tournament mutation was performed for this implementation.
- Added the self-only Link game account menu action and localized popup. Opening generates a fresh 24-character code; regeneration replaces earlier codes. The dialog offers a copyable command, local expiry time, automatic expired state and profile refresh to show successful linkage. Copy has a selection fallback on LAN browsers without Clipboard API support. Mutation data is not persisted; generating/copying errors are not presented as success. Existing account management and theme are preserved.
- New authorized issue/redeem operations use existing Identity token storage with only a SHA-256 verifier, separate UTC expiry date/time and security-stamp metadata; no schema migration or new runtime dependency. Issuance rechecks account state and participation grants. Redemption requires the owning authorized host, current Prepared/Warmup run, observed game ID, ready participant/team assignment, unique account linkage and unbound current/future roster snapshots. Shared admission binding preserves prior maps. Serializable transactions consume a code and bind the identity once; competing requests can receive conflict. Five failed attempts exhaust a per-run/map/game-ID window for 20 minutes, and security-stamp changes invalidate existing codes. Safe audit records contain no code.
- Operations plugin 1.3.13 replaces automatic panel prompts with profile-code instructions. It intercepts !link CODE and /link CODE without normal chat broadcasting, validates format and throttles submission. A small fixed-block FIPS 180-4 SHA-256 implementation converts the displayed code to its verifier before status/RCON relay; no plaintext code is emitted by the plugin's status or response messages. Startup self-checks cover the standard abc vector and a 24-character code-length vector. The Agent relays verifier plus its observed identity to the backend and acknowledges the same client serial/account/proof; existing roster synchronization admits the linked user. The legacy form endpoints and server command remain for compatibility, but are no longer used by the normal command flow.
- Verification: SourcePawn 1.12.0.7264 compilation passed without diagnostics. A normal Release solution build hit the running Agent apphost lock; preserved that process and verified the full solution in artifacts/game-link-build with zero warnings/errors. Frontend production build/typecheck and lint passed (existing bundle-size warning). OpenAPI/Orval generation and explicit api:check passed (existing offline-export missing-wwwroot warning). Forty-five focused PostgreSQL admission/Agent-presentation checks passed, including regeneration, 20-minute expiry, permission/host/roster/map denial, expired/stamp-invalid codes, attempt limits, simultaneous single consumption and prior-map preservation. Tests use dedicated schemas inside the existing local *_test database, preserving prior test runs. An initial concurrency test exposed EF's wrapped serialization-conflict exception; corrected the test's expected conflict handling and reran successfully. Initial test-only analyzer warnings were corrected. Existing real-report rendering tests passed four, with three telemetry-fixture-specific skips. No blanket full-suite pass is claimed.
- Added Visual Studio HTTP requests for issuance, CSRF/authorization and host redemption, and updated README with the new flow. Actual HTTP execution, popup/copy/expiry visuals, runtime hash self-check execution, chat suppression, Agent binding and team admission remain pending on the updated runtime. Current running Agent/server were not stopped or updated. When the owner returns, use a fresh server startup with matching Web/Agent/plugin and retain hosting-only mode for the one-PC unlinked test. No commit/push.
- Final follow-up: permanent HTTP client errors now clear the queued game request rather than being retried indefinitely; plugin requests have a bounded timeout. Clipboard fallback exceptions leave the command selected for manual copying. Recompiled plugin and rebuilt the isolated full solution with zero warnings/errors; final frontend build/lint and targeted code-persistence test passed after these changes. No runtime or computer-use action was taken.

### 2026-12-21 — Disabled Start Warmup after backend-origin change

- Owner reported all new-tournament controls disabled after launching hosting-only mode against localhost:5072. Logs showed a stopped previous server with its final acknowledgement pending, followed by checkpoint-owner/backend mismatch. The durable checkpoint retained http://localhost:20674 from the earlier temporary-port instruction; its cached foreign checkpoint blocked new operations, and the previous backend run still held ActiveSlot=1 in Interrupted at sequence 3, score 0–0.
- Confirmed no dedicated server was running. Used the Agent's existing protected session through the normal cookie-authenticated GET APIs at localhost:5072 to verify the exact same operator and run. The matching owner/run also existed in the existing development database. Preserved the original encrypted checkpoint in ignored artifacts/game-link-one-pc/checkpoint-origin-repair/current-before-20261221-040020.dat, then changed only its origin to http://localhost:5072, retaining stopped state, run/tournament IDs, report sequence and all evidence. Verified semantic equality of every other field and protected the replacement with the same Windows-user DPAPI mechanism. No database rows, scores, identities, tournaments or ownership rules were reset or altered.
- Agent restart is still required: the current process retains the earlier foreign checkpoint in memory. Normal recovery should publish the already-intended Stopped observation and release the old run through existing backend operations. If tray Exit refuses because the cached origin is foreign, the owner may need to end only the Agent process before relaunching; no dedicated server was running at inspection. No computer use, process termination or server start performed. Live release of the lock and new warmup remain pending owner restart.

### 2026-12-21 — Fix strict Wolverine generation for game-link codes

- Owner hit InvalidServiceLocationException on CreateGameLinkCode and requested a fix without resetting the Agent. Root cause: IGameLinkCodeService was registered in DI but omitted from Application's existing targeted AlwaysUseServiceLocationFor list. Its EF/Identity graph contains scoped framework factories, so Wolverine could not inline it under ServiceLocationPolicy.NotAllowed. Added only this interface to the existing opt-in list; did not relax the global policy or add IServiceProvider usage to application handlers.
- Earlier code-persistence tests invoked the service directly and therefore missed this production message-bus failure. Added GameLinkCodeHandlerGenerationTests using the real scoped EF-options/UserManager/store graph and Wolverine IMessageBus for both CreateGameLinkCode and RedeemGameLinkCode. It asserts the strict policy stays NotAllowed and both anonymous requests reach the expected authorization rejection instead of code-generation errors, with no database connection or listener.
- Regression test passed; full Release solution build in artifacts/game-link-build passed with zero warnings/errors. The corrected configuration runs at backend startup, so the Web/backend resource must reload before retrying the profile action. Agent, game server, checkpoints, identities, code state and tournament data were left untouched. Live HTTP retry remains pending that backend reload. No computer use, process termination, commit or push.

### 2026-12-21 — Pending game code traced to an older running Agent build

- Owner reported game chat remained at Checking your linking code / Please wait, following concern about Aspire reruns and single-instance behavior. Read-only inspection identified running Agent PID 33352 from src/CorleonMatch.Agent/bin/Release/net10.0-windows; its DLL contains OfferGameLinkPanelsAsync and lacks ProcessGameLinkCodesAsync. The validated artifacts/game-link-build Agent contains the new method. The plugin's accepted code is therefore queued against an old panel bridge. Launching another executable while that Agent remains running only activates the existing instance; it cannot hot-replace its code or change its launch environment.
- Current dedicated server PID 33572 remains running. Checkpoint run 46dc56fa-79b6-437f-b3b9-7f9200f3390d, tournament 9eec523f-bd61-4a57-900c-523a27d1d61b, origin localhost:5072, stopped=false, phase Prepared. Backed up its encrypted current.dat under artifacts/game-link-one-pc/agent-handoff/current-before-*.dat without modifying state. Reviewed normal recovery: validates server PID/start time/executable, reopens the existing RCON lease and reconciles the checkpoint. Disposing a server session does not terminate the engine. Normal tray Exit explicitly stops a hosted tournament, so it is unsuitable for a server-preserving build handoff.
- Added an Aspire-only Visual Studio solution launch profile, retaining the existing combined profile. JSON parsed successfully; git diff --check passed. README explains that Web-only resource restart does not launch Agent and that duplicate launches preserve the existing process/build/settings. No single-instance or ownership checks were weakened.
- No computer use, process termination, game/server command, backend mutation or tournament reset performed. Owner must authorize/perform the one-time Agent-only process handoff to the updated build while leaving the separate server process running, then verify actual recovery and retry a fresh profile code. A new tournament is not inherently required; same-server recovery is intended but remains unverified for this exact handoff. No commit/push.

### 2026-12-21 — Owner reports previous test aborted; updated Agent confirmed running

- Owner asked whether the assistant aborted the tournament and intends to create another test. No assistant abort/stop/reset operation was issued. Read-only logs show the old Agent's normal Agent exit requested sequence at 00:45:24 UTC after its dedicated server exited; current authenticated API reports the previous test tournament Aborted, run Stopped and inactive.
- Confirmed updated artifacts/game-link-build Agent PID 28064 running, with automatic LAN-game linking disabled and saved session restored against localhost:5072. No dedicated server is running and no active local checkpoint remains. The previous server-preserving handoff did not occur as intended; do not record recovery as passed. No runtime mutation or computer use performed in this check. Next owner test can use a fresh disposable tournament and a newly generated profile code.

### 2026-12-21 — Restore normal Agent behavior and prepare progress commit

- Owner requested normal Agent behavior, progress documentation, commit and push. Removed the temporary HostingOnly launch profile, environment-controlled auto-link suppression, and its startup log/guard. Normal automatic LAN-game identity synchronization is restored in source, including reconnect/identity notifications; an existing different linkage still requires the original confirmation. The temporary flag is no longer read, so stale shell values cannot disable sync in the new build. Retained the new code-based admission flow for players without an Agent.
- Restored Aspire + Agent as the first/default solution launch profile and kept Aspire only (keep Agent running) as the optional profile for Web development alongside a manually hosted server. README now documents normal identity sync, stable localhost:5072 origin, duplicate-instance behavior and tray Exit semantics instead of obsolete test-mode launch commands.
- A test server is still active (last observed PID 1224) with Agent PID 28064. Preserved both processes and current checkpoint, account linkage, captures and tournament data. The already-running test Agent retains its loaded session behavior; normal synchronization takes effect on its next safe launch using the normal profile/new build. Did not restart or abort the active test merely to apply this source change.
- Progress: profile-code issuance/replacement/20-minute expiry/single consumption, game verifier relay and Wolverine scoped-handler registration are implemented. The blank MOTD flow failed live acceptance; an older running Agent then blocked the first chat-code attempt. The updated Agent is now running, but no successful end-to-end code redemption/team-admission result has been reported, so that acceptance remains open. The server-preserving build handoff was not passed: logs showed a normal Agent exit and the previous test became Aborted/Stopped. Subsequent logs also showed a native server exit (-1) and recovery; native crash investigation remains open.
- Final verification: full Release solution build in artifacts/normal-agent-build passed with zero warnings/errors; explicit Orval api:check passed. Reused the current successful frontend production build/typecheck/lint and four real-report rendering passes (three telemetry-fixture skips). The expanded focused run passed 51 of 52 checks; existing SourceRconTests.ShiftedOwnedPortRequiresAuthenticationAndExpectedMap failed with Invalid RCON packet length. Its isolated rerun passed, without a source change. Record this as intermittent/unresolved, not an entirely clean expanded run. Earlier 45 focused code/Agent checks and the separate strict Wolverine handler-generation regression passed. No new runtime or computer-use action was performed.

### 2026-12-21 — Portable Agent distribution and release management

- Owner selected a self-contained Windows x64 executable with runtime UAC elevation, no installer or Windows startup registration, an authenticated header download menu replacing the inactive mail/notification buttons, administrator-only release upload and consent-based Agent updates.
- Implemented versioned publishing with embedded native runtime, SourceMod binary/gamedata, fonts and assets. The release supports a build-time HTTPS origin or first-launch server configuration. Release metadata and the latest executable are stored together in private MinIO with conditional writes and increasing versions. The Web validates the executable's PE version and records its SHA-256. The Agent checks for updates after sign-in while idle, confirms consent, verifies the downloaded size/hash/version and replaces/restarts its executable. Active owned tournaments defer replacement.
- Produced `artifacts/agent/releases/1.0.0/win-x64/CorleonMatch.Agent.exe` (92,088,838 bytes), the sole file in its release directory. SHA-256 `3FA5DA4C67E46D3E59D4003C62619422939551BAD48CCB7616E31057984531CC`. It is unsigned and has no baked-in deployment URL. Existing Web and Agent state was preserved; no release was uploaded to the normal release bucket.
- Verification: SourcePawn compiled successfully; Release solution build passed with zero warnings/errors; 44 focused Agent presentation tests passed. Orval generation/check, frontend production build/typecheck/lint and whitespace check passed (existing Vite large-chunk warning). The actual portable executable's version resource was read successfully in a Linux Web container. An isolated Wolverine/MinIO integration check passed for empty catalog/download, non-admin upload denial, executable/version mismatch rejection, publishing 1.0.0 then 1.0.1, downgrade rejection, latest metadata and exact downloaded SHA-256. The isolated test bucket was cleaned up.
- Pending acceptance: browser interaction with the administration flow and header menu against the running Web application, clean-PC portable launch with UAC and game/plugin installation, and user-approved executable replacement/restart. Added AgentReleases.http requests for HTTP verification. No source control commit or push.

### 2026-12-21 — Replace local application data with supplied production archive

- Owner explicitly requested replacing current data and removing the previous dataset. Restored CorleonMatch-production-20261221-172445Z.zip into the existing local development PostgreSQL and MinIO volumes. Preserved source, configuration, unrelated projects and the supplied archive. No commit or push.
- Verified all 27 manifest-listed files by length and SHA-256. Restored the custom-format dump transactionally into a temporary database, then replaced corleonmatch and removed the previous corleonmatch_test database. All 31 public tables have matching row counts and content digests before/after the database replacement. The supplied dataset includes 10 accounts, 20 player records, seven tournaments (four Completed and three Aborted), and four statistics snapshots. Kept every supplied record, including aborted tournaments.
- Restored exactly 25 objects across the Agent release, avatar and demo buckets; verified each downloaded object's SHA-256 and the exact bucket/key set. Removed 81 older objects. The archive does not include S3 metadata, so reconstructed SHA-256 metadata from the manifest and Agent version 1.0.1 from the supplied executable's version resource. Imported the supplied application key into the local ASP.NET key ring; retained other keys because this Windows-user key directory is shared with other applications.
- No Web, Agent or dedicated server was running during replacement. Docker Desktop was initially stopped and was started for the restore. Stopped the two manually started infrastructure containers afterwards so the next normal Aspire launch can own the volumes safely. No volumes were deleted. Verification details are in ignored artifacts/data-restore-20261221/restore-result.json.
- Data integrity checks passed. Application startup, browser sign-in, report rendering and production-to-development protected Telegram configuration interoperability remain unverified; no Telegram calls or live tournament actions were issued. No source/build changes were needed.

### 2026-12-21 — Deferred in-game profile presentation

- Owner requested recording both ideas for later; no implementation or runtime changes are authorized in this step.
- The account-username decision and implementation are recorded under “Account usernames in CS:S” above.
- In-game profile pictures: investigate showing CorleonMatch avatars in the native scoreboard on the owner's Steamless CS:S installation. No working server-only approach has been established. Standard Steam avatar retrieval is identity-based and does not accept an arbitrary CorleonMatch image URL; exact-client support and any client-side customization requirements remain to be assessed. Do not record feasibility or live acceptance as confirmed. Valve API: https://partner.steamgames.com/doc/api/ISteamFriends#GetSmallFriendAvatar.

## 2026-12-25 — RPT-NEW-01 tournament weapon body heatmap

Implemented on sina/body-heatmap after verifying a clean, pushed reporting branch and fast-forwarding local master to cd4fc95. Evidence supports recorded nonfatal and fatal native attacks with hitgroups; kill headshot flags are never used as all-hit distribution. New policy v18 retains per-round attacker/victim/weapon/region evidence in existing revision JSON, and the filtered authorized reporting API computes hits, effective HP and fractions. No migration, Agent/capture changes or persisted historical reprocessing was performed. SVG body reporting reuses the shared sticky report filter shell and has full English/Persian resources.

Independent original-source reconciliation passed 224 filtered scopes: Dust II 177 enemy hit events / 3066 HP, Inferno 191 / 3023 HP (four official rounds each). Focused backend tests 85/85; new frontend source/SVG/localization 3/3, statistics 3/3 and report-data 18/18; Release solution build, frontend typecheck/build/lint and explicit Orval drift check passed. Debug build was blocked by active Web/Agent/Visual Studio DLL locks, processes preserved. The broader existing source-render suite had an unrelated bot-directory expectation failure (two passed, one failed, four fixture skips); no unrelated fix was attempted. Existing bundle-size and offline WebRootPath warnings remain.

Owner requested no computer use or visual checks and will perform manual acceptance. Updated endpoint HTTP authorization/filter checks, deliberate historical persistent reprocessing, hover/touch/keyboard interaction, responsive sticky behavior and English/Persian RTL/LTR acceptance remain pending. See docs/project-roadmap.md and research/body-heatmap-evidence.md for exact status and repeatable offline verification. Original captures/revisions remain intact. Hits count recorded damage events, not bullets or accuracy; missing/legacy evidence remains unavailable.

## RPT-04 — Tactical map research checkpoint

On the owner-specified `sina/reporting-completion` branch, RPT-04.01 inventoried
actual local CS:S overview/BSP candidates and original historical evidence.
No calibrated tactical overlay or captured-map edition binding has been
established; stopped before production implementation under the brief's
calibration-blocker instruction. Candidate assets are not certified support.
The older acceptance source pair lacks structured event positions; the newer
first-evidence pair retains contiguous streams and paired finite XYZ for 63/53
Live enemy deaths. Existing persisted spatial bins cannot restore event pairs.
Eight indexed original artifact sizes/hashes verified; three focused existing
opening-duel backend regressions passed in Release. No full solution/frontend
build, API/Orval integration or visual/live acceptance was performed. No
production files, packages, analysis revisions, capture behavior or data changed.
See `docs/project-roadmap.md` and `research/tactical-map-evidence.md` for the map
inventory, compatibility limits and calibration requirements before RPT-04.02–10.

## RPT-04 — Implementation ready for review

The owner requested continuation and clarified that Mirage is a downloaded CS:GO
variant for CS:S. Implemented the reusable Leaflet TacticalMap, shared states and
transforms, exact opening-event evidence under policy v19, authorized filtered API
and generated Orval client, and English/Persian tournament visualization. Supported
static editions are CS:S Dust II/Inferno and the downloaded `de_mirage_csgo_new`
port; its client BSP matches the inspected embedded overview. Static raster/BSP
landmark checks passed; no live surveying or automatic captured-edition binding.

Verification: 105 focused backend tests, 5 tactical-map source tests, 3 body-heatmap,
3 statistics and 18 report-data tests passed. Original-source replay/comparison
passed 16 opening pairs and 160 filtered scopes. Release solution build and frontend
typecheck/build/lint/Orval drift checks passed. Debug build was blocked by existing
Visual Studio/Web/Agent locks. The broader source-render suite retains its unrelated
bot-directory failure (2 pass, 1 fail, 4 fixture skips). No active process, original
artifact or stored revision was replaced; no persistent reprocessing was performed.
Live HTTP, browser/mobile/RTL interaction and actual Mirage tournament acceptance
remain pending. See the roadmap and research evidence record for reproduction.

The owner now requires confirmation before further commits/pushes. Two local
implementation commits predate this instruction: `5a276ef` and `7ddea1e`. Neither
was pushed; remaining implementation/tests/documentation await review and approval.

## RPT-04 — Resize observer disposal fix

Fixed the reported Leaflet `_leaflet_pos` exception in the tactical viewport.
Leaflet removal can precede the child React effect cleanup, so observation now
stops on the map's unload event and checks pane/container liveness before resize
operations, including after invalidateSize emits events. Queued notifications,
effect replay, hidden/detached containers and disposal during invalidation are
covered by two added regressions. Tactical-map suite 7/7, frontend production
build/typecheck and lint passed; browser retest remains pending. No commit/push
performed; the owner's confirmation requirement remains in force.

## RPT-04 — Zoom and square desktop viewport

Enabled mouse-wheel and touch-pinch zoom, with maximum zoom increased to 3.
Desktop/tablet layouts from 768px use a full-width square map; phones retain a
320px-high viewport. Loading and unavailable states reserve the same responsive
shape. Initial fitting now has no artificial padding and uses fractional zoom
(`zoomSnap=0`) so square overviews fill the square surface without zoom-step
gutters. Repeated observer notifications at an unchanged size preserve user zoom;
actual viewport size changes still refit. Existing disposal guards remain.
Tactical-map tests 7/7, production build/typecheck and lint passed. Browser/mobile
visual acceptance remains pending. No commit/push performed.

## RPT-04 — Contain lazy layers and map rendering failures

Fixed the whole-page crash caused by a lazy duel layer suspending its Leaflet
host: the layer now has a local Suspense boundary inside MapContainer. Added a
localized map-only error boundary with retry so a map failure does not clear the
surrounding report. Regression verifies the map host remains mounted while a
layer suspends. Tactical-map suite 8/8, production build/typecheck and lint passed.
Before the owner stopped computer use, the existing affected Mirage report was
retested with full reload, scrolling to the map, wheel zoom and dragging; the map
and report remained rendered and the fresh console showed no errors/warnings.
Full mobile/RTL/keyboard/touch acceptance remains separate. No more computer use
unless requested. No commits or pushes were made; confirmation remains required.

## RPT-04 — Horizontal section and single page scroll

The opening-duel card now uses a horizontal flex layout from the lg breakpoint:
square map on the leading side (left in English/right in Persian), with filters,
round selection, evidence states and duel details in the other column. Phones
remain stacked. The shared filter shell supports non-sticky placement for this
side panel while retaining its existing mobile collapse behavior and default
sticky behavior elsewhere. Neither column adds an independent scroll area.

Anchored the authenticated AppLayout to the viewport and constrained the inner
flex column; main remains the content scroll owner, with horizontal overflow
contained. This addresses the reported extra document scrollbar without changing
login/public page scrolling or adding global CSS. Tactical-map tests 8/8 and body
heatmap tests 3/3, frontend production build/typecheck and lint passed. No browser
or computer use; visual/scroll acceptance remains pending. No commit/push performed.

## RPT-04 — Larger avatar markers

Opening-duel markers now use centered Leaflet DivIcons: 32px normally and 48px
for the selected duel. React portals reuse PlayerAvatarImage and the existing
authenticated player-catalog cache, with initials when an avatar is absent or
fails to load. No per-marker profile requests, new endpoint, raw HTML strings or
API contract changes. Killer borders are solid primary; victim borders are dashed
destructive. Selection/hover stacking, connecting lines, translated tooltips and
keyboard activation remain available. Native marker labels update on language
changes. Existing 8 map checks, frontend production build/typecheck and lint
passed; visual avatar/overlap/keyboard acceptance remains pending. No browser or
computer use, commits or pushes.

## RPT-04 — Avatar readability correction from screenshot

The supplied screenshot exposed unreadable avatar fills. Leaflet's unlayered
marker-image rule sets width:auto, overriding the avatar's normal Tailwind image
width. Added a marker-local important full-size image utility and bounded grid
tracks so photos crop within their frames. Markers are now fully opaque, 40px
normally / 56px selected, with larger bold initials, thin role-colored borders
and a contrasting selection halo. No global avatar or Leaflet stylesheet edits.
All 8 map checks, frontend production build/typecheck and lint passed; generated
CSS includes the important avatar image dimensions. No browser/computer use;
visual confirmation remains pending. No commit/push performed.

## 2026-12-26 — Tournament tactical kill/death heatmaps

Renamed the tournament section to Tactical map and added Opening duels / Heatmap
tabs above its filter controls. Heatmaps support Kills or Deaths and a player
selector, with All players as the default. Existing map/team/side filters apply
to the subject of the selected event kind. Movement is not offered or accepted
by the new endpoint. English/Persian labels and RTL direction are supported.

The authorized GET results/map-heatmap endpoint reuses tournament results access
and latest revision selection. It aggregates existing reconciled official enemy
kill/death spatial evidence across selected players and elevations into 128-unit
world XY cells. Missing/pending coverage remains distinct from verified empty
results. The calibrated overview renders weighted radial gradients at cell
centres, including negative world coordinates, and reports events outside the
overview. No capture changes, migration or historical reprocessing were needed.

Validation: Release solution build passed with zero warnings/errors; 28 focused
backend heatmap/opening-duel checks and 9 frontend tactical-map checks passed.
Frontend production build/typecheck and API generation/drift check passed.
The normal Debug solution build was blocked by running Web/Agent and Visual
Studio file locks; those sessions were preserved. Vite retains its large bundle
warning. HTTP integration and browser visual/interaction acceptance remain
unverified. The owner directed staying on sina/reporting-completion; no commit
or push performed.

Active-tab follow-up: the initial primary-color classes were overridden by the
shadcn dark active-state rules. Override the matching data-active variants in
both themes, including hover foreground contrast. Live Chrome screenshots now
confirm orange selection for both Opening duels and Heatmap after switching.

## Approved reporting layout after RPT-04 checkpoint

At the owner's request, saved the current RPT-04 implementation locally as
`5b4ae7c` before changing the comparison/chart area. The owner accepted the
following layout and authorized its commit and branch push: stretch Team comparison
to the height of the adjacent Performance by map / Weapon Performance stack and
distribute its existing metric rows evenly. This removes the short-card gap
without introducing content, moving reports or fixing a desktop pixel height;
mobile remains naturally stacked. Frontend production build/typecheck, lint and
statistics tests 3/3 passed. The owner reported the layout was better; no new
browser/computer interaction was performed by the assistant.


## 2026-12-27 — Shared tournament and casual match details

Refactored tournament detail presentation into shared components used by casual
and Deathmatch details: page template, artwork header, Agent controls, connection
card, summary cards, section navigation, overview/map rows, team board,
configuration rows/cards and player/bot/removal dialogs. Feature containers keep
their own API contracts, permissions, queries, mutations and mode-specific data.
Tournament routing, participation, reporting actions, warmup and retry behavior
remain in the tournament feature. Casual statistics retain their existing
recorded kill/death evidence rather than inventing tournament telemetry.

Casual roster management now uses the tournament interaction: click two handles
or drag one player onto another to swap; auto-balance saves immediately; manage
bots and add players use the same responsive dialogs; removals require the same
confirmation pattern. Pending mutations lock editing and refresh detail, list
and Agent availability after settlement. The draft form and separate Save teams
step are removed. Casual still requires at least one player on each saved team:
initial selections require both teams, additions fill the smaller team, and the
last player on a side cannot be removed individually. Team management remains
read-only after start. Standalone reset retains its restart without warmup,
Deathmatch finish remains mode-specific, and the Web handler now allows reset
for casual/Deathmatch while retaining existing ownership/version/phase checks
and rejecting standalone warmup. No API contract or persistence changes.

Implementation remains uncommitted on `sina/casual-match-controls` in
`D:/CorleonMatch-CasualControls`. Applied the reviewed changes to the existing
`D:/CorleonMatch` development checkout so Vite on port 5173 serves the requested
page immediately. Applied patches preserved its existing reporting edits,
including tournamentWinner and extra reporting translations. No running debug
process was stopped; no commit, push or merge performed.

Verification: frontend production build/typecheck and lint passed, including
the running checkout with reporting edits. Seven focused Node tests passed for
roster reconciliation, Agent controls, editable/read-only teams, and English/
Persian casual detail rendering. Eight focused backend control tests passed
without database access. Solution build passed; API drift check passed and
preserved the generated client. Read-only HTTP checks confirm Vite serves the
updated modules. Existing warnings: large Vite chunks, the AppHost YamlDotNet
18.1.0 NU1903 advisory, and absent wwwroot during the offline contract export.

The broader existing reporting render suite was also attempted in the active
checkout: 3 passed, 5 skipped, 2 failed. One failure requires the unset
STATISTICS_RENDER_REPORT acceptance fixture; the other is the directory profile
link assertion in the existing identity test. Those tests and their owning
pages were not changed by this task. Browser/mobile/RTL visual acceptance,
drag/drop interaction in a browser, and live Web-to-Agent commands remain
unverified. The backend reset correction requires the running Web process to
reload/restart before it is active; its debugging session was preserved.
No computer-use automation was performed.


### Casual single-map card adjustment

Replaced the casual/Deathmatch detail overview's map-order list with one artwork
card displaying the map name, match phase/status and score when available. It
uses the existing overview column and stretches alongside team management on
desktop, with a readable minimum height when stacked on mobile. Tournament
map-order presentation and shared overview layout are unchanged. Applied to
the task worktree and active Vite checkout. Visual acceptance remains with the
owner; no computer-use automation performed.

Validation for this adjustment: frontend production build/typecheck, lint and
all seven existing match-detail tests passed. Vite retains its large chunk
warning. No tournament files were changed by this adjustment.

Map-card height follow-up: fixed the casual single-map artwork card at its
default h-52 (13rem), capped at max-h-52 and aligned to the top of the overview
row. Adding players no longer stretches it with the team-management column.
Tournament layout remains unchanged.


## Aborted tournaments release their run reservation

Owner decision: abort is final and must not block another tournament or casual
match, including when its old run is interrupted and its hosting Agent is gone.
Previously the admin abort changed only Tournament.Status; ActiveSlot stayed
reserved until an Agent shutdown report, so orphaned interrupted runs blocked
all future matches even though the tournament UI showed Aborted.

Added TournamentRun.ReleaseForAbort to close the reservation, clear its endpoint
and mark the operational run Stopped while preserving its map, sequence, scores
and ResultsJson. ApplyTournamentActionHandler releases the associated run in
the same SaveChanges as abort and its audit entry. Shared active-run lookup
repairs legacy aborted reservations before remote operations and direct Agent
claims; the repair is persisted before inserting a replacement run, retaining
the unique active-slot constraint. Genuine ongoing Live/Paused/Interrupted runs
still block another claim. Idempotent old claims and delayed observations cannot
reactivate or overwrite an aborted run; observation ownership checks remain.

Agent polling now checks abort before pending reset reconciliation. It still
stops its owned server and preserves artifacts, then archives its checkpoint;
it skips observation publication when the backend has already closed that run.
Removed the obsolete shutdown warning that claimed the global lock always stays
held until Agent acknowledgement. README and TournamentOperations.http now
state the explicit abort behavior; an interrupted ongoing match still retains
its reservation until stopped or explicitly aborted.

Authorized live repair: backed up the stale run to
research/aborted-winter-trident-reservation-before.json, then executed the
single-run, guarded transaction in
research/repair-aborted-winter-trident-reservation.sql against local PostgreSQL.
Only run 52cf80cf-ad12-4e5a-b633-d96e2e20db22 for Operation Winter Trident
(96c86dc5-c936-4d0b-bdbe-c5f33e82e501) changed. Tournament remains Aborted;
run is now Stopped/inactive. Transaction assertions verified sequence 5,
map index, score 0–1 and ResultsJson are unchanged. The post-repair query showed
zero active reservations. No tournament, report, recording or checkpoint was
deleted; no game server was started or stopped by this repair.

Implementation: sina/abort-releases-active-run from current origin/master in
D:/CorleonMatch-AbortReservations. Applied the reviewed source changes to the
active D:/CorleonMatch checkout while retaining its casual UI and reporting
work. No commit, push or merge. Existing debugging processes were preserved;
Web and Agent must reload the rebuilt code to use the permanent behavior.
The current stale database lock is already repaired, so retrying the match start
does not depend on that reload.

Verification: solution build passed, 25 focused regression checks passed
(in-memory repositories; no database required), and npm run api:check passed
in the active checkout with generated source restored and no contract drift.
Tests cover abort during Starting/Prepared/Live/Paused/Interrupted/Resetting/
MapComplete, preserved completed score JSON, legacy cleanup before remote start
and claim, active-slot reuse ordering, ongoing-run exclusion, repeated claims,
late Live/Completed/Stopped observations and operator ownership. Existing
AppHost YamlDotNet 18.1.0 NU1903 and offline-export missing-wwwroot warnings
remain. Live Agent shutdown after abort and future HTTP abort/claim behavior
remain unverified on reloaded binaries; requests are provided for Visual Studio.
No database/provider migration or schema change was needed.


### Aborted-server installation marker reconciliation

Follow-up error: "Previous server ownership requires operator reconciliation."
The shared game installation E:/Counter-Strike Source still held Winter
Trident's .corleon-server.lock, naming PID 33148 from 2026-12-25, after the
backend run reservation had been released. No srcds/srcds_win64 process was
running. The new casual match 509e9864-6bcd-49db-8ab3-7a0d951a3180 had already
claimed run 7bf75cd9-f467-4870-ad43-eebabbc8fa01, then failed before creating
its server/config/logs; it remains Interrupted at 0–0 and should use Recover
server to retry the same run rather than creating or resetting another match.

Authorized local reconciliation verified that Winter Trident remained Aborted
and inactive in PostgreSQL, acquired its installation lease exclusively,
rechecked absence of both dedicated-server process names, and verified the
marker still belonged to that exact tournament. Preserved the original marker
and moved its private configuration (same-volume ACL-preserving move) into:
E:/Counter-Strike Source/.corleon-aborted/96c86dc5c9364d0bbdbec5f33e82e501/c09d187272a4414e96c4a68e7d74e22a.
Configuration hash verification passed without exposing its contents. Only after
those backups succeeded was the installation marker truncated/flushed. Marker
length is now zero. No recordings, results, old checkpoints or the new run were
deleted; no game process was stopped or started. The failed new attempt has no
official demo or native log directory, consistent with the lease check failing
before a process launch.

Permanent Agent correction: before fresh startup or interrupted-server recovery,
a marker for a different tournament can be reconciled only after fresh backend
permission and Aborted-status verification. The file layer reacquires the
exclusive lease, validates the unchanged tournament ID, rejects live dedicated
servers, archives marker/private configuration, then releases the marker.
Malformed/oversized markers, changed ownership, active/non-aborted tournaments
and other Agents holding the lease remain blocking. A marker/session belonging
to the same current run stays under the existing recovery path so recoverable
live servers are not discarded. No arbitrary marker clearing or process killing.

Applied to sina/abort-releases-active-run and the active checkout. Solution
build passed (existing AppHost YamlDotNet NU1903 advisory); 42 focused checks
passed: nine filesystem ownership checks, eight startup recovery checks, and
25 abort/control checks. Running Agent was preserved; the automatic path needs
the updated Agent build/reload. The immediate local marker repair is effective
already, so Recover server can be used without another data repair. End-to-end
Agent launch/recovery remains owner acceptance; no computer-use automation.


### Owner-authorized branch backup

The owner requested committing and pushing every branch. Preserve each current
branch snapshot, including the combined development checkout, without merging
branches. Preserve the existing stash and clean detached LocalAI worktree.
The combined checkout passed a Release solution build with isolated artifacts,
frontend production build/typecheck, lint, seven match-detail tests and four
statistics tests. Existing dependency/bundle warnings and the previously recorded
live-acceptance limits remain.


## Demo Player Roadmap — 2026-12-28

## Objective
Create a reusable Counter-Strike: Source spectator-style demo player. The existing Codex prototype is a future integration target. This phase is UI only.

## Implementation instructions for Codex
- Read AGENTS.md and existing project conventions before changes.
- Owner-authorized exception for this phase: work directly on dev in D:\CorleonMatch.
- Implement only Phase 1, in small independently reviewable steps. Mark completed tasks here and report changes. Do not merge without approval.
- Reuse existing components, theme, routing, localization and responsive conventions. Keep Jalali date conventions where relevant.
- Use explicitly identified mock data and a replaceable viewport placeholder. Do not integrate the prototype, add backend endpoints, change database schemas, parse demos or implement actual playback.
- Future phases are architectural context, not authorization to implement.
- Run relevant lightweight build/type checks; visual acceptance belongs to the user. Avoid unnecessary browser/computer-use tests.

## Phase 1 — UI implementation (current scope)
- [x] DMP-UI-01 — Inspect existing UI, routes, tournament banner and Tactical Map. Inspect prototype structure if available; report missing prototype location rather than guessing.
- [x] DMP-UI-02 — Create a reusable standalone Demo Player page and route, with back navigation.
- [x] DMP-UI-03 — Design a replaceable spectator viewport, matching CSS spectator mode visually.
- [x] DMP-UI-04 — Design timeline, elapsed/total time, play/pause, seek, previous/next, speed, volume and fullscreen controls. Mock or disable unsupported actions; never imply real playback.
- [x] DMP-UI-05 — Design spectator HUD: teams, score, round, timer, player lists, selected player and camera-mode controls using mock data.
- [ ] DMP-UI-06 — Add a play-icon button to the tournament banner that navigates to the player with tournament context. Preserve existing banner actions.
- [ ] DMP-UI-07 — Add contextual play-icon action in Tactical Map only on Opening Duels tab. Bind it to the selected duel and its map/round/event identity using existing data where available. Disable when no valid duel is selected. Navigate to the same player page with that event context; actual seeking is deferred.
- [ ] DMP-UI-08 — Design a compact collapsible playback queue supporting single and multiple mock entries, current entry and empty state.
- [ ] DMP-UI-09 — Design loading, missing demo, empty selection and unavailable playback states. Avoid misleading fake playback.
- [ ] DMP-UI-10 — Responsive layout, RTL/LTR localization, accessible icon labels/tooltips, visual polish and lightweight build checks.

## Phase 2 — Actual playback functionality (deferred)
- [ ] DMP-FN-01 — Resolve and load authorized demo files.
- [ ] DMP-FN-02 — Integrate existing spectator prototype.
- [ ] DMP-FN-03 — Load map assets and player models.
- [ ] DMP-FN-04 — Implement playback clock and seeking.
- [ ] DMP-FN-05 — Synchronize recorded animations and game events.
- [ ] DMP-FN-06 — Implement spectator camera modes.
- [ ] DMP-FN-07 — Resolve report events to demo ticks.
- [ ] DMP-FN-08 — Implement segment playback, including configurable context around an event.
- [ ] DMP-FN-09 — Implement sequential playback queues.
- [ ] DMP-FN-10 — Handle transitions between demos and maps.
- [ ] DMP-FN-11 — Optimize performance and resource loading.

## Phase 3 — Feature ideas (backlog, not implementation scope)
- DMP-IDEA-01 — Watch an entire tournament.
- DMP-IDEA-02 — Watch a specific map.
- DMP-IDEA-03 — Watch a specific opening duel.
- DMP-IDEA-04 — Watch all kills by a selected player.
- DMP-IDEA-05 — Watch all clutches by a selected player.
- DMP-IDEA-06 — Watch all encounters between two players.
- DMP-IDEA-07 — Watch a specific round.
- DMP-IDEA-08 — Watch filtered highlights across tournaments.
- DMP-IDEA-09 — Create custom playback playlists.
- DMP-IDEA-10 — Share a link to a specific replay moment.

## Architectural direction
The originating feature supplies playback intent; the reusable player consumes it. Do not couple the player to tournament reports or opening-duel-specific logic.
Conceptually support full demos, single moments and ordered collections of segments, potentially spanning different maps and demos. A future segment may carry demo identity, start/end tick, optional focused player and display metadata. This is a conceptual model, not a finalized API contract.
For Phase 1, use minimal typed navigation context consistent with existing routing. Preserve source identifiers where available, including on refresh when practical. Do not invent real timestamps or event IDs. Missing context should have an explicit empty state.
Keep the viewport, playback controls, HUD and queue separable. The future engine should be replaceable without rewriting the page. Report-specific filtering and segment resolution should remain outside the generic player.
Suggested desktop layout: page header/back navigation; large spectator viewport with score/round HUD and player lists; timeline and transport controls beneath; collapsible playback queue. Adapt to existing design conventions.

## Phase 1 acceptance
Both entry points navigate to the same reusable player page. Opening duel navigation preserves the selected event identity where available. UI is visually coherent with the application and handles missing context gracefully. Controls do not falsely claim real playback. No actual playback engine, demo processing or backend functionality is added. User performs visual review before moving to Phase 2.

### DMP-UI-01 inspection findings
- Correct checkout: D:\CorleonMatch, dev. Prototype reference: D:\artifacts\css-replay-research; unpolished and not integrated in this phase.
- TournamentDetailsPage uses MatchDetailsHeader with an actions slot; add the play action at the feature level.
- TournamentOpeningDuels owns tab and selection state. OpeningDuelEvent already supplies tournamentMapId, roundSequence, roundNumber, tick, captureTick and captureSequence. Preserve these as available; actual demo clock mapping is deferred.
- App.tsx provides authenticated routes. Recommend a standalone /demo-player route with source context and permission-aware navigation; no sidebar entry required.
- Existing shadcn Button, Card, Tooltip, Progress, Select, Accordion and localization resources are sufficient for the initial UI. No new dependency required.
- Inspection complete; no runtime or visual verification performed. Next: DMP-UI-02.
### DMP-UI-02 implementation
Standalone authenticated /demo-player route with tournament navigation permission, localized title and empty viewport, and tournament-list back link. Source-aware back navigation deferred to entry-point tasks. Frontend build/typecheck and lint passed; Vite reported large chunk warning. Visual acceptance pending. No playback integration.

### DMP-UI-03 implementation
Extracted SpectatorViewport with responsive 16:9 frame, localized empty state, renderer children and independent overlay slot. HUD styling deferred to UI-05; no renderer connected. Build/typecheck and lint passed; visual acceptance pending. Existing package-lock change preserved. Next: DMP-UI-04.

### DMP-UI-04 implementation
Added localized PlaybackControls with timeline, unknown time placeholders, previous/next round, play, speed, volume and fullscreen. All controls disabled pending replay integration; pause state deferred until playback exists. Build/typecheck and lint passed; existing Vite chunk warning remains. Visual acceptance pending. Next: DMP-UI-05.

### DMP-UI-05 implementation
Built right-side SpectatorSidebar as requested, with match/map header, team rosters, selectable players, available tournament stat summaries and event-log tab showing round/tick (not fabricated wall-clock timestamps). Selection is local UI state only; no camera focus binding. HP/armor/weapon and bomb plant unavailable in current tournament summary/OpeningDuelEvent contracts, explicitly marked pending. Sidebar receives optional data props for later wiring. Fullscreen HUD intentionally deferred; current sidebar stays alongside viewport. Build/typecheck and lint passed; existing Vite chunk warning remains. Visual acceptance pending.


## 2026-12-29 — Standalone reports and free-for-all Deathmatch

Owner-approved scope: save random-spawn and free-for-all switches for Deathmatch;
reuse the full Tournament Statistics experience for Casual; retain only individual
combat reports for Deathmatch. Preserve the existing report visuals, adjusting
placement only where mode differences require it. Casual and Deathmatch remain
excluded from global Reports, career ratings, tournament history and Dashboard
results. Owner identified the failing random-spawn session as the installed custom
Mirage variant, which has no bundled CSS:DM preset file.

Implementation on `sina/deathmatch-settings-and-reports` (created from current
origin/master and fast-forwarded to the existing dev baseline; master remains
unchanged):

- Persisted RandomSpawns/FreeForAll through create/edit, detail, audit, frozen
  settings and Agent/plugin configuration. Added additive DeathmatchOptions
  migration; existing rows default both options on, with effects limited to
  Deathmatch. The migration has NOT been applied to a running database.
- Plugin 1.3.25 uses CSS:DM free-for-all damage/scoring and counts same-side kills
  in the saved player totals. Self/world deaths do not award kills. Random spawning
  runs after spawn hooks, reusing actual-map NAV sampling/collision checks and the
  bounded expansion fallback; it no longer requires official-map preset positions.
  Free-for-all roster presentation hides internal engine-side assignments.
- Standalone play now records SourceTV and structured/native logs. Both modes
  drain delayed SourceTV frames before final preservation/upload. Reset/stop retain
  the existing attempt separation. Shared result authorization accepts standalone
  IDs; historical aggregation remains explicitly tournament-only, and standalone
  analyses do not create competitive tournament snapshots.
- Casual uses the existing tournament analysis and all shared Statistics panels.
  Shared report organisms/helpers were promoted out of the tournament feature;
  markup and visual styling were preserved. Old standalone matches retain their
  saved kill/death summary when detailed captures are absent.
- Deathmatch analysis has its own validation/version and no synthetic official
  rounds. It reconciles deaths with SourceTV, damage with native engine logs, and
  uses session/serial-aware capture identities. Ambiguous shot correlation leaves
  accuracy unavailable. Reports keep kills/deaths, K/D, headshots, accuracy,
  streaks/individual awards, all-player duels, weapon/body reports and kill/death
  maps; team/side comparisons, progression by rounds/maps, opening duels, clutches,
  objectives, economy, ADR and tournament rating are omitted.

Verification:

- Release `dotnet build CorleonMatch.sln`: passed, zero warnings/errors. Normal
  Debug build was blocked by the already running Web/Agent and Visual Studio DLL
  locks; no active/debug process was stopped.
- SourcePawn production and disposable acceptance plugins compile with SourceMod
  1.12.0.7265. Disposable native Casual acceptance: 12 checks passed, including
  late admission, resets, final score isolation and completed capture finalization.
- Disposable Deathmatch acceptance on Dust II and the installed custom Mirage:
  eight checks passed per run, including respawn, timer/reset, same-team kill
  counting, movement beyond native own-team spawn positions and finish while paused.
  Final Mirage fixture: `artifacts/standalone-admission/15272de4`.
- The real Mirage recording was decoded with the configured pinned native extractor:
  complete integrity, zero event-decoder errors, one reconciled free-for-all kill,
  one death and one body-hit observation. Accuracy was explicitly incomplete for
  the SDK-injected damage probe, which did not fire a gun. Reproduce using
  `research/run-deathmatch-report-acceptance.ps1 -Fixture <fixture-directory>`.
- Focused backend tests: 130 passed. These include Deathmatch evidence/metrics,
  shared-side duels/body/maps, settings, report authorization, Casual regressions,
  and exclusion of standalone sessions from historical Reports.
- Frontend build/typecheck/lint passed; Vite retains its large-chunk advisory.
  Existing statistics (4), body heatmap (3), tactical map (9), match details (11)
  and global report data (19) checks passed. Added standalone report rendering
  check passes for English/Persian: full Casual panels, individual-only Deathmatch.
- API generation and explicit api:check passed. EF reports no pending model changes.
  EF CLI 10.0.8 warns that the runtime is 10.0.16; no tool upgrade was performed.
- The broader statistics render suite still has two failures: an unset
  STATISTICS_RENDER_REPORT fixture, and a directory/profile-link assertion.
  Other three available checks pass; five fixture-dependent checks skip.

Remaining acceptance: apply the migration through normal deployment, reload Web
and Agent, and verify authenticated HTTP/upload/analysis integration and visual
English/Persian browser behavior in that updated environment. PostgreSQL/SQLite
migration execution was not performed; provider portability is not claimed.
Existing running services still use their loaded binaries. No persistent user
match data, game installation configuration or running game server was changed.
Human gameplay acceptance and real gunfire accuracy on Mirage remain unverified;
headless/native checks are distinct from those acceptance steps.


### Remote backup authorization

The owner authorized committing and pushing the completed standalone reporting and
Deathmatch work, with no development work left solely on this PC. The older
playable-tournament stash and detached LocalAI archive are retained separately on
backup branches; the other clean worktree commits are already reachable through
origin/dev. This authorization does not merge into master or deploy the migration.
Local copies, ignored build/game artifacts, credentials and persistent data remain
in place; only version-controlled development work is included in the remote backup.

### Corleon Pulse client foundation — 2026-12-30

- The owner requested all Pulse work remain on `sina/pulse-client`. Backend and
  Telegram implementation remain pending while the client design is refined.
- Added the administrator-only Pulse navigation, compact toolbar with separate
  filter/sort/quick-action menus, summary cards, content table and details pages.
  Draft creation, archive/restore and draft deletion use temporary client state.
  Duplication was explicitly removed at the owner's request.
- Poll drafts support at least two distinct answer options and a single-answer
  selection preview. Vote submission and persistence are not implemented.
- Announcement and poll summaries use a lazy-loaded Tiptap editor with formatting,
  lists, links and undo/redo. Drafts retain structured content; details render
  supported nodes as React elements, and table/search use derived plain text.
  The existing 2,000-character summary limit remains in effect.
- Verification: frontend build and lint passed. Non-UI checks verified rich-text
  schema normalization, both draft types, formatted rendering, plain-text excerpts,
  unsafe markup/link handling and character-limit calculations. The build retains
  its bundle-size warning; npm audit reports an existing moderate minimatch issue
  under the shadcn toolchain. Browser/editor interaction and visual acceptance
  remain unverified. Computer-use/UI automation requires explicit confirmation
  under AGENTS.md; none was used for the rich-text work.

### Compact application header — 2026-12-30

- Reduced header height and retained the supplied logo on mobile/tablet, with
  desktop branding in the existing sidebar. The same avatar menu now serves all
  screen sizes, containing the user name/profile link, full-row language control,
  Agent download action and a separated red logout action.
- Agent downloads reuse BottomSheet on mobile and a centered modal Dialog on desktop.
  Opening downloads from the avatar menu closes that menu and opens a separate
  sheet. Release refresh and return focus to the visible trigger are handled for
  controlled openings as well as the existing standalone trigger. The desktop
  dialog uses viewport centering instead of positioning against a hidden trigger.
- Frontend build and lint passed; browser interaction, focus transitions and
  responsive English/Persian visual acceptance remain unverified. No computer-use
  or browser/desktop UI automation was performed.

### Pulse header menu and user popups — 2026-12-30

- Added a bell-icon Pulse button beside the avatar at all screen sizes. A blue
  unseen indicator reflects the latest five website-published Pulses; the menu
  lists those records newest first. Drafts, scheduled, archived, future-dated and
  Telegram-only records are excluded. Closed polls remain readable.
- Each menu item opens a user-facing popup with its formatted summary and, for
  polls, the predefined answer choices. This is separate from admin details and
  is available to authenticated players without admin management permissions.
- Added an automatic-opening setting for website content. Automatic updates open
  one at a time, mark seen on opening and mark dismissed on closing; dismissed
  content can still be reopened from the menu. One existing announcement fixture
  demonstrates automatic opening. Per-user seen/dismissal/selection state uses
  an in-memory Zustand store and survives navigation, but resets on page reload.
  Durable server persistence, vote submission and publication remain pending.
- Non-UI checks passed for latest-five ordering, publication eligibility,
  automatic queue selection, seen/dismissed separation, manual reopening,
  account isolation and valid poll-option selection. Frontend build/lint passed;
  browser popup interactions and visual acceptance remain unverified. No UI
  automation was used.

### Table column pinning

- Added reusable start/end column pinning at every viewport width, including
  sortable headers. Header/body cells use opaque panel backgrounds and separate
  stacking levels. Logical edges support English LTR and Persian RTL layouts.
  The owner expanded the original mobile-only requirement: marked columns must
  remain visible whenever a table scrolls horizontally, including desktop widths.
- Rankings and Map Specialists pin player at the start and rating at the end.
  Economy and Weapon Specialists also pin their player identity column.
  Players pins player/actions; Pulse pins actions only. Mobile player names are
  width-bounded to preserve space for scrolling the remaining columns.
- Frontend build, lint and diff checks passed. Horizontal scrolling, sticky-cell
  overlap and RTL visual acceptance remain unverified; no UI automation was used.
- Extended the same player/rating pinning to the shared tournament and Casual
  match leaderboard, including its loading skeleton. Deathmatch leaderboards
  pin player only because they intentionally omit rating. The fallback match
  score summary also pins player; duel matrices already pin their player column.
- Moved shared match/tournament leaderboard scrolling into an inner container,
  separate from CardContent padding, so the pinned rating reaches the clipped
  scroll edge without exposing moving columns through the outer gutter. Applied
  the same structure to the loading skeleton; visual acceptance remains pending.

### Pulse backend and Telegram integration — 2026-12-30

- Replaced the temporary Pulse catalogs and per-user preview stores with
  persisted posts, options, votes, read/dismissal state and destination-specific
  Telegram delivery records. The existing client now uses generated Orval APIs
  and React Query; Zustand retains only popup visibility. Historical client-only
  limitations above are superseded by this implementation.
- Added `pulse.manage`, administrator catalog/detail/lifecycle APIs, authenticated
  audience inbox/history/detail/read/vote APIs, audit entries and named `.http`
  requests. Summaries retain validated structured rich text. Polls require 2–10
  distinct answers, one vote per linked application account, optional answer
  changes and optional closing time. Published options are immutable; polls with
  votes cannot return to an editable draft. Closing and voting share optimistic
  concurrency protection.
- The existing synchronization worker advances scheduling/expiry even when
  Telegram is disabled. No additional worker or broker was introduced. The bell
  reads the newest five website posts and queues automatic publications, with
  server-persisted seen/dismissal state. Draft, scheduled, archived, future and
  Telegram-only content remains excluded from the audience.
- Existing tournament announcements/readiness messages, results and highlights
  create source-linked Pulse posts and use the same delivery service. Known
  Telegram message IDs are adopted for edits, readiness buttons retain their
  existing callbacks, and changing destination does not replay historical system
  posts. Private account-linking and connection-test replies retain their existing
  workflows. Public delivery claims/receipts are persisted; uncertain outcomes
  require explicit retry confirmation instead of automatic duplicate sends.
- Generated `20261230220946_PulseFoundation` without applying it. Development
  services, accounts, credentials and persistent data were preserved. Web must
  load the updated binaries after the approved migration before live acceptance.
- Verification: solution Release build, frontend build/lint, API generation,
  explicit API drift check and EF model/snapshot check passed. All nine offline
  Pulse tests passed and exercise real Wolverine
  handlers, authorization, new migration operations/queries on isolated SQLite,
  voting concurrency/cross-channel identity, read/dismissal state and Telegram
  receipt handling. Frontend retains the existing bundle-size warning; EF CLI
  10.0.8 reports that it is older than the 10.0.16 runtime. The
  dedicated `corleonmatch_test` PostgreSQL database is unavailable; none was
  created. Full PostgreSQL integration, full SQLite deployment, live Telegram,
  HTTP integration and browser/responsive acceptance remain unverified. No real
  Telegram messages or computer-use automation were used. No backend commit or
  push has been made.


### Telegram deployment configuration — 2026-12-30

- Bot token now comes from `Telegram:BotToken`; Aspire forwards the secret
  `Parameters:telegram-bot-token`. Compose forwards `TELEGRAM_BOT_TOKEN`.
  Web reads `Telegram:ChatId` from appsettings, with the test group
  `-1005935655465` in Development and no default production destination.
- Removed bot-token, group-ID and topic-ID inputs from the settings page,
  loading skeleton and save contract. Enable/disable, notification preferences,
  proxy settings and explicit test actions remain. All sends target General,
  including groups with Topics enabled.
- Removed the obsolete Bot & Group configuration panel. Test connection and
  Send test message now sit beside Save Changes in the action bar, visible when
  Telegram is enabled. The loading skeleton follows the same layout.
- Telegram save success, validation and save failures use the existing shared
  feedback toast rather than inline action-bar messages.
- Runtime connection snapshots override legacy database credentials/destinations
  without writing deployment tokens back to the database. Existing records are
  preserved. Only bot identity and acknowledged update cursor are maintained by
  polling; a different bot identity resets its cursor. Restart Web/Aspire after
  changing deployment configuration. The token must be supplied by the owner.
- Verification is recorded separately from live acceptance: no token was read or
  set, no real Telegram messages were sent, and running services were not restarted.
- Solution Release build, frontend build/lint, API generation and explicit API
  drift check passed. All 13 offline Pulse/connection tests passed, including
  deployment overrides, no legacy credential fallback, General-only targeting,
  cursor identity handling and secret-free validation errors. PostgreSQL-backed
  Telegram integration and browser acceptance remain unverified. The existing
  frontend bundle-size warning and offline-export static-files warning remain.

### Telegram Pulse formatting — 2026-12-30

- Manual announcement and poll deliveries now render their stored rich-text
  summary into standard Telegram message entities instead of discarding its
  formatting through SummaryText. Bold, italic, underline, strikethrough, safe
  links, paragraphs, bullets and ordered-list starting numbers are preserved.
  Titles are bold. Entity offsets and lengths use UTF-16, including emoji and
  Persian content; truncation respects surrogate pairs and entity boundaries.
- Send/edit payloads and delivery hashes include formatting entities. Poll
  buttons and tournament system-message payloads retain their existing behavior.
  No historical resend/backfill, live bot call or application restart was made.
  Web must load the updated code before a newly published draft uses formatting.
- Verification: solution Release build passed with no warnings/errors; all 17
  offline Pulse, text-formatting and Telegram-connection tests passed. These
  include UTF-16 offsets, literal markup characters, formatting payloads, list
  numbering, truncation, poll buttons and delivery idempotence. Live Telegram
  presentation remains unverified.

### Pulse Quick Action templates — 2026-12-30

- Quick Actions now offers two announcement templates: Feature Update and
  Maintenance Notice. Each opens the existing editor with a Persian title and
  formatted Persian summary, including editable placeholders. Content remains
  Persian in either UI language; menu labels follow the selected language.
  Titles/editor content use automatic text direction for mixed-language editing.
- Template copy uses the owner's conversational first-person Persian tone,
  short emoji titles and no repeated product branding. The feature template
  follows “توی این آپدیت:” with three placeholders and “نظرتون برام مهمه!”.
- Removed blank creation shortcuts, draft filtering and Telegram-settings
  navigation from Quick Actions. The plus button retains blank announcement/poll
  creation. Selecting a template does not persist or publish anything; the owner
  can edit, cancel, or explicitly save a draft through the existing workflow.

### Fixed Telegram copy and website links — 2026-12-30

- Replaced tournament announcements, results, awards, account-link replies,
  callback confirmations/rejections and test-message copy with the approved
  conversational Persian wording and gaming terms. Bot copy is fixed, without
  multilingual resources. Highlights use “بهترینامون”, MVP, Accuracy, کیل استریک,
  دمیج یوتیلیتی and کلاچ while preserving player names.
- Production links use `https://counter.emtedaad.com/`; Development links use
  `http://localhost:5173/`. Readiness callback payloads remain unchanged. Added
  tournament overview, statistics, map-demo and account-connection URL buttons.
  Demo buttons require a recorded nonempty demo artifact; late uploads update
  the existing results message. Existing results/highlights are not mass resent.
- The connection link opens the current user's Connected Accounts section and
  invokes the existing linking mutation once. It removes the trigger query flag,
  avoids relinking connected accounts, opens the returned HTTPS t.me link and
  keeps a manual retry/open action available. Login and required password-change
  routing preserve local deep links; external/auth-loop return paths are rejected.
- Solution and frontend builds pass; frontend lint passes with the existing
  bundle-size warning. All 21 offline Pulse/Telegram tests and three return-path
  tests passed; the five tournament-copy tests also passed after adding the
  PostgreSQL/SQLite query-translation check (no database connection opened). No live
  Telegram sends, database mutations, service restarts or UI automation were
  performed. PostgreSQL integration and live linking/browser acceptance remain
  unverified. These changes remain on the existing branch, uncommitted.


### Development branch consolidation — 2026-12-30

- Owner authorized merging every working branch into dev and deleting working
  branch refs locally and remotely. The only working branch was sina/pulse-client.
  Updated local dev to origin/dev at 451b9a6 before merging the Pulse history.
  Master and detached worktrees remain unchanged.
- Resolved Telegram publisher conflicts by retaining archived-session safeguards
  and Pulse delivery/demo-link behavior. Retained dev's role-permission layout
  with pulse.manage added, and regenerated the combined OpenAPI/Orval output.
- Validation: solution Release build, frontend build/lint, API generation/drift
  check, 22 offline Pulse/Telegram tests and three auth return-path tests passed.
  Installed dev's already-locked hash-wasm dependency locally. The existing
  bundle-size warning remains; npm reports one moderate and two high dependency
  audit findings. No dependency upgrades, live Telegram calls, migrations or
  application restarts were performed during consolidation.


### Production Telegram destination correction — 2026-12-30

- Corrected the omitted production ChatId: appsettings.Production.json now sets
  Telegram:ChatId to the owner-supplied -1005935655465, matching Development.
  The bot token remains supplied through deployment secrets. A ChatId environment
  variable is not required. Earlier notes describing an unset production group
  are superseded by this correction.

### Production group identified — 2026-12-30

- Owner supplied the actual production group `niku-cs-solutions` with ChatId
  `-5457923993`. Updated appsettings.Production.json to that exact ID, retaining
  Development's test group `-1005935655465`. This supersedes the earlier mistaken
  assumption that the supplied test group was also the production destination.
- Both JSON files validated; no live deployment, token change or Telegram send
  was performed. The production destination changes when the updated config is
  published and Web restarts.

### Telegram publication cutoff — 2026-12-30

- First-time Telegram sends stop at 24 hours from intended publication, including
  pending/failed deliveries, worker downtime and destination changes. Expired
  records use `expired` / `publication_expired`; administration shows a localized
  Delivery expired status and no retry action. Manual retry cannot bypass the
  cutoff, including uncertain first sends. Uncertain outcomes retain their
  unconfirmed status rather than claiming that Telegram never received them.
- Tournament source posts preserve original event times: creation for
  announcements and completed-run time for results/highlights. Discovering a
  historical tournament or updating its text does not restart the clock.
  Existing delivered messages can still be edited for readiness/poll closure
  and demo links. Website visibility and voting are unaffected.
- No schema migration or new worker was introduced. Solution Release build,
  frontend build/lint and all 27 targeted offline Pulse/Telegram tests passed.
  Tests cover the exact cutoff, scheduling versus draft age, failed-send expiry
  across worker restart, retry rejection, historical source discovery and
  editing an existing message after cutoff. Existing bundle-size warning remains;
  live Telegram and PostgreSQL acceptance are unverified. Changes are not yet
  committed or deployed.

### Mark all Pulse notifications as read — 2026-12-30

- Added a localized Mark all as read action beside the notification-menu title,
  disabled while saving or when no unread items remain. Success/failure feedback
  uses the existing toast. The unread badge counts all visible website posts,
  including history beyond the latest five menu entries.
- Added authenticated, antiforgery-protected POST /api/pulse/read-all with a
  Wolverine handler and server-side per-user read state. Bounded query batches
  are saved through one unit-of-work boundary. Existing single-read URL remains
  compatible, grouped into PulseReadStateController with the bulk-read action.
  Generated Orval code and named HTTP acceptance requests were updated.
- Bulk read skips drafts, future/scheduled, archived, expired announcement and
  Telegram-only posts. It clears automatic opening via seen state without
  changing dismissal timestamps, votes or other accounts. New posts stay unread.
- Verification: solution Release and frontend builds, lint, API generation and
  explicit drift check passed; all 28 targeted offline tests passed. Bulk tests
  cover more than one batch, persistence, repeat-call idempotence, account
  isolation, unchanged votes/read timestamps and fresh subsequent publications;
  real Wolverine tests cover authentication and ordinary-player access. No schema
  migration, live data mutation, deployment or UI automation was performed.
  PostgreSQL/HTTP and browser acceptance remain unverified; changes are uncommitted.

### Pulse viewer list — 2026-12-30

- Added an administrator-only Viewers section to announcement/poll details,
  using the existing card, avatar and pagination components. It lists display
  names and first-read times, newest first, with loading/empty/error states and
  localized English/Persian copy, dates and counts.
- Added bounded GET /api/pulse/admin/{id}/viewers, protected by pulse.manage in
  its Wolverine handler. The response contains only user ID, display name and
  separate read date/time; no credentials, email or poll answer identities.
  Generated Orval contracts and HTTP requests were updated. Repeated reads remain
  one viewer per account and preserve the first-read time. Counts reflect website
  read state, including Mark all as read; Telegram-only views cannot be listed.
- Uses existing persisted read records, with no database migration. Live
  database/Telegram data and running services were not changed. Browser and
  PostgreSQL acceptance remain unverified; implementation is not committed.
- Validation: frontend build/lint, API generation/drift check and 29 offline
  Pulse/Telegram tests passed. Viewer tests cover ordinary-player/anonymous
  rejection, administrator access, paging limits, distinct readers, stable
  first-read timestamps, empty/missing records and excluding other Pulse data.
  Query ordering was corrected after an initial translation failure. Existing
  frontend bundle-size and offline-export static-files warnings remain.
