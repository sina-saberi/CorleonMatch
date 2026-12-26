## Current reporting phase - priority zero

- [ ] RPT-CAL-01: Use Jalali calendar boundaries and date pickers in both languages. Preserve ISO API values and identical report membership; language changes presentation only. Complete before new reporting features.

# CorleonMatch project roadmap

## RPT-04 — Reusable tactical map and tournament opening duels

Implemented on the owner-specified `sina/reporting-completion` branch following
the owner's instruction to proceed and clarification that Mirage is a downloaded
CS:GO variant for CS:S. The owner accepted the comparison-layout adjustment and
explicitly authorized committing it and pushing the reporting branch.

- [x] RPT-04.01: Evidence/asset audit and repeatable original-source inventory.
- [x] RPT-04.02: Shared map registry, BSP fingerprints, dimensions, origin/scale,
  static rotation and optional floor metadata; one shared world-to-map transform.
  Supported editions: stock CS:S Dust II and Inferno, and downloaded CS:GO Mirage
  port `de_mirage_csgo_new` exposed as `de_mirage`. Local client Mirage BSP hash
  matches the inspected embedded assets. Static raster/BSP landmark inspection
  covers bomb areas and both spawns; numeric regression covers six bomb-target
  centers. No live engine surveying or pixel-survey error bound is claimed.
- [x] RPT-04.03: React Leaflet 5.0.0 / Leaflet 1.9.4 / Leaflet types, npm lockfile.
- [x] RPT-04.04–05: Generic composed TacticalMap, lazy CRS.Simple viewport, image
  loading/dimension/failure checks, responsive resize, initial fit, panning/zoom
  capability without dedicated controls; separate no-map, loading, unsupported,
  missing asset, image failure, unavailable evidence, verified empty and ready states.
- [x] RPT-04.06: Existing official ordered opening selection now retains per-event
  identities, weapon, demo tick, capture sequence/tick and optional paired exact
  XYZ. Missing positions remain null. Policy v19 validates unique eligible rounds,
  team identities, coordinate pairs/bounds and aggregate opening totals. No migration,
  new capture mechanism, Agent modification or destructive historical replacement.
- [x] RPT-04.07: Authorized GET `/api/tournaments/{id}/results/opening-duels`,
  latest-successful-revision scope, map/team/player/side filters and explicit
  Killer/Victim role; availability is evaluated before filters. Orval regenerated;
  named `.http` requests added for authorization/filter review.
- [x] RPT-04.08–09: Independent killer/victim markers, connecting lines, selected
  duel emphasis, keyboard-accessible round selector and details; tournament card
  with shared sticky filters, existing help tooltip and English/Persian strings.
  Existing opening statistics, duel matrix, spatial bins and body heatmap preserved.
- [x] RPT-04.10 automated/offline verification: focused backend **105/105**;
  tactical-map/English/Persian/lifecycle tests **8/8**; body heatmap **3/3**;
  statistics **3/3**, report data **18/18**. Independent original-row comparison
  passed **16 official opening pairs / 160 filtered scopes** over Dust II and
  Inferno; source demo/native-log hashes verified. Release solution build passed
  with zero warnings/errors; frontend typecheck/production build/lint and explicit
  Orval drift check passed. Repeat with `research/reconcile-opening-duels.ps1`.
- [ ] Manual acceptance: restart/redeploy Web when safe, deliberately reprocess
  eligible saved captures through the existing authorized workflow, then verify
  HTTP 200/401/403/404 and filters, marker/keyboard/touch interaction, mobile sizing,
  English/Persian RTL/LTR, asset-failure states and Mirage in actual tournament data.

Unsupported for overlays in this implementation: Nuke, Train, Aztec, Cache,
Overpass and warmup-only maps. Nuke floors are not inferred. Z is retained and
shown as elevation; supported maps use a single projected overview. Variant
fingerprints document the inspected editions, but historical demo CRC binding
and automatic rejection of a different BSP under the same name are not implemented.

Older `artifacts/flash-evidence` sources lack paired event positions. Existing
revision JSON without v19 opening events remains NotRecorded until separately
reprocessed; reprocessing cannot invent missing source coordinates. No database
revision or persistent data was changed in this implementation session.

Verification limits: Debug solution build was blocked by active Web/Agent/Visual
Studio DLL locks; processes were preserved. The broader source-render suite,
with the saved acceptance report supplied, passed the tournament and spatial
assertions but retained its unrelated bot-directory expectation failure (2 pass,
1 fail, 4 missing-fixture skips). The existing Vite chunk-size and offline exporter
WebRootPath warnings remain. Dedicated HTTP authorization/filter, mobile and
gameplay acceptance remain pending. A limited desktop browser crash retest is
recorded below; it does not certify the full acceptance matrix.

RPT-04 resize follow-up: fixed the reported `_leaflet_pos` exception by stopping
ResizeObserver on Leaflet unload, guarding detached/missing panes and hidden
containers, and checking again after invalidateSize emits events. Queued callbacks
and replayed effects cannot operate on a disposed map. Two lifecycle regressions
were added; all 7 tactical-map tests, frontend production build/typecheck and lint
passed. Browser reproduction/retest remains unperformed. No commit/push performed.

RPT-04 sizing follow-up: enabled wheel/pinch zoom and a higher zoom ceiling;
desktop uses a full-width square surface from 768px, while phones retain a 320px
viewport height. Matching placeholder sizes avoid a rectangular loading-to-square
jump. Removed fit padding and integer zoom snapping so registered square images
fill the desktop viewport; unchanged-size ResizeObserver deliveries preserve
user zoom. Map tests 7/7, frontend production build/typecheck and lint passed;
browser/mobile visual acceptance remains pending. No commit/push performed.

RPT-04 page-crash follow-up: the lazily loaded duel layer could suspend its entire
Leaflet host, leaving disposed/reused map and renderer state. Added a layer-local
Suspense boundary inside MapContainer and a localized map-only error boundary
with retry, preserving the rest of the report if rendering fails. Regression
verifies that a suspended layer retains the map host. Map tests 8/8, frontend
production build/typecheck and lint passed. Before the owner stopped computer
use, a limited existing-Chrome retest of the affected Mirage report covered full
reload, scrolling into the map, wheel zoom and dragging: map/report remained
rendered and the fresh console showed no errors/warnings. No further computer use
will be performed unless requested. No commit/push performed.

RPT-04 horizontal-layout follow-up: desktop uses flex columns for the square map
and its filters/selection/details; mobile remains stacked. Side filters use the
shared shell without sticky positioning, and neither column introduces scrolling.
AppLayout is viewport-anchored, with a constrained flex column and main as the
content scroll owner, addressing the reported extra outer-page scrollbar.
Map suite 8/8, body heatmap 3/3, frontend production build/typecheck/lint passed.
No browser/computer interaction performed; visual and scroll acceptance pending.
No commit/push performed.

RPT-04 avatar-marker follow-up: replaced tiny dots with centered 32px avatar or
initial markers, 48px when selected. Reuses PlayerAvatarImage and the existing
player catalog cache without extra profile/API requests. Solid primary killer
and dashed destructive victim borders retain the role distinction; translated
tooltips/native labels, keyboard selection and highlighted stacking remain.
Map checks 8/8 and frontend build/typecheck/lint passed; visual/interaction checks
remain pending. No browser/computer use or commit/push for this follow-up.

RPT-04 avatar readability follow-up: corrected Leaflet's marker-image width:auto
override using a marker-local important image-size utility and bounded grid
tracks. Fully opaque 40px/56px markers, larger bold initials, thinner role borders
and a contrasting selected halo improve readability. Map checks 8/8, frontend
build/typecheck/lint passed; visual confirmation remains pending. No browser/
computer use or commit/push performed.

Owner-authorized local checkpoint: `5b4ae7c` saves the completed RPT-04 work
before reporting layout experiments. The owner accepted and authorized commit/
push of the adjustment stretching Team comparison to the adjacent chart/weapon stack height,
distributing its existing rows to remove the empty area below it. No report
content or calculations changed; mobile remains stacked. Frontend build/typecheck,
lint and statistics tests 3/3 passed. Owner visual feedback was positive; no new
browser/computer interaction was performed by the assistant.


This roadmap was explicitly requested by the owner for the tournament statistics phase. It is an authorized exception to the earlier three-document boundary; PROJECT.md retains prior history and unrelated backlog.

## Agent tournament orchestration — done by owner decision (2026-12-19)

- [x] Agent tournament orchestration is marked done at the owner's instruction, including the recorded Agent UI, warmup flow, launch/join, admission/spectator controls, RCON/recovery, AGT-001–AGT-005, halftime/map transitions and phase highlighting.
- Keep the existing automatic end-of-map pause and capture-finalization behavior for now. Combat-only intermission and moving all players to spectators were discussed but are not adopted or implemented.
- This is an owner-directed scope closure, not new test evidence. Historical failed/unavailable checks, unverified live behavior and the unresolved native heap-corruption observation remain recorded below; none is relabeled as a passed test or a proven defect resolution. Associated orchestration follow-ups are closed rather than active work. Resume only if the owner reopens the scope.
- Reporting, evidence/capture certification and general production readiness retain their separate statuses.

## Current clarification gate — 2026-12-18

Implementation and experiments are paused at the owner's request. All existing report families/sections are retained; add no new reports or speculative features. Next discuss raw evidence requirements and demo versus server capture, resolving definitions needed for current functionality. Agent tournament orchestration is now closed by owner decision as recorded above. Working register: research/report-requirements-clarification.md.

Exception authorized on 2026-12-18: implement and safely verify AGT-001–AGT-005 and the two recorded Agent UI requests. The prior record-only instruction is superseded for that bounded scope; the reporting/evidence clarification gate remains in force. The owner explicitly confirmed that the named map milestone represents map completion.

- [x] Source inventory and metric/decision register recorded; not live verification.
- [x] Agreed separate map/tournament counts and ordinary-player reporting/ranking treatment for bots.
- [x] Owner retained all five existing tournament-statistics sections; remaining report families and metric/evidence definitions are still under review.
- [x] Owner retained all existing report families/sections, including career profiles; no additional retention review needed.
- [ ] Agree unresolved definitions, denominators, scopes and eligibility only where required for existing functionality.
- [x] Report-to-evidence/source worksheet and demo-preferred preservation/certification proposal documented in research/report-evidence-map.md; current saved demo coverage reread.
- [ ] Agree evidence source/coverage contract and acceptance requirements before further implementation.

- [x] Owner retained the personal dashboard reporting selection; definitions and evidence requirements remain open.

## Capture Reliability & Integrity milestone — paused for clarification

- [x] Existing capture/accuracy investigation and historical limitations documented in research/accuracy-evidence/findings.md.
- [ ] Audit current implementation/experimental changes when work resumes; distinguish transport verification, event continuity and independently certified capability coverage.
- [ ] Agree preservation of raw identity, official boundaries, kills/deaths, damage, discharges/hits, grenades/blindness, smoke coordinates, objectives and participation evidence needed by retained reports.
- [ ] Validate actual versus recorded extra rounds, start/stop/drain timing, side/map transitions and interruptions.
- [ ] Certify continuity, missing/duplicate/conflicting evidence, source reconciliation and automatic Agent/backend validation independently of statistics.
- [ ] Independently validate misses, automatic/burst fire, pellets, penetration and multi-damage associations; temporary-entity recovery remains unresolved.
- [ ] Run normal/failure experiment matrix after clarification; no Golden Tournament readiness declared.
- [ ] Report capabilities, limitations, recommended configuration and human action checklist; owner starts human acceptance tournament.

- [ ] Implement owner-approved hard pre-start capture gate: resolve known required evidence faults and pass revalidation before each official map/replay.

- [ ] Preserve complete local bundles and retry uploads without interrupting an accepted tournament during backend outages; the separate Agent orchestration/checkpoint/reconnection agenda is closed by owner decision on 2026-12-19. This remaining checkbox concerns capture/bundle/upload reliability certification only.

## Approved statistics scope

Only the tournament statistics UI is being changed. All calculations, evidence and persisted snapshots remain reusable. No tournament/player/team/map/weapon selection is hardcoded. Corleon Rating v1 uses the approved 40/30/20/10 weights and 0.70/75/0.35/0.15 references. Exact ties share awards. Clutches require survival; streaks carry between official rounds on one map. Utility award is effective enemy HE HP damage only. Unknown evidence is never zero.

## Implementation status

- [x] Add extraction records for survival, ordered streaks, individual clutch attempts/difficulty/outcome, validated plants, HE damage and available flash/smoke evidence.
- [x] Add independent rating formula version and revision-scoped JSON evidence plus immutable tournament report snapshots.
- [x] Move the statistics page to calculated backend metrics/awards/team comparisons/dynamic top-five weapon performance and explicit evidence states.
- [x] Add shared hover/focus/touch explanations and sortable-header explanations, English/Persian resources, RTL/LTR support.
- [x] Focused regressions and independent source reconciliation passed; final full backend suite 83/83 (including existing PostgreSQL/MinIO integration tests).
- [x] Additive TournamentStatisticsEvidence migration applied to the existing PostgreSQL development and isolated test databases; model drift check passed. Historical analysis results and original artifact metadata preserved. SQLite provider/migration acceptance is not claimed.
- [x] Reprocessed both acceptance maps through authenticated supported Wolverine commands; final revisions structurally and statistically complete where evidence exists. Request repetition produced no duplicate revisions. Independent original demo/native-log reconciliation passed for all ten players.
- [x] Frontend build/type check, lint, explicit API drift check, three presentation/localization/sorting tests, five existing report tests, and an English/Persian source-component server-render test passed.
- [ ] Live hover/focus/touch and responsive visual acceptance remain pending. The last live backend checked was attached to Visual Studio and served the old API contract. It was not terminated. That Web process and infrastructure later stopped externally; start the application normally before live checks. No browser/game/Agent automation was used.

## Future research (outside this phase)

- Calibrate/improve Corleon Rating independently from analysis revisions.
- Multi-kill impact; validated opening order; validated trade timing and KAST.
- Stable firearm discharge IDs and hit association; actual weapon efficiency.
- Verified flash thrower/effect association, overlapping effects and flash assists/effectiveness.
- Map/version-specific tactical smoke regions from community playbooks, tutorials and Corleon Hub; smoke tactical value does not require an enemy to be present.
- Future comprehensive Corleon Utility Rating.

## Evidence limitations

Historical SourceTV streams can omit shots, hurt and blindness events while advertising their schemas. Native damage fallback remains reconciled. Flash duration/max alpha are observed engine parameters, not measured visual impairment. Preserve unofficial observations without scoring them. See research/flash-evidence-investigation.md.

## Acceptance results

Acceptance tournament: dfcffa88-9b30-4a48-8e59-9478b1b7b93c. Both maps have four official rounds; Bravo wins all eight (four T, four CT), four pistol wins, two clutch wins and three plants. Alpha has 19 enemy kills, Bravo 34. Independent native effective enemy damage totals: Dust2 3066 HP; Inferno 3023 HP. There are 55 deaths including two friendly kills, versus 53 enemy kills.

- MVP: Sonny, 1.6656666666666666 unrounded (display 1.67).
- Most kills: Sonny and Vito, 10 each.
- Longest streak: Sonny, 4.
- Best clutch: Michael and Sonny, 1v2, one successful clutch each.
- HE utility: verified zero for everyone; no award winner.
- Best accuracy: Not recorded; the captures lack eligible firearm discharge evidence.
- Dynamic weapons: USP 16, Glock 14, M4A1 5, UMP-45 5, AK-47 4. Shares use all 53 enemy kills.
- Flash parameters from Dust2's trailing incomplete round remain preserved, explicitly unofficial and without invented thrower/team attribution. No smoke events were observed; preservation is covered by targeted fixtures.

The initial pass exposed missing individual life-state defaults in Inferno. A subsequent pass used corroborating PlayerResource health/alive observations and passed complete roster/order checks. A final pass records the final evidence semantics. All intermediate/original revisions remain preserved: ten prior target revisions became sixteen; six immutable report snapshots were written. These additional revisions are intentional, not repeated-request duplicates.

Local evidence: artifacts/statistics-v4-final/tournament-results.json, independent-reconciliation.json, rendered-en.html and rendered-fa.html. Source verifier: research/reconcile-tournament-statistics.py. The independent verifier does not call application metric calculators.

## Verification limits and warnings

Release solution build passed with zero warnings/errors. The initial Debug build was blocked by Visual Studio/Web file locks; the debugging session was preserved. After the Web process later stopped, the final Debug build also passed with zero warnings/errors. The frontend retains its large-bundle warning; EF emits the existing multi-collection query warning. Earlier full-suite failures exposed migration fixture concurrency and stale malformed extraction fixtures; those test setup issues were corrected and the final full run passed 83/83.

HTTP checks against the existing old backend: anonymous results 401, valid CSRF-protected administrator login/results 200, logout completed. That old process response did not include statistics; it was not live acceptance of the updated page. Server rendering verifies actual current component output in both languages, not browser interaction or responsive layout.

No commits or pushes were performed. Pre-existing unrelated edits remain intact.

Final follow-up: the Release solution build passed again after roster/lifetime coverage hardening. A repeat full integration run could not start because the existing Aspire PostgreSQL/MinIO containers were no longer running; no infrastructure was started to force that rerun. The earlier complete 83/83 integration run remains recorded evidence, and the final focused statistics suite was checked separately without infrastructure. Live acceptance must resume with the owner's normal infrastructure/Web startup.

Final compile/focused-check evidence: both Debug and Release solution builds passed with zero warnings/errors; final focused statistics suite 15/15 passed after roster/lifetime coverage guards. The final source dataset has stable player entity serials on both maps. The final complete integration run remains 83/83; the attempted later rerun was unavailable due to stopped infrastructure, not reported as executed.

## Authorized Agent UI work — 2026-12-18

- [x] Four-item fixed-height active tournament container and persistent empty state.
- [x] Completed/current/pending phase presentation using real progress; unknown where proof is absent.
- [x] Hosting Agent live death-state snapshots and stale/context validation; other participant Agents remain unknown without a forwarded source.
- [x] Remove redundant Assigned team label and group participant Launch & Join with operator actions.
- [x] Final Release solution build (zero warnings/errors), SourcePawn compilation and 10 targeted Agent presentation/protocol tests passed. Debug build was blocked by running Agent/Web DLL locks; processes preserved.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Manual visual/live server acceptance and any secure participant-Agent forwarding for death state. Broader capture reliability, warmup gameplay and disconnected orchestration are not marked complete.

## Mandatory warmup flow — done by owner decision

- [x] One primary Agent action: Start Warmup, then operator-controlled Start Match.
- [x] Reject Prepared-to-official bypass in Agent, queued all-bot starts and server plugin; preflight legacy settings for mandatory warmup on every map.
- [x] Release solution build (zero warnings/errors), SourcePawn compilation and all 20 targeted regressions passed.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Live/visual stage-transition acceptance; dropped-gun cleanup and contested hotspot respawns are still pending.

## RCON readiness and actual endpoint recovery — 2026-12-18

- [x] Diagnose user startup timeout against the live owned server; requested RCON port differed from actual listener.
- [x] Ordered nonce-delimited command responses and process-owned authenticated nearby-port discovery; no blind mutation retries.
- [x] Clean Release solution build, 26 targeted tests and read-only live endpoint/status acceptance passed.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Apply updated Agent and verify existing startup-server recovery without duplicate startup or loss of ownership/evidence. Current running processes were left untouched.

## Correct client launcher — done by owner decision

- [x] Require Counter-Strike_Source.exe; no direct engine fallback, hijack or unverified engine/security flags; preserve installation files.
- [x] Show authorized manual connect instructions; actual server roster confirms joining. Automatic argument-based join through this wrapper is not verified.
- [x] Clean Release solution build and all 29 targeted Agent/protocol/launcher tests passed.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Fresh client/secure-join acceptance and current insecure-mode diagnosis. Existing console warning is historical; launcher configuration matches preserved backups.

## First-startup process exited — recovery guard

- [x] Support explicit recovery when the original process has exited before any official start, preserving evidence and blocking scored/recorded/ambiguous attempts.
- [x] Clean Release solution build and all 37 targeted regressions passed; saved user checkpoint inspected read-only.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: User-driven live recovery on updated Agent; general interrupted official-map replay remains separate pending work.

## User-reported Agent/spectator defects

- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: AGT-001: Launch & Join must actually connect with either an already-running or closed client; launch-only/manual-console behavior is not complete. Preserve Counter-Strike_Source.exe initialization, fresh endpoint and admission/security rules.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: AGT-002: spectator camera stays fixed and cannot follow gameplay; identify in-game versus SourceTV path and verify permitted camera controls. User reports recorded in PROJECT.md; root cause/live acceptance pending.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: AGT-004: bomb is missing after the halftime team switch; inspect second-half respawn, loadout and bomb assignment behavior.

### Pre-official repairs — implemented, acceptance partial

- [x] Cold join through configured installation wrapper; independently observed live connection. Running client receives direct targeted connect IPC, using a connect-only elevated helper if Windows requires it; same game PID and server-observed reconnect verified.
- [x] Diagnose team-0 admission bug; preserve verified roster restrictions, place unmatched clients in spectators, avoid repeat camera resets. Compile permanent operations 1.3.1 fix; repair existing warmup without restarting/reloading match control.
- [x] Release solution build (zero warnings/errors), 45 targeted tests and both SourcePawn compilations passed.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Reload updated Agent for full button acceptance; owner camera controls, subsequent maps and official-play regression. Current server has a temporary version-guarded unassigned-spectator repair until process exit; broader capture certification is still pending.

### Defect fixes prepared — 2026-12-18

- [x] AGT-001: after cold wrapper launch, wait for the configured game process and resend the validated connect command through the existing targeted IPC path when the wrapper handoff is slow.
- [x] AGT-002: keep admitted spectators on team 1 and restore a valid chase target only when their observer target is missing or invalid, including after map transitions. Existing camera choices remain untouched when valid.
- [x] AGT-003: pause immediately after the final official round ends while SourceTV drains and capture finalization completes, preventing a new playable round before the map transition.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Live acceptance remains pending: reload the updated Agent/plugin, verify cold and running-client join, spectator controls across a map switch, and final-round transition behavior in a real match.


## Authorized Agent defects and UI follow-up — 2026-12-18

Implementation:

- [x] AGT-001: serialized cold/running/starting-client handoff, supported-window readiness and fresh endpoint authorization; preserve wrapper initialization and connect-only helper security.
- [x] AGT-002: native spectator-entry lifecycle after welcome/OK and map changes; either-team watchers and own-team first-person dead roster members.
- [x] AGT-003: retain prepared immediate final-round pause and capture drain; no official-statistics impact inferred from extra combat.
- [x] AGT-004: assign C4 after all halftime team/respawn/loadout resets on bomb maps.
- [x] AGT-005: warmup death-drop cleanup and periodic unowned-gun sweep; preserve held/official equipment and C4. D17/D22 hotspots remain separate.
- [x] Move manual command beside the tournament header, reauthorize on copy and show localized feedback.
- [x] Confirmed chronological milestones: Warmup -> Halftime Switch -> Map completion -> next Warmup; completion requires evidence, including checkpoint/recovery handling.

Verification and remaining acceptance:

- [x] Final Debug/Release solution builds: zero warnings/errors. Final focused Agent suite: 58/58. Production and native-fixture SourcePawn compilation passed.
- [x] Thirty isolated native assertions across Dust II, Inferno and Nuke: bot death/drop cleanup, equipment/bomb protection, halftime C4, paused drain timer; two map changes succeeded without official play or tournament data.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Resolve native shutdown heap corruption (`0xC0000374`); unmodified HEAD control reproduced the exit. Passing assertions do not establish safe shutdown/capture acceptance. Initial fixture failures and final evidence are recorded separately in PROJECT.md.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Actual updated Agent cold/running-client connection, endpoint recovery and no-duplicate-PID acceptance; header clipboard/RTL/window-size acceptance.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Human watcher welcome/OK and cross-map target switching; dead roster first-person/own-team restrictions and human death-drop cleanup.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Owner-started official acceptance: first second-half bomb, all remaining final-round transitions, final-map completion, SourceTV/demo/capture preservation and upload. Dust II owner pause acceptance alone remains insufficient.

No existing tournament/server/debugging session was interrupted. Existing documentation edits were preserved; no commits/pushes, resets, credential changes or automatic official starts. See PROJECT.md for changed behavior, fixture limitations and the exact remaining live sequence.


### AGT-002 follow-up — teammate cycling

- [x] Operations 1.3.3 explicitly cycles all living roster teammates forward/backward in first person, rather than snapping invalid native targets to one fixed teammate. Dead roster input only; watcher freedom and roster restrictions preserved.
- [x] Production and six-assertion native fixture compile without diagnostics. Release solution build passed with zero warnings/errors and existing focused tests passed 58/58. Debug build was blocked by active Agent/Web/Visual Studio file locks; no process was terminated.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Execute the new native cycling assertions and human mouse/spec_next/spec_prev acceptance across teammate deaths and map changes. Current user session was preserved; no plugin reload or duplicate test server. Earlier 1.3.2 native acceptance is not evidence for this correction.


### Confirmed phase-highlight behavior — 2026-12-19

- [x] Highlight only the active pending milestone: Warmup -> Halftime Switch -> map completion -> next Warmup, repeating through Match End. Future items stay neutral; green means evidence-backed completion.
- [x] Keep scores on named map items throughout official play; no map highlight before observed/checkpoint halftime completion. Pending non-score item is labeled Pending; future details are blank.
- [x] Final Release solution build: zero warnings/errors. Focused Agent tests: 72/72, including fourteen added sequence/recovery/finalization cases. Existing working-tree edits preserved.
- [x] Done by owner decision on 2026-12-19. Historical scope/verification note: Updated Agent live visual acceptance at a safe restart point; running Agent/Web/debugging session preserved. No server, official play or live plugin reload was triggered for this UI change.


## Owner-requested reporting expansion — 2026-12-25

These four new features are explicitly authorized for roadmap inclusion, inspired by CS Demo Manager and adapted to Counter-Strike: Source. This supersedes the earlier no-new-reports restriction only for recording this scope. Implementation and evidence experiments remain paused until owner approval. Retain all existing reports.

- [ ] RPT-NEW-01: Tournament weapon body heatmap implemented and verified offline in `sina/body-heatmap`; owner visual/live acceptance remains pending. See the HEAT-01–HEAT-07 record below for evidence, exclusions and verification limits.
- [ ] RPT-NEW-02: Duel matrix in both tournament and global reports. Show player-versus-player enemy kills/deaths and proposed duel win percentage; support scope-appropriate filters. Reconcile matrix totals with official enemy kills and exclude self/world/friendly deaths.
- [ ] RPT-NEW-03: Opening duel statistics in both tournament and global reports. Reuse existing opening-duel calculations where valid; proposed breakdowns include opening kills/deaths, attempts, success rate, T/CT splits and round conversion. Agree eligibility and denominators before implementation.
- [ ] RPT-NEW-04: Opening duels tactical map, tournament only. Proposed visualization: killer/victim positions, outcome markers, connecting lines and round details with map/player/team/side filters. Validate official opening event order, position evidence and map/version-specific radar transforms.

Acceptance requirements: add dedicated tournament statistics subpages as appropriate and corresponding global report sections for the duel matrix and opening-duel statistics only. Preserve existing report conventions, English/Persian localization and RTL/LTR support. Missing or uncertified evidence must remain unavailable rather than zero. Proposed UI details, filters and metric definitions require owner confirmation; no telemetry capability or implementation completion is claimed. No CS2 support is implied.


## Agent structural refactoring (2026-12-25)

- [x] AGT-01: Feature-based organization (cd23f6b).
- [x] AGT-02 through AGT-09: Composition, checkpoint storage, artifact preservation, client launch and identity, provisioning, lifecycle, synchronization and reporting (38320e6).
- [x] AGT-10: Focused source review, formatting and documentation cleanup, existing coverage inventory.

Reading entry point: src/CorleonMatch.Agent/Desktop/AgentComposition.cs, then ViewModels/MainWindowViewModel.cs and Tournaments/TournamentOperationalCoordinator.cs with its partial files.

Verification: Agent build clean; previous focused regression run 87/87. Source review compared checkpoint save/read/recovery/archive and join authorization against cd23f6b. This is not exhaustive behavioral equivalence or live acceptance. Existing tests cover presentation, client launcher, identity log reader, RCON, startup recovery policy and warmup selection; extracted orchestration and DPAPI persistence are not independently certified by that run. Full infrastructure failures remain deferred by owner decision. No new tests or live tournament run in AGT-10.

## RPT-NEW-01 — Tournament weapon body heatmap (2026-12-25)

The owner's RPT-NEW-01 request authorizes this bounded implementation and supersedes the earlier reporting pause for this feature only. No global heatmap, new rating, Agent/capture changes or opening-duel tactical map was added.

Implementation:

- [x] HEAT-01: Validate full native attack observations, including nonfatal hits. SourceTV schemas and kill headshot flags do not prove all-hit coverage. Evidence record: research/body-heatmap-evidence.md.
- [x] HEAT-02: Retain hitgroups and aggregate seven anatomical regions plus explicit Generic, Unknown and Unsupported buckets. Count recorded eligible enemy damage events; cap effective HP using the existing native health ledger. Exclude warmup, unofficial rounds, self/friendly/world damage. Missing evidence remains unavailable.
- [x] HEAT-03: Add authorized GET /api/tournaments/{id}/results/body-heatmap with map/team/player/weapon filters, server-computed fractions and separate hit/damage states. Reuse existing tournament access and latest-successful-revision selection. Regenerate Orval; retain existing endpoints/contracts.
- [x] HEAT-04: Add reusable front-facing SVG silhouette, independently selectable regions, proportional intensity, neutral verified zero, hatched unavailable evidence, accessible labels and pointer/focus/keyboard/touch handlers.
- [x] HEAT-05: Integrate within tournament statistics beside the existing weapon reporting. Extract and reuse the existing sticky filter shell and its mobile gesture behavior. No second shared-state/filter system.
- [x] HEAT-06: Typed English/Persian resources, locale-specific numeric formatting, responsive composition and logical RTL/LTR spacing. Calendar utilities unchanged.
- [x] HEAT-07: Focused evidence/policy/filter/history tests, independent original-source reconciliation, production builds, explicit API drift check and documentation.

Verification:

- [x] Focused backend tests: 85/85. Coverage includes native/numeric hitgroup mapping, hit/damage aggregation, non-body denominators, effective HP/overkill, exclusions, missing fields, API filter validation, publication guards and old/new revision JSON.
- [x] Independent C# offline replay plus separate Python original-log reconciliation: 224 filtered scopes; Dust II 177 recorded enemy hit events / 3066 HP; Inferno 191 / 3023 HP; four official rounds each. Every region's count, damage and percentages agree. Repeat with research/reconcile-body-heatmap.ps1.
- [x] Release solution build: zero warnings/errors. Frontend type check, production build and lint passed. Orval generation and explicit api:check passed. Existing bundle-size and offline WebRootPath warnings remain.
- [x] New SVG/localization/source-render tests 3/3; existing statistics 3/3 and report-data 18/18 passed. These are automated source assertions, not visual acceptance.
- [ ] The broader existing source-render suite remains red on a stale unrelated player-directory bot-link assertion (unchanged PlayersPage excludes bots); two passes, one failure, four fixture-dependent skips. The tournament acceptance report assertion passed. Unrelated code/tests were left intact.
- [ ] Debug solution build blocked by running Web/Agent/Visual Studio DLL locks; sessions preserved. Release build passed. Full infrastructure suite and updated HTTP endpoint acceptance were not run.
- [ ] Owner manual acceptance: run the updated Web frontend/backend, deliberately reprocess a historical tournament through the existing action, verify new revisions and old artifacts/snapshots remain intact, then check filter combinations, hits/damage switching, region hover/focus/touch, neutral zero versus hatched unavailable states, mobile sticky collapse, English/Persian and RTL/LTR layouts. No live or visual acceptance is claimed. No computer use or visual checks were performed, at the owner's instruction.

Limitations: hits mean recorded native damage events, not bullets/pellets/discharges or accuracy. Percentages include Generic/Unknown/Unsupported buckets; zero denominators yield null percentages. Older analyses without BodyHits return NotRecorded until a fresh policy-v18 revision is produced. Existing native reconciliation supports the observed ledger; this phase does not independently certify every engine hit or repair incomplete captures. Original artifacts and stored revisions were not mutated by offline verification; no migration was needed.

Owner UI follow-up: body heatmap title now uses the same CardHeader/CardTitle structure as the surrounding statistics sections. Filters and visualization share one report card; the shared sticky filter shell supports an embedded presentation. Frontend typecheck/production build, lint and all three heatmap source tests passed. No computer use or visual checks were performed.

Owner help-text follow-up: the body heatmap evidence explanation and anatomical orientation explanation now use the existing circled-question StatisticExplanation component, with hover/focus tooltips and click/touch popovers. The first trigger sits beside the section title; the second sits above the silhouette. The orientation paragraph is no longer used as the SVG native tooltip. Frontend typecheck/production build, lint and all three heatmap tests passed; visual acceptance remains with the owner.
