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
