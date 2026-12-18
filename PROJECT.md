# CorleonMatch project record

## Current direction - 2026-12-18

The owner prioritizes a playable tournament, then functional reports, then statistical reliability and production hardening. Earlier acceptance-first plans and session-specific restrictions are superseded. Continue implementing independent tasks when a test, metric or live acceptance is blocked. Record the blocker and move on; do not fabricate results or weaken security. Draft reports may use available evidence with explicit coverage; formal reconciliation and publication acceptance follow later.

## Active roadmap

### 1. Playability
- [x] All-bot two-map tournament completed; scores, demos and logs reached backend storage.
- [x] Abort reconciliation corrected; subsequent tournament started successfully.
- [ ] Complete human admission, launch/join, reconnect, pause/resume, map transitions and safe termination acceptance.
- [ ] Investigate dedicated server heap-corruption exit after successful capture upload; improve recovery and orchestration.

### 2. Functional reporting
- [x] Enable pinned development extractor; existing captures can be reprocessed.
- [x] Correct trailing incomplete rounds and prior-map log markers; reprocessed kills and rounds available.
- [x] Administrator tournament-wide reprocessing implemented; live endpoint acceptance remains pending.
- [x] Team performance chart selection and side wins implemented; side wins visually verified.
- [x] ADR server-log fallback and pistol round calculation implemented in d3b2f34; full acceptance pending.
- [ ] Implement bomb plants, weapon aggregates, streaks, clutches, utility, rating/MVP and accuracy where evidence permits.
- [ ] Connect shared historical reporting, player career/actions, reports and dashboard; use the defect register below for scope.

### 3. Reliability
- [ ] Independently compare report values with original captures; verify ADR/assists, reprocessing, missing coverage and aggregation.
- [ ] Investigate 15 failed infrastructure tests (48 passed in latest recorded run); do not claim full suite success.
- [ ] Exercise operational and telemetry edge cases, concurrency and recovery.

### 4. Production readiness
- [ ] Verify extractor isolation, deployment/runtime patches, retention, backups, rollback and clean-PC Agent installation.
- [ ] Review branch integration separately; preserve existing evidence and data.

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
- [ ] Implemented map counts, player combat and round-based side splits. Spatial heatmaps remain unavailable; independent reconciliation and live acceptance pending.

### RPT-023 — Economy report empty
- [ ] Open — economyReport hardcodes empty matches and rounds. Investigate actual purchase/balance evidence and coverage; agree spending and buy-type policy before deriving economy metrics. Existing captures may be insufficient.

### RPT-024 — Team chemistry report empty
- [ ] Implemented descriptive frozen-lineup pairs, map outcomes (including draws), sample control and nullable combat metrics. Tie/sample semantics recorded below; live acceptance pending.

## Dashboard findings

### RPT-025 — Summary metrics and trends incomplete
- [ ] Partially implemented: personal completed-map win rate bound to visible draft history; live counts/readiness preserved. Growth remains unknown; acceptance pending.

### RPT-026 — Favorite weapons empty
- [ ] Partially implemented: personal catalog-firearm kill shares bound in the five approved weapon slots. Dynamic favorite ordering deferred; v3 reprocessing and acceptance pending.

### RPT-027 — Match performance history empty
- [ ] Implemented personal completed-map counts/win rate for observed days in the last 30 local calendar days using original evidence receipt dates. Gameplay timestamps and live acceptance remain pending.

### RPT-028 — Monthly top players empty
- [ ] Open — no accepted ranking source. Reuse RPT-004/RPT-019; define month boundaries and ranking eligibility.

### RPT-029 — Recent activity empty
- [ ] Open — backend activity/audit feed not exposed. Define supported events, visibility, ordering and retention; avoid exposing sensitive audit data.

### RPT-030 — Player skill comparison empty
- [ ] Open — comparison aggregate not bound. Define skill axes, normalization, personal versus population scope; reuse RPT-016/RPT-020 and rating policy. Do not fabricate unavailable scores.

### RPT-031 — Monthly highlights empty
- [ ] Open — highlight metrics not bound. Reuse validated kills, clutch and streak aggregates (RPT-006/RPT-007); define monthly scope and ties.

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
