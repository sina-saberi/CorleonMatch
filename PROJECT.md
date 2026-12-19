# CorleonMatch project record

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

## Active roadmap

### 1. Playability
- [x] All-bot two-map tournament completed; scores, demos and logs reached backend storage.
- [x] Abort reconciliation corrected; subsequent tournament started successfully.
- [x] Done by owner decision on 2026-12-19. Historical scope/report: Complete human admission, launch/join, reconnect, pause/resume, map transitions and safe termination acceptance.
- [x] Done by owner decision on 2026-12-19. Historical scope/report: Investigate dedicated server heap-corruption exit after successful capture upload; improve recovery and orchestration.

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
