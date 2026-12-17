# Reporting defect register

Purpose: track defects discovered during real tournament report acceptance. Fix one defect at a time, preserve original evidence and analysis revisions, and verify the resulting web report before closing an item. This is separate from the Agent/orchestration roadmap.

## Status rules

- [ ] Open: reproduced or awaiting investigation; distinguish confirmed facts from hypotheses.
- [x] Closed: correction verified against captured evidence and the web panel.
- Each entry records symptoms, evidence, cause, correction, and acceptance criteria. Never substitute zero for unavailable statistics.

## RPT-001 — ADR and assists unavailable

- [ ] Open — confirmed damage reconciliation defect.
- Affected tournament: `dfcffa88-9b30-4a48-8e59-9478b1b7b93c`, Dust2 and Inferno.
- Symptom: ADR is blank in Player performance; effective enemy damage is NULL for every player. Assist calculation is also gated by damage reconciliation.
- Evidence: latest analyses have successful round and kill reconciliation but `damageEventsReconciled=false` on both maps. Native attack logs exist and parse without errors.
- Confirmed cause on Dust2: SourceTV advertises the `player_hurt` schema but contains zero such events; `SourceDamageReconciliation` requires exact agreement with server attack logs. Inferno event inventory still needs direct verification.
- Proposed correction: use validated native server combat logs as the damage source when the demo has no damage observations; cross-check when observations exist. Confirm the prior telemetry design decision before implementation. Missing or conflicting evidence must remain unavailable.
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

## Investigation queue

- [ ] Audit every displayed player and team metric against the latest analysis and original captures; register each reproducible defect separately.
- [ ] Check map-level versus tournament-level aggregation, unavailable metrics, and report status wording. Do not treat unimplemented metrics as confirmed bugs without checking their contract.

## Working order

Discover and document reporting defects first; agree on each correction, implement and test individually, reprocess immutable captures, verify web output, then return to Agent and tournament orchestration.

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
- [ ] Open — confirmed frontend coverage gate defect in tournament-result-data.ts: sideWins rejects every map containing any ineligible round, including the trailing incomplete round intentionally excluded by RPT-002.
- Proposed: count only eligible completed rounds with known winner and CT team; validate their count and scores against authoritative completed map results. Do not ignore missing competitive rounds. Test halftime team switch and trailing incomplete rounds.

### RPT-010 — Pistol rounds won unavailable
- [ ] Open — hardcoded null in team comparison; no persisted pistol-round classification.
- Proposed: agree whether pistol rounds mean first competitive round of each half or actual weapon restrictions; derive from validated half boundaries and outcomes, verify custom tournament settings and restarts.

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
