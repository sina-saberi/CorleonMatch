# Operation Sable Eagle â€” read-only reporting audit

Date: 2026-12-19. Tournament: `35b77156-da06-4fa5-aceb-8362ffe982b4`.
Run: `b8b73590-5571-4ec5-8289-4f3d9acabe50`.
Scope: inspect retained evidence and explain unavailable tournament statistics; propose fixes. No application changes, backend reprocessing, new extraction, server/game commands or capture mutation.

## Finding

The page accurately displays null metrics returned by the saved analyses. Both analysis jobs succeeded operationally, but official-round reconciliation failed for both maps. The failure prevents combat statistics from becoming eligible. This is a concrete evidence/reconciliation problem, not merely an unbound statistics screen. Whether each gap originates in recording, native extraction or round decoding remains unresolved.

| Saved diagnostic | Dust II | Inferno |
| --- | --- | --- |
| Map match | `6ecbf82c-2a40-4dc3-8352-784b2ceb6eca` | `30716c62-840c-419f-ad61-45e32a9004b3` |
| Analysis revision | `7eb23591-1347-4469-a781-4f0b18e86924` | `c33f8e3f-0bba-4ac0-8c69-abb9affc1547` |
| Revision status / attempts | Succeeded / 1 | Succeeded / 1 |
| Extractor / policy | 1.0.0 / tournament-statistics-v4 | 1.0.0 / tournament-statistics-v4 |
| Server score | Alpha 4â€“0 Bravo | Alpha 4â€“0 Bravo |
| Native structural integrity | Complete | Complete |
| Parser / property / event decoding errors | 0 / 0 / 0 | 0 / 0 / 0 |
| Unmatched round ends | **1** | **1** |
| Official server rounds | 4 | 4 |
| Reconstructed completed demo rounds | 4 | **3** |
| Saved round rows / eligible rows | 4 / **0** | 4 / **0** |
| Roster complete / team mapping valid | true / true | true / true |
| Server logs / combat logs complete | true / true | true / true |
| Server combat kills / demo death events | 27 / 27 | **26 / 25** |
| Round / kill / damage reconciliation | false / false / false | false / false / false |
| Assist coverage complete | false | true |
| Accuracy status | NotRecorded | NotRecorded |

All inspected player rows have identityResolved=true and null basic combat metrics. Dust II saved completed-round tick spans are 132â€“3055, 3393â€“6152, 6530â€“10321 and 10660â€“14170. Inferno spans are 185â€“5410, 5748â€“10246, 10581â€“14809, then an incomplete round starting at 15145 with no end/winner. These are saved extraction results, not a fresh decode proving bytes absent from the source demo.

## Retained inputs and storage evidence

Agent folder: `C:/Users/sinac/AppData/Local/CorleonMatch/Data/artifacts/b8b7359055714ec582894f3d9acabe50`.

- Dust II official capture: demo 1,290,304 bytes, console.log 625,881 bytes and l1219000.log 685,716 bytes, plus manifest. Every listed artifact matches its manifest byte count and SHA-256; all four files have matching upload receipts.
- Inferno official capture: demo 1,811,731 bytes, console.log 970,033 bytes, l1219000.log 686,801 bytes, l1219001.log 5,597 bytes and l1219002.log 405,072 bytes, plus manifest. Every listed artifact matches its manifest byte count and SHA-256; all six files have matching upload receipts.
- Both official manifests certify demo framing and telemetry continuity as Verified, with no listed structural problems, but overall certification remains Incomplete and firearm accuracy Unsupported. Other capabilities remain explicitly uncertified. This certification is distinct from the native parser's structural Complete label.
- Native logs contain four official score markers for each map: sequences 5â€“8 and 13â€“16, each progressing Alpha from 1â€“0 to 4â€“0. The structured CMCAP stream contains 2,308 / 1,070 events and 27 player_death records in Live phase for each map. These raw counts are not independently certified player totals and do not override the 26/25 Inferno reconciliation discrepancy.
- Retained MinIO analysis objects were retrieved read-only and both bodies match the SHA-256 in their object keys. Original demo/log objects were not independently downloaded from MinIO; upload receipts plus matching local source files establish historical upload acknowledgement, not a new verification of every stored input object.

## Why the page is blank

`SourceRoundDecoder` increments UnmatchedEnds for a non-restart round_end without an open start. `SourceOfficialRoundReconciliation.TryReconcile` immediately rejects any unmatched end and separately requires exactly the configured number of completed rounds. Thus Dust II has a decisive unmatched-end blocker; Inferno has both unmatched-end and completed-round-count blockers.

`MatchExtraction` requires round reconciliation before comparing kills, then requires kill reconciliation before exposing kills, deaths, headshots or eligible-round counts. Damage and assists depend on further reconciliation. The persisted nulls therefore flow through TournamentResults and TournamentStatisticsCalculator into IncompleteEvidence labels. Identified roster rows can still render independently. Operational run scores do not depend on these statistical eligibility gates.

Source references: src/CorleonMatch.Infrastructure/Telemetry/{SourceRoundDecoder.cs,SourceOfficialRoundReconciliation.cs,MatchExtraction.cs}; src/CorleonMatch.Application/Matches/Results/{TournamentResults.cs,TournamentStatisticsCalculator.cs}. Existing OfficialRoundReconciliationTests explicitly reject unmatched ends. No relaxation of those checks is justified by this audit.

## Proposed next work, in order

1. Inspect raw decoded round events from private offline copies of these two demos, with original order/ticks/payloads. Classify each unmatched end against recorded start/restart/official markers; do not simply ignore it or trim until scores match.
2. Locate Inferno's final-round end and the discrepant death events in original bytes/native records/server logs/CMCAP, tracing the SourceTV recording and finalization timeline. Distinguish missing capture bytes from decoder omissions. Demo structural completion and elapsed drain time alone do not prove final-event coverage.
3. Repair only a demonstrated recording/decoder/reconciliation defect and add focused regressions from the real failing sequences. Keep ambiguous facts unavailable. If an authoritative telemetry reconstruction path is needed, validate its identity, continuity, phase and event semantics independently before using it as a fallback.
4. Check Dust II's separate assist-coverage gap after round/kill recovery; the saved flag is false even with combatLogsComplete=true. Do not promise ADR, assists or rating recovery merely because kills become eligible.
5. Keep accuracy unavailable until eligible discharge and hit-association evidence is proven. Raw weapon_fire counts alone do not establish accuracy.
6. Only after offline verification, reprocess preserved backend captures under an appropriate revision/policy and compare real UI/API values. Do not overwrite history. A new controlled game is needed only if retained evidence cannot resolve a capture requirement.

## Verification and limits

Observed the signed-in statistics page; read authorized tournament/detail/analysis GET endpoints; read the two revision diagnostics in a PostgreSQL READ ONLY transaction ending in ROLLBACK; retrieved only existing analysis objects from MinIO; verified local manifest hashes and upload receipts. Temporary snapshots are under the user's Temp folder, without auth cookies or passwords. No new analysis revisions, retry requests, application code changes, builds/tests, game/Agent inputs, restarts, migrations, data resets, commits or pushes in this audit. Normal application startup was performed by the owner after the initial API connection was unavailable.


## Follow-up â€” recorded boundary correction (2026-12-19)

The owner authorized investigation, a demonstrated targeted correction, verification and subsequent reprocessing.

### New direct observations

Ran the configured SHA-256-pinned native extractor on private copies of both original demos through NativeExtractorRunner, with its normal resource limits and WSL service account. Both exited 0 with zero decoding errors, reproducing the stored records. Raw extraction files and full decoded-event lists are retained under the user's Temp/corleon-round-investigation-35b77156/map-{0,1} directories; originals were not modified.

- Dust II first round_end is tick 2, message index 17, winner 3, reason 11, message #Target_Saved. First official round_start is tick 132.
- Inferno first round_end is tick 4, message index 11, same payload; first official round_start is tick 185.
- Native logs place each Target_Saved and its Round_End after the matching run/map's Restarting 0â€“0 marker and before the first Live marker. Thus these are independently corroborated initial warmup terminations, not unexplained competitive round ends.
- Inferno's decoded final round contains five deaths. The terminal Tattaglia->Barzini ak47 death at server tick 40127 (CMCAP sequence 1067), and fourth round_end at the same tick (sequence 1068), occur in native logs/structured capture but are absent from the demo's decoded game-event stream. The saved stream ends with hltv_status at demo tick 19715; no final end was recovered by the repeated native extraction. This rules out merely misclassifying that event in SourceRoundDecoder; it does not independently prove whether recording/broadcast or lower-level decoding omitted it.
- Current plugin pauses the engine inside the final RoundEnd callback, then waits tv_delay+2 wall-clock seconds before stopping recording. SourceTV final-frame delivery under that pause is a suspected capture boundary, not a proven causal fix. The owner's retained automatic end-of-map pause and Agent orchestration closure are preserved; no plugin change/reload or gameplay experiment was made.

### Implemented correction

- SourceRoundDecoder retains leading unmatched events in diagnostics.
- SourceServerEvidenceDecoder counts Target_Saved ends only inside the selected run/map's initial zero-score Restarting->Live boundary. Cumulative other-map logs and Live events cannot supply this proof.
- Official-round reconciliation permits exactly one leading end only with that native-log proof, exact winner/reason/message, and a tick before the first reconstructed round. All configured official rounds, score transitions, timing, kill and damage checks remain required. Arbitrary/mid-match/duplicate ends and the missing Inferno final round remain rejected.
- Policy version advanced to tournament-statistics-v5 so later revisions identify the changed eligibility rule. Original revisions remain intact.

### Offline end-to-end verification

Executed the actual updated MatchExtraction and ExtractedAnalysisPolicy on the existing MinIO input objects and frozen PostgreSQL rosters/settings. Database access used a READ ONLY transaction ending in rollback. Extraction outputs used a temporary local IDemoStorage implementation, so this verification created no database revisions and wrote no MinIO analysis objects.

- Dust II: four eligible official rounds; round/kill/damage reconciliation true; all ten players have known kills/deaths/headshots; ordered advanced combat coverage true. Totals: 26 enemy kills, 27 deaths, one excluded team kill. Human player: 8 kills, 1 death, 4 headshots, 904 effective enemy damage across four rounds. Nine of ten players have known effective damage; assists remain unavailable.
- Traced Dust II's damage/assist gap to Clemenza taking 3 world damage (CMCAP player_hurt attacker=0, health 40->37, sequence 1484), which the native attack log does not record. The next Tessio->Clemenza attack reports 16 damage, health 21; native-log-only health accounting still has 40 before that hit and correctly refuses the mismatch. No guessed health correction or telemetry fallback was introduced.
- Inferno: zero eligible rounds and unavailable combat metrics, as required by its unresolved final-round evidence gap.
- 68 focused existing/new tests passed, including eight new recorded-boundary cases covering native proof, payload mismatch, duplicate/mid-match ends, other run/map, and Inferno's incomplete last round. Release solution build passed with zero warnings/errors. Required default Debug build was blocked by running Web/Agent/Visual Studio output-file locks; sessions were preserved. No frontend or HTTP contract change.

Live application/reprocessing verification is pending a rebuild/restart of Web by the owner through the normal debugging workflow. Do not reprocess with the old v4 Web binary. Full tournament aggregates will remain unavailable while Inferno fails coverage; recovered Dust II evidence must not be presented as complete two-map totals.


### Live reprocessing verified after owner restart

The owner restarted Web through the normal workflow. Confirmed its Debug application assembly contains v5 before mutation. Submitted one authenticated, fresh-CSRF retry request per original revision via the existing /api/matches/{mapMatchId}/analyses/{revisionId}/retry contract. Distinct request IDs were saved before sending; no unsafe request was automatically retried.

- Dust II new revision: fcadf125-bef9-4e13-a596-2c8106c33129, Succeeded, policy tournament-statistics-v5, one attempt. API confirms four eligible rounds and ten known basic combat rows, matching the offline result (human 8 kills, 1 death, 4 headshots, 904 damage).
- Inferno new revision: d3c191b1-0ac8-40b2-a955-6914617c5f21, Succeeded, policy tournament-statistics-v5, one attempt. Its final-round gap remains and no combat totals were promoted.
- Each map now has two revisions; the original successful revision remains available. Source captures were not replaced or edited. The two new revisions and ordinary derived outputs/snapshots are the authorized persistent changes.
- Signed-in browser: Matches shows v5 for both maps; Dust II has Alpha as winner in all four eligible rounds while Inferno round outcomes remain unavailable. Statistics renders a Dust II performance-by-map series, while full-tournament player totals, comparisons and awards remain incomplete because Inferno is not covered. Restored the browser to the original Statistics route.
- No game was started, no server/plugin/Agent controls were invoked, and no pause/capture timing change was installed. No commit/push. The remaining work is independent validation of telemetry recovery and final-frame capture behavior, not loosening statistical eligibility to make the current table look complete.
