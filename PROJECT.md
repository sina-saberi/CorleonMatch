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
- [ ] Open — unimplemented report, not a reconciliation failure.
- Evidence: tournament-result-data.ts returns rating=null; tournament-statistics-page.tsx hardcodes MVP placeholders. No agreed rating algorithm or persisted rating evidence.
- Proposed: agree on versioned rating/MVP policy, minimum coverage and ties; calculate from validated evidence, expose and bind results. Verify independently against fixtures and existing captures.

### RPT-005 — Best accuracy unavailable
- [ ] Open — missing telemetry coverage.
- Evidence: frontend calculates hits/shots, but current analysis leaves EligibleShots and EnemyHitShots unavailable because there is no stable shot identifier. Dust2 demo has zero weapon_fire events.
- Existing domain policy: uniquely matched enemy-hit firearm discharges divided by eligible firearm discharges. Do not equate damage events with shots or infer misses from missing data.
- Investigate server-side discharge telemetry and shot correlation; verify misses, penetration, multiple victims, shotguns, friendly fire and incomplete coverage. Existing captures may remain unavailable.

### RPT-006 — Best clutch unavailable
- [ ] Open — unimplemented report.
- Evidence: highlight hardcoded to unknown; no persisted clutch metrics in MatchPlayerResult or tournament result contract.
- Proposed: agree on clutch eligibility and ranking; reconstruct alive rosters and round outcomes from validated evidence, including objective wins, disconnects and suicides. Verify against existing captures before publishing.

### RPT-007 — Longest kill streak unavailable
- [ ] Open — unimplemented report.
- Evidence: highlight hardcoded to unknown; no persisted streak metric.
- Proposed: agree on reset boundaries (death, round, map), enemy kills and ties; calculate from ordered validated deaths, persist and expose. Verify existing captures.

### RPT-008 — Best utility player unavailable
- [ ] Open — unimplemented report and potential telemetry gap.
- Evidence: highlight hardcoded to unknown; no persisted utility metric. Native attack logs may support grenade damage after RPT-001; flash/smoke effectiveness is not established.
- Proposed: agree on utility scoring and coverage, distinguish damage from flash/smoke effectiveness; inspect actual captures before implementation. Never invent missing utility events.

Additional audit finding: team comparison pistol rounds, clutches, utility damage and plants are placeholders; weapon efficiency kills/headshots are also placeholders. Register individually during the next audit. Side-win aggregation also needs investigation because it rejects any ineligible round, including a possible trailing incomplete round.

## Team comparison findings

### RPT-009 — T-side and CT-side rounds won unavailable
- [x] Corrected and visually verified: eligible side wins match the final scores across both maps.
- Implemented: count only eligible rounds with known winner and CT team; require matching total and individual team scores. Verify halftime team switch and trailing incomplete rounds in the UI.

### RPT-010 — Pistol rounds won unavailable
- [ ] Corrected; acceptance pending: first official round of each played half, derived from ordered eligible rounds and side transitions.
- Agreed policy: first official competitive round of each played half, independent of equipment. Reject ambiguous side coverage or more than one side transition per map.

### RPT-011 — Team clutches won unavailable
- [ ] Open — hardcoded null; depends on RPT-006 clutch reconstruction and policy. Aggregate verified clutch wins by tournament team, without double counting rounds.

### RPT-012 — Team utility damage unavailable
- [ ] Open — hardcoded null; depends on RPT-001 damage coverage and RPT-008 utility classification. Aggregate effective enemy utility HP by team; distinguish unknown from zero.

### RPT-013 — Bomb plants unavailable
- [ ] Open — hardcoded null; objective event counts not exposed in tournament results. Dust2 native demo event inventory contains one bomb_planted event; competitive eligibility and planter team still need validation.
- Proposed: reconcile available objective evidence, attribute plants to the correct team and eligible round, exclude warmup/post-match events, and verify against existing captures. Missing objective coverage must remain unknown.

### RPT-014 — Weapon efficiency unavailable
- [ ] Open — unimplemented weapon-level report, not a failed aggregate calculation.
- Evidence: tournament-statistics-page.tsx hardcodes kills and headshots to null for AK-47, M4A1, AWP, Desert Eagle and USP; progress bars are also hardcoded to zero. MatchPlayerResult exposes overall kills/headshots but no weapon breakdown.
- Existing reconciled death evidence includes weapon and headshot information; historical captures are promising for recovery without new recordings.
- Proposed: persist revision-scoped weapon aggregates from eligible reconciled enemy kills; normalize weapon identifiers, expose tournament totals and bind actual values/bars. Agree on headshot count versus percentage, bar denominator, weapon selection and ties. Preserve null for incomplete coverage and distinguish verified zero from unknown.
- Acceptance: verify per-weapon kills/headshots against original logs and demo evidence, exclude friendly/self/world and noncompetitive deaths, reconcile aggregate totals across all weapons and maps, reprocess existing captures and verify web panel.

### RPT-015 — Performance by map restricted to three players
- [ ] Corrected in UI; verification pending.
- Original behavior: selected top three by kills regardless of metric.
- Agreed behavior: Alpha/Bravo radio selection, all members of selected team, existing kills/KD/ADR controls, distinct series colors. Default Alpha. No telemetry changes.

### RPT-016 — Players catalog career statistics unavailable
- [ ] Open — unimplemented cross-tournament aggregation. PlayersPage uses GetTournamentPlayerCatalog, which returns only ID, display name and bot flag; the four metric cells are hardcoded unknown and sorting uses placeholder zeros.
- Proposed: separate career report query, aggregate latest eligible analysis per map without counting reprocessing revisions twice, define match count/win rate and publication policy, reuse rating policy RPT-004, bind real nullable values and sorting. Verify bot and human identities, missing coverage and zero-match players.

### RPT-017 — Player actions disabled for all accounts
- [ ] Open — PlayersPage passes readOnly and self=false unconditionally to PlayerActions, including the signed-in administrator. Account mutations are not bound to the catalog.
- Proposed: audit actual account endpoints and each action; enable supported navigation independently of mutations, enforce administrator/self authorization server-side, distinguish bots from human accounts, implement missing operations rather than enabling mock mutations. Verify administrator, ordinary user, self and bot cases.

## Cross-tournament Reports module

### RPT-018 — Shared report data source and filters disconnected
- [ ] Open — reportMatches always returns []; ReportsPage uses player/tournament preview stores, not backend report data.
- Proposed: shared authorized report query layer with actual historical matches, roster identities, latest eligible revisions, explicit coverage/publication, date/tournament/map/side filters and live filter options. Prevent duplicate counts after reprocessing; distinguish unavailable/loading/error from verified empty and zero. Side filtering requires round-side evidence, not a single side per map.

### RPT-019 — Rankings report empty
- [ ] Open — depends on RPT-018, RPT-004 rating policy and RPT-016 career aggregation. Bind active players, matches, kills, average rating and ranking rows; do not show zero for unavailable data. Verify period and side filters.

### RPT-020 — Player comparison report empty
- [ ] Open — shared report source empty; bind historical player metrics and comparison selection with explicit coverage. Reuse career aggregation rather than mock account totals.

### RPT-021 — Weapon analytics report empty
- [ ] Open — weaponReport initializes empty buckets and never consumes matches; filters out weapons without shots. Depends on RPT-014 and RPT-005. Allow verified kills/headshots even if shot coverage is missing; keep accuracy and kills per 100 shots unknown.

### RPT-022 — Map analytics report empty
- [ ] Open — mapReport consumes empty shared source. Bind historical map counts, players, kills/deaths and side splits; validate against eligible round boundaries and actual map identifiers.

### RPT-023 — Economy report empty
- [ ] Open — economyReport hardcodes empty matches and rounds. Investigate actual purchase/balance evidence and coverage; agree spending and buy-type policy before deriving economy metrics. Existing captures may be insufficient.

### RPT-024 — Team chemistry report empty
- [ ] Open — chemistryReport hardcodes empty team results. Reconstruct actual historical team lineups and outcomes, aggregate player pairs without double-counting maps or revisions; agree minimum sample and tie policy. Existing roster and score evidence is promising but needs verification.

## Dashboard findings

### RPT-025 — Summary metrics and trends incomplete
- [ ] Open — overall win rate and historical growth are not bound to accepted reports; inspect readiness separately against live roster state. Preserve live player/tournament counts; distinguish no upcoming tournament from unavailable data. Reuse RPT-018 and RPT-016, define whose win rate is shown.

### RPT-026 — Favorite weapons empty
- [ ] Open — weapon breakdown not persisted/bound. Reuse RPT-014/RPT-021; define personal versus community scope and favorite ranking.

### RPT-027 — Match performance history empty
- [ ] Open — historical series not bound. Reuse RPT-018; validate 30-day match counts and personal win rate, date boundaries and missing coverage.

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
- [ ] Open — dashboard-recent-matches.tsx calculates victory solely from alpha > bravo, regardless of current player membership.
- Proposed: derive personal outcome from actual historical roster/team and authoritative map score; show neutral outcome for nonparticipants, distinguish draws, and use stable map match identity for row keys. Verify Alpha and Bravo wins/losses and nonparticipants.
