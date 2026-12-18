# Firearm accuracy investigation — 2026-12-18

## Decision pending

No production capture changes or server dependencies introduced. Reliable accuracy remains unavailable. Existing SourceMod, SDKTools and SDKHooks are already prerequisites; prefer extending the existing Corleon plugin rather than deploying another plugin. Owner approval is required before changing capture architecture. No tournament was reprocessed in this investigation.

## Fresh offline evidence

Hash-verified the preserved original acceptance demos against artifacts/flash-evidence/evidence-index.json. Compiled a scratch variant of the current native extractor against pinned demogobbler 1774b5c1097e31c5baff9dd0d824f725acba75f5. The variant additionally retains raw svc_temp_entities envelopes; the deployed extractor and its hash pin were not changed.

| Actual records | Dust2 | Inferno |
| --- | ---: | ---: |
| Game events | 101 | 92 |
| weapon_fire | 0 | 0 |
| player_hurt | 0 | 0 |
| bullet_impact | 0 | 0 |
| weapon_reload | 0 | 0 |
| player_death | 33 | 27 |
| Temporary-entity messages | 582 | 565 |
| Temporary-entity declared entries | 1156 | 1157 |

Both probe runs exited 0, Complete integrity, zero game-event decode errors. Counts cover entire demos, including nonofficial intervals; they are not tournament totals. Only 8 and 4 clip1 property observations respectively: these are sparse network observations, not verified per-discharge ammunition changes. Attack timers, ammo, user messages, deaths, and native damage logs do not establish all misses or unique successful discharges.

Important open lead: demogobbler retains temp-entity bitstreams but does not decode their contained classes/properties in parser_netmessages.c. Our production extractor drops these messages. The new probe preserves their raw bits/counts for investigation. Some may encode firing effects, but their bullet classes, shooter identity, recipient filtering, burst/pellet semantics, and completeness have NOT been established. User-message types likewise have no validated discharge/hit contract. We cannot conclude that historical recovery is impossible, or publish accuracy from these candidates. Decode and independently reconcile this path before ruling it out.

Local outputs: artifacts/accuracy-investigation/de_dust2-v2.json, de_inferno-v2.json, inventory-v2.json. The initial scratch probe had an invalid JSON separator; those outputs were rejected and retained. The corrected probe was rerun on originals. No source evidence was rewritten.

## Existing live research, independently replayed

research/match-telemetry/research-notes.md Step 10 documents a previous four-bot observation: 524 live fire / 826 impact / 142 hurt events, but zero corresponding events in its SourceTV extraction (which was incomplete at EOF). The filtered fixture replay passes: 471 firearm fire events, 135 enemy damage events, 131 uniquely same-tick-matched hit shots across 14 completed rounds. This is prior live research, not a fresh controlled experiment or certified accuracy. The research analyzer's static teams and round/attacker/weapon/tick key are unsuitable for production; unmatched hits and ambiguous fire keys invalidate coverage. Multiple damage events or impacts must never count as multiple successful discharges.

## Proposed implementation for approval

1. Finish offline temp-entity decoding and compare firing candidates against the retained live weapon fixture where matching original raw captures remain available. Historical accuracy stays NotRecorded/IncompleteEvidence unless full discharge and hit coverage can be demonstrated.
2. Instrument the existing corleon_match.sp with observational weapon_fire, player_hurt, impact and available SDKHooks callbacks. SourceMod documents FireBulletsPost and TraceAttackPost, but signatures alone do not prove CS:S hook availability, callback ordering, per-cartridge semantics or exact association. Record callback order and capability results before choosing an association rule. Never associate by nearest tick alone. If existing callbacks cannot establish an unambiguous discharge scope, report that finding before proposing DHooks or another dependency.
3. Use run/map/capture-session plus monotonically increasing event sequence as raw identity; each independently observed firearm discharge gets a stable session/sequence ID. Preserve engine tick, callback ordinal, weapon class/entity generation, client connection generation/userid, roster player ID, bot flag, frozen tournament team, current T/CT side, official round ID, and phase. Avoid names as keys. Preserve raw fire/hurt/trace/impact events and explicit associations, including rejected/nonofficial observations. No Steam-ID requirement for bots.
4. Count one shotgun shell discharge, regardless of pellet count. One discharge hitting several enemies or penetrating several surfaces is one successful shot. Multiple automatic/burst cartridges require independent observed IDs; do not infer them from mode or damage. Count success only for confirmed enemy firearm damage, excluding friendly/self, knife and grenades; miss means complete observed discharge scope with no enemy hit, never merely an absent hurt event in an incomplete stream. Gate scoring by both lifecycle phase and finalized official round boundaries; exclude warmup, freeze time, pauses, restarts and post-round fire.
5. Add versioned structured evidence records to existing native game logs via LogToGame, keeping the Agent's current capture/hash/manifest/upload path. These logs are already copied and uploaded; arbitrary new sidecar filenames are currently rejected. Validate line-size limits and safe encoding; raw trace-volume logging may require a dedicated allowlisted artifact if log limits cannot safely accommodate it. Such an artifact change needs approval. Include explicit session start/end, per-session event counts, round boundaries, capability/schema version, flush/close evidence and gap/reload diagnostics. Missing footer, identity, association, contradictory duplicate or incomplete coverage blocks accuracy.
6. Decode immutable evidence into the existing revision-scoped extraction and player/weapon breakdowns; use FirearmAccuracy only after independent coverage checks. Reprocessing reads preserved artifacts, never regenerates telemetry or modifies old revisions. No report page or unrelated statistic changes. Legacy captures remain honestly unavailable unless the offline recovery path is proven.

## Controlled experiment gate

No game, dedicated server, Desktop Agent, Aspire, development server or GUI launched. Fresh controlled engine experiments remain pending approval; the earlier session explicitly prohibited launching them. Offline replay and three inventory regression tests passed. These checks do not prove engine behavior.

After approval, use an isolated loopback server and disposable capture, preserve originals, and record independently counted ammunition/discharge ground truth and callback order for:

| Scenario | Required observation |
| --- | --- |
| Pistol misses and single enemy hit | Every actual discharge, including misses; exactly one successful shot per hit discharge |
| Automatic fire; Glock/FAMAS bursts | Every actual cartridge separately; multiple discharges in a tick stay distinct |
| M3/XM1014 pellets | One discharge per shell; multiple pellet damage events collapse to one success |
| Penetration and multiple victims | One successful discharge despite several impacts, victims or damage callbacks |
| Friendly/self, knife, HE, armor-only hit | Explicit classification; only qualifying enemy firearm damage can score |
| Bots/humans, reconnect, halftime, weapon switch | Stable generation-aware player/weapon identities and correct team snapshots |
| Warmup/pause/restart/round end | Raw observations retained, zero ineligible discharges scored |
| Plugin reload, truncated log, duplicates | Coverage invalidated or idempotently deduplicated; no fabricated misses |

Do not enable production accuracy until this matrix passes against actual engine captures.

## Reproduction and references

Run python -B research/accuracy-evidence/prepare_probe.py src/CorleonMatch.NativeExtractor/extractor.c <new-scratch-source>; compile/link against the pinned demogobbler headers/library using the existing extractor build flags. Never replace the deployed binary. Run the scratch binary with input.dem --output <new-json>, then python -B research/accuracy-evidence/inventory.py <json>. python -B research/accuracy-evidence/test_inventory.py checks schema versus actual events and visible decode errors. python -B research/match-telemetry/scripts/test-weapons.py replays the prior weapon fixture.

SourceMod hook declarations: https://www.sourcemod.net/new-api/sdkhooks/__raw . Temporary-entity hook API: https://sourcemod.net/new-api/sdktools_tempents . Neither reference guarantees a lossless shot ledger for this engine build.
