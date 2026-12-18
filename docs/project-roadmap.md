# CorleonMatch project roadmap

This roadmap was explicitly requested by the owner for the tournament statistics phase. It is an authorized exception to the earlier three-document boundary; PROJECT.md retains prior history and unrelated backlog.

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
