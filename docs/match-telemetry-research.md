# CS:S match telemetry: research and decisions

Research snapshot: 2026-12-08. Status: experimental, not production implementation.

## Purpose and agreed architecture

CorleonMatch must derive reliable match statistics and retain the ability to replay official map matches. Use SourceTV demos together with native server logs, not a demo-only pipeline. The controlled experiments established complementary strengths:

- SourceTV: original replay, positions, entity states, equipment, projectiles, round boundaries and recorded game events.
- Native server log: attacker/victim attribution, hit damage, armor damage, remaining health/armor, hitgroup, kills, and additional match events.
- Agent metadata: authoritative official match boundaries, map/match identity, roster and capture status.

The Windows Agent will collect artifacts; the existing .NET modular monolith will process them. Use a native extractor based on Demogobbler, invoked by the backend, with Windows and Linux builds. Do not introduce a separate processing microservice or container. The planned backend uses Wolverine durable processing, PostgreSQL normalized results and MinIO for original artifacts and extracted JSON. Manual upload is the initial integration path; the future Agent uses the same contract. Video/highlights are deferred. None of this pipeline is yet implemented in the production solution.

## Experiments and evidence

### Controlled human/bot recording

Fixture: corleon-controlled-test.dem (33,350,204 bytes), de_dust2, demo protocol 3, network protocol 24, 48,667 ticks, 12,027 frames, 730.005 seconds. SourceTV recording; human plus bots, team changes, disconnection/reconnection, bomb objectives and grenade tests. The test was not an official tournament.

Demoscope v1.0.0 served as a reference parser. Its exported game-event list contained 78 events. The experimental native C exporter, linked to Demogobbler, exported raw network messages and entity properties, including 106,079 entity updates, 77 entity deletion records, 1,118 user messages, 19 create-string-table and 24 update-string-table messages, and 210 game events. Native JSON was about 126 MB for the 33 MB demo; this is diagnostic output, not a final storage format.

The schema-driven prototype decoded 142 event definitions and all 210 game events without unread bits or payload decoding errors. All 78 reference events matched exactly in tick and field values.

| Recorded event | Count |
| --- | ---: |
| player_death | 38 |
| round_start | 16 |
| round_end | 17 |
| bomb_planted | 6 |
| bomb_defused | 1 |
| player_team | 28 |
| player_disconnect | 13 |
| hltv_status | 91 |

The schema defines player_hurt, weapon_fire, weapon_reload, item_pickup, ammo_pickup, player_spawn, grenade detonation and player_blind, but no instances of those events were found in the 210 recorded game-event messages. A defined event is not proof it was recorded.

Older fixtures include four-round-test.dem and three chub_*.dem recordings. Reference parsers opened them; the full custom pipeline has not yet been regression-tested across them.

### Historical identity

- The decoded userinfo string table supplies slot, name, connection user ID and network ID. In the controlled build the observed userinfo payload length was 132 bytes. Do not assume this layout for every protocol.
- SteamID64 (string) is the current linked game identity, using the existing ConnectedAccount entity. CorleonMatch user ID is the permanent application identity.
- A player can update their game identity if installation changes it; enforce uniqueness. Historical imported results retain the resolved application user ID and original recorded game identity. No official Steam ownership proof, hardware fingerprinting or installation persistence guarantee is required for this trusted LAN environment.
- Never identify players by display name. User IDs and entity slots are connection-scoped, and entity handles/serials distinguish lifetimes.
- The controlled human appeared as user IDs 3 and 16, both entity index 2, with the same network identity. Reconnection must merge statistics, not create a duplicate player. There were 19 sessions including SourceTV, 16 distinct bot sessions and two human sessions. Bots need match-scoped identities, not name-based merging. Exclude SourceTV from player statistics.
- Historical team membership uses team-change events and entity observations. Team membership at event time determines friendly fire, not the final scoreboard.
- Same-tick network message order matters: the third human team kill and disconnect happened at tick 39200. A tick-only lookup incorrectly applied the later unassigned team to the earlier kill. Preserve packet/message ordering and validate entity serials.
- The prototype classified 38 deaths: 32 enemy kills, 4 team kills, 2 self-deaths. Human totals across both sessions: 10 enemy kills, 3 team kills and 2 self-deaths associated with team switches. These are raw recording totals, not official performance totals.
- Manual replay confirmed the three human team kills (Perry, Ian, Mark). The third immediately preceded a recorded "Kicked from server" disconnect. Automatic team-kill punishment is a strong hypothesis, not a verified engine cause.
- The human's reported AWP kill was not present in either decoded event list; the owner suspected recording stopped before it. Do not fabricate missing events.

### Rounds and score

The prototype reconstructed 16 round starts: 12 normally completed, two draws associated with same-tick disconnections, one restarted, and one incomplete at end of file. Three Game_Commencing markers (ticks 33335, 37366, 40007) split the recording into four segments. The 17 round-end events include these markers. Preserve markers, never count them as wins. Interrupted-draw classification is inferred. The first eight completed rounds were T wins; subsequent segments reset game state. Do not combine segment scores as a single official result.

All 38 deaths were preserved; three fell outside active round boundaries (before first round, after a round end, and a team-switch self-death). All six plants and the defuse were assigned to rounds. Preserve post-round events separately; the final official eligibility policy must distinguish valid rounds, restart/abort, and incomplete capture. A demo without Agent metadata cannot prove a round was officially competitive.

**Scoreboard points are not kills.** The human's score rose from 2 to 5 after a bomb defuse at tick 36733 (PlayerResource score update at 36737), without an additional kill. Store in-game score, kills, deaths, objective contributions and application rating separately. Score resets, team swaps and reconnections must not erase historical events.

### Entity telemetry and utility

Raw property coverage includes health, armor, helmet, defuse kit, money, active weapon, inventory/ammo, positions, eye angles, flags, crouch, flash properties and projectile position/velocity/thrower. Availability is not proof of a validated metric. Some properties are sparse or repeated in full snapshots; do not interpret each observation as a new action.

Flash observations manually checked:
- Tick 22346: Bill 3.80275106 s, Shawn 5.53821516 s, both enemies relative to the human. Delta updates.
- Tick 30135: Ian 4.8032403 s, Perry 6.45981359 s, both friendly relative to the human. Full snapshots; later snapshots repeat values. Total recorded duration values 11.26305389 s, not necessarily measured full blindness.
- Projectile m_hThrower is available. Prefer validated entity handle ownership to proximity; correlate detonation and victim flash changes. Thrower-to-effect linkage, grenade model/type mapping, exact location and deduplication still require validation. The player's recollection alone is not attribution proof.

### Health discrepancy and limitations of demo-only damage

Individual DT_BasePlayer.m_iHealth was often twice the independently recorded PlayerResource health: 158/79, 116/58, 74/37, 32/16, 2/1. Of 208 temporally paired positive observations, 189 matched 2:1 and 19 did not. The cause is not established; do not globally divide health by two or assume exact temporal alignment.

The experimental PlayerResource-based pass recovered 127 sampled net health decreases totaling 2,986 HP. These are incomplete sampled observations, not exact hit damage, and may miss changes across boundaries. Do not attribute damage to a killer just because a death occurred. Demo-only damage dealt, exact armor damage, assists and ADR remain unvalidated.

### Native combat log experiment

A separate bot-only dedicated server on de_dust2, game build 11003710, used native logging and SourceTV. Startup-only commands succeeded after an earlier interactive attempt did not respond. The installation already contained MetaMod/SourceMod; no custom combat telemetry plugin was installed for this experiment.

Verified capture settings: log on, mp_logdetail 3, sv_logflush 1, tv_enable 1, tv_transmitall 1. Experimental auto-recording was enabled for this test only; production must use manual official recording.

Sample log evidence (names are bots):

| Attacker | Victim | Weapon | Damage | Armor damage | Health after | Armor after | Hitgroup |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| Zane | Dan | p90 | 45 | 7 | 55 | 92 | head |
| Zane | Dan | p90 | 45 | 7 | 10 | 84 | head |
| Zane | Dan | p90 | 11 | 1 | 0 | 82 | chest |
| Victor | Joe | ak47 | 106 | 15 | 0 | 84 | head |

Log lines contain timestamp (second precision), names, connection IDs, network IDs, teams, weapon, damage, damage_armor, health, armor and hitgroup. Native log also showed deaths, headshot flag, team scores, round starts/ends, connections and bomb events. Multiple attacks can share a timestamp; preserve line order. At inspection, 11 attacks and three kills were recorded. Final clean stop and demo integrity have not been verified, and cross-source reconciliation has not yet been implemented.

Raw damage may exceed remaining HP (106 against 100 HP; 16 against 4 HP). Preserve raw reported damage and effective health removed separately. Proposed ADR uses effective enemy HP removed per eligible round, excluding overkill and friendly fire. Define denominator, assist policy and handling of missing events before publishing metrics. Armor damage reported by the log and actual armor loss may differ; retain both only when independently known. Native friendly-fire damage still needs a dedicated test. Accuracy requires reliable shot count; hit records alone are insufficient.

## Production capture lifecycle (agreed)

One recording per official map match; no warmup recording. SourceTV itself stays enabled. For a normal three-map tournament there are three recording starts, three stops and three demo files, not three SourceTV enable/disable cycles.

Server baseline:
```cfg
tv_enable 1
tv_autorecord 0
tv_transmitall 1
log on
mp_logdetail 3
sv_logflush 1
mp_friendlyfire 1
mp_autokick 0
mp_spawnprotectiontime 0
mp_tkpunish 0
```

The automatic punishment settings are recommended for the Agent; validate support and actual values on the target build. Friendly fire remains enabled, with tournament policy handling penalties.

1. Load map, verify SourceTV readiness and prepare warmup. Do not record warmup.
2. Admin authorizes official start. Lock roster, apply competitive settings, stop warmup, coordinate restart and recording so the first official round is captured. Record an authoritative official-start boundary even if signon or setup events appear in the demo.
3. Start recording using a validated match identifier as filename. Capture relevant log range, including roster mapping and start marker. Logs may rotate; do not assume exactly one physical log file per match.
4. Continue recording through pauses/reconnections. Do not create a new player or recording just because a player rejoins. Handle crashes as explicit interrupted/partial capture, not fabricated completed matches.
5. After the final result is captured, stop recording, verify closure and integrity, preserve log boundaries, upload artifacts with match metadata. Retry idempotently; retain local copies until acknowledged.
6. Change map and repeat. Upload each completed map independently of the rest of the tournament.

SourceTV playback encountered CL_PreserveExistingEntity: missing client entity. HLAE was considered for offline playback; suppressHostError was suggested but not proven effective on this build. tv_transmitall 1 is a capture requirement to validate, not a guaranteed repair; the controlled fixture already reported it enabled. Do not treat successful parsing as proof of replay fidelity.

## Data contract and engineering rules

- Keep original demo and log immutable with checksums, parser version, protocol/build metadata and capture diagnostics.
- Normalize identities, rounds, combat events, economy, weapons, utility, objectives and sampled movement; derive application ratings in C#.
- Distinguish observed, derived, inferred, unavailable and conflicting values; never replace missing measurements with zero.
- Preserve source provenance, ordering and raw values. Correlate logs and demos using match/round boundaries, connection identity and event order; logs have second precision, demos have tick precision. Do not invent exact ticks for ambiguous log events. Do not double count kills or objectives from both sources.
- Keep tick time and wall-clock timestamps separate. Manual replay kick observation (09:51) differed from tick-derived time (09:48) by about three seconds; no arbitrary correction.
- Validate inputs and bound resource use. Native executable needs safe output paths, atomic completion, cancellation/timeout, UTF-8 handling and ABI/protocol verification before deployment.
- No production Python dependency is intended. Experimental Python passes are validation tools; integrate reliable native decoding into the extractor and keep business calculations in C#.
- Do not commit private recordings, raw logs, local player identifiers, IP addresses, executables or large diagnostic JSON to the repository.

## Experimental artifacts (local only)

Lab folder: D:/artifacts/corleon-demo-lab. Original recordings/logs are under the game installation's cstrike directory. These paths are research references, not runtime configuration.

| Artifact | Purpose |
| --- | --- |
| extractor.c / native-match.json | Native Demogobbler exporter and raw diagnostic data |
| decode-native-events.py / native-decoded-events.json | Schema-driven event validation |
| identity.c / userinfo.tsv / resolve-identities.py / resolved-identities.json | Historical identity and kill classification |
| reconstruct-rounds.py / reconstructed-rounds.json | Round lifecycle and out-of-round events |
| reconstruct-damage.py / reconstructed-damage.json | Sampled health-loss diagnostics |
| corleon-controlled-test.dem | Controlled human fixture |
| auto-20261208-0158-de_dust2.dem / l1208003.log | Bot-only native logging experiment (final integrity pending) |

## Follow-up: log parser and cross-source reconciliation (2026-12-08)

The research prototype now parses native combat logs into structured JSON, preserving source line number, raw event, server-local timestamp, connection IDs, team, weapon, reported health/armor damage, remaining health/armor and hitgroup. It classifies enemy, friendly and self-inflicted damage using the teams recorded on each attack line. The source timezone offset is not encoded in these logs; do not treat local timestamps as UTC.

A later snapshot of the same bot-only experiment produced these results:

| Metric | Result |
| --- | ---: |
| Parsed attack events | 314 |
| Enemy attacks | 309 |
| Friendly attacks | 2 |
| Self-inflicted attacks | 3 |
| Unparsed recognized combat lines | 0 |
| Provisional effective damage values | 309/314 |
| Demo kills | 55 |
| Log kills | 56 |
| Matching ordered kill prefix | 55/55 |
| Matching normal round results | 22/22 |
| Round starts in each source | 24 |
| Game-commencing markers in each source | 1 |

All 55 shared kills matched attacker user ID, victim user ID, weapon and headshot status. All 22 ordered round-result messages matched after separating the game-commencing marker. The log had one trailing kill not present in the demo snapshot. The files were copied sequentially from a live server, so differing capture boundaries are a plausible explanation; the additional event must remain unmatched rather than be discarded or counted twice.

Relative timing residuals, calculated from the first matched kill using a nominal 0.015-second tick interval, ranged from -0.38 to +0.58 seconds across the 55 matches. This supports correlation at the log's second-level precision for this fixture, not exact per-hit tick recovery or a general clock synchronization guarantee.

The demo decoder recovered 284 events with zero event-payload errors, including 10 bomb plants and four defuses. The native log independently contained 10 plant and four defuse triggers, plus 28 bomb pickups, 12 bomb drops, four defuse starts with a kit and one without a kit. Counts agree for plants and successful defuses; per-event objective correlation has not yet been tested.

Effective damage remains provisional: nonfatal hits use reported damage; a fatal hit may use the previously observed remaining HP when consistent with the reported damage. Five attacks have unknown effective damage rather than an invented starting HP. Validate respawns, missing hits, health changes and round boundaries before publishing ADR or assists. Friendly and self-inflicted attack capture is now observed in the native log; a controlled human friendly-fire test is still useful.

### Capture integrity and shutdown

The live demo snapshot was 4,882,432 bytes. Its initial header was not finalized (zero playback duration/tick/frame fields), and the native extractor reported an incomplete message at EOF, with no stop marker. It nevertheless emitted valid diagnostic JSON with 20,888 packets, 136,699 entity updates and 284 game events. This is partial recovery, not a successful complete-file parse. The experimental server ignored console shutdown input, so its identified test process was terminated and no srcds_win64.exe processes remained at verification. Original files and snapshots were retained; forced termination is not a production capture method.

Production ingestion must distinguish complete, partial and failed captures, validate final demo headers and stop markers, and retain unmatched events with provenance. A capture may only be declared complete when artifact finalization is verified. The Agent needs a dependable command/control and graceful shutdown mechanism.

### Local follow-up artifacts

- parse-server-log.py / parsed-combat-log.json
- combat-log-snapshot.log / combat-demo-snapshot.dem
- combat-native.json / decode-combat-events.py / combat-decoded-events.json
- reconcile-combat.py / combat-reconciliation.json

These are research-only files in the existing lab folder. No production code or private artifacts are added to Git. The reconciliation is an ordered-prefix comparison for this fixture, not a general merge algorithm robust to arbitrary missing or reordered events.

## Next steps in order

1. Harden the validated log-parser and reconciliation prototypes: obtain a cleanly finalized demo/log pair, validate effective damage and respawn boundaries, test log rotation and ambiguous same-second events, and generalize alignment beyond a matching prefix.
2. Investigate health decoding discrepancy, signon vs playback time, packet ordering, entity handle lifetimes and full/delta snapshot duplication. Validate against older fixtures.
3. Economy and purchases: distinguish exact events from inferred money/equipment changes.
4. Weapon usage and shot statistics; explicitly mark unavailable metrics.
5. Grenade lifecycle and effects, including confirmed thrower/target association and friendly flashes.
6. Movement and objective reconstruction, map coordinates and heatmaps.
7. Final versioned extraction contract, compact output, diagnostic and regression fixtures, cross-platform native build.
8. Only after extraction is reliable: design game-data domain and persistence, integrate manual ingestion/backend processing, then implement the Windows Agent and its capture lifecycle.

The roadmap is unchanged except for the approved addition of native server logs as a complementary source. Research findings are not claims of production readiness.

## Follow-up: finalized controlled capture and effective damage (2026-12-08)

Work-PC build 11003710, four bots on de_dust2, loopback dedicated server. Redirected Windows console startup failed with CTextConsoleWin32::GetLine; normal console startup plus authenticated local RCON succeeded. tv_stoprecord reported a 45.3-second recording; quit closed the native log and stopped the server. Demoscope 1.0.0 --check passed (one demo, zero warnings/failures), and all three recovered kills matched log order, attacker, victim, weapon and headshot. One normal round completed; the subsequent round was incomplete. SourceTV delay and general tail alignment still require testing.

19 attacks yielded 575 reported HP damage, 472 reconstructed effective HP and 103 overkill, assuming 100 HP at each observed round start. Fatal cases: 107 against 56 HP, 72 against 28 HP, and 27 against 19 HP. Three successive armor observations decreased by four although the log reported three armor damage. Preserve reported armor damage and observed armor loss separately. Do not treat this fixture as general proof of exact health reconstruction, assists or ADR.

Portable research scripts and filtered bot-only text/JSON fixtures now live under research/match-telemetry. The original demo, raw log and private real-match fixtures remain outside Git. Earlier native C/Python experiments remain on the unavailable home PC. No production code was changed.

## Original native research recovered

The original two C sources and nine Python scripts have been recovered into research/match-telemetry/legacy. See its README for the pinned Demogobbler revision, build instructions and limitations. The earlier offline-PC blocker is resolved for source recovery.

The original bot-only partial demo, filtered combat log, decoded event reference and reconciliation report are now tracked under research/match-telemetry/fixtures/original-bot-combat. This preserves the earlier partial-capture regression separately from the clean 19-hit fixture.

## Work-PC restoration and damage validation (2026-12-08)

GCC 13.5.0 in official gcc:13-bookworm rebuilt both legacy C tools from pinned Demogobbler 1774b5c1097e31c5baff9dd0d824f725acba75f5 without Ubuntu or CMake. See research/match-telemetry/scripts/build-native.sh. Run it in an external workspace containing the dependency and copied C sources using sh.

Original partial fixture: 20,888 packets, 136,699 entity updates, 284 events, zero property errors, no stop marker; 142 schemas, 284 decoded events with zero event errors. 55/55 demo kills matched the log prefix (56 log kills); 22/22 normal round results matched. Clean local demo: 748 packets, 4,815 updates, 23 events, zero property errors, stop marker present, 3,019 ticks, 45.285 seconds.

The PowerShell damage validator reconstructs 314/314 attacks under the 100-HP normal spawn and complete logging assumptions. Five previously unknown first-hit lethal attacks each reconstruct 100 effective HP. These are inferred, not independently observed. Total raw 8000, effective 7013, overkill 987. Enemy: 309 hits, 6903 effective; friendly: 2 hits, 38 effective; self: 3 hits, 72 effective. Excluding the unfinished final round removes 8 enemy attacks and 167 effective damage. For 22 completed rounds, provisional enemy damage/round: Victor 2103/22, Zane 1736/22, Joe 1574/22, Dan 1323/22. Not yet official ADR; phase eligibility, participation, respawns and missing events still require validation. Assists remain open.


## Step 8 closure and tournament policy (2026-12-08)

Confirmed players alone may participate; unconfirmed players may spectate. Lock roster and team assignments at official start. Reconnection restores the assigned team through existing verified identity, not display name or connection ID. The Agent controls halftime side switching while logical team membership remains stable. Roster changes normally require a new tournament; an administrator must retain an audited intervention path so enforcement cannot prevent match completion.

Official ADR is effective enemy HP removed divided by completed official rounds for the map. Exclude warmup, incomplete rounds, friendly/self damage and overkill. Individual participation-adjusted ADR, substitutions and advanced roster changes are deferred; retain original identity, connection, team, phase and round history for retrospective calculation. Unknown damage is not zero. Assist threshold remains configurable (40 HP research default); all qualifying non-killer enemy contributors to the victim's current life count in the prototype, excluding flash assists.

Step 8 is closed at research scope under normal-spawn/complete-log assumptions, not as production certification. Work-PC rerun: controlled fixture PASS (19 hits, 575 raw, 472 effective, 103 overkill, 3/3 kills, three armor discrepancies); original fixture PASS (314 attacks, zero unknown effective under assumptions, 8000 raw, 7013 effective, 987 overkill; enemy 6903, friendly 38, self 72). Completed-round enemy damage 6736, 55 eligible kills, 14 assists at 40 HP, 22 rounds. Synthetic assist boundaries PASS. Earlier statements that assists and ADR policy are open are superseded by this entry.

Remaining limitations: partial original capture, assumed spawn HP, missing or extra hits, reconnect/respawn health discontinuities, armor rounding, display-name grouping in bot prototype, authoritative phase markers and general cross-source alignment. These must be handled before production publication; preserve unknown/conflicting values and raw evidence. No claim of individual participation-adjusted ADR or exact per-hit tick recovery.

## Step 9 - Economy and purchases (started 2026-12-08)

Existing clean native extraction contains 11 DT_CSPlayer.m_iAccount observations, seven armor values, two helmet values and one defuser value, plus inventory handles. Entity 2 observed balances 1100, 1400, 4650, 1150, 1450; at tick 1609 four player balances were 4650, 2200, 2200, 4050. Subsequent decreases include 3500, 2900, 2150 and 2000. These are net balance changes, not verified purchases or rewards. Initial balance is not established by this fixture. Do not confuse m_iAccountID with money. Original 284-event fixture contains no purchase events; search of native log for purchased/money/buy/reward/equipment found no matches. Exact purchase logging is not established with current settings.

Next validation: inspect local VPK weapon definitions and game-build-specific price data; controlled clean capture with explicit starting money, individual purchases (weapons, grenades, armor, helmet, kit, ammo), failed purchases, pickups/drops, kill rewards and win/loss/objective rewards. Compare each against observed account and inventory transitions and native logs; determine whether additional server logging or a minimal future Agent telemetry hook is needed. Keep observed balances, confirmed transactions, inferred net deltas and unknown causes distinct. Account caps, loss streaks, team switches and restart boundaries must be tested before exact ledger reconstruction. No production changes.

### Finalized economy bot fixture

Build 11003710, loopback de_dust2, four bots, mp_startmoney 16000 (engine default 800, setting range 800-16000), tv_delay 0, verbose logging enabled. Clean stop after 91.1 seconds and graceful quit; native log closed. Native extractor: 1499 packets, 11442 entity updates, 30 game events, zero property errors, stop marker present, no parser error. Local artifacts: D:/artifacts/native-research/economy (economy.dem, economy.log, native.json, userinfo.tsv). Do not commit raw artifacts or temporary RCON configuration.

Userinfo maps entities 2/3/4/5 to Doug/Wyatt/Scott/Ron, connection IDs 3/4/5/6. First observed balances at tick 90: 12250/8450/12400/11700; inferred initial net spending 3750/7550/3600/4300 from configured reset balance, not observed item transactions. 2642 raw account observations collapse to 14 first observations or changes for these stable fixture slots. Three +300 changes (Doug tick 1516, Scott 2027, Ron 5232); at tick 2364 T balances each increase 3250, CT each 1400, consistent with logged T elimination win. Subsequent decreases Scott 650, Wyatt 2900, Ron 6950. Native log contains four kills, so exact kill reward attribution is not established for all events; do not assume one visible balance change per kill. No explicit purchase records observed. One completed round and one unfinished round. Preserve snapshot provenance and identity lifetimes; do not treat repeated full snapshots as purchases. VPK contains encrypted/encoded .ctx weapon scripts; AK47 file extracted locally but price not yet validated. Individual purchase tests and price catalogue remain open.

### SourceMod economy probe (2026-12-08)

Research-only SourcePawn source: research/match-telemetry/economy-probe.sp. Compiled with installed SourcePawn 1.12.0.7264 spcomp64, loaded on isolated Windows x64 loopback server, four bots, 16000 starting money. Probe never overrides prices or blocks purchases. The temporary deployed plugin was moved back to the local workspace after closing the test server; no production dependency added. Raw probe log is local only.

Observed 55 buy attempts, 30 price queries, 42 pickup events and 25 balance observations; zero item_purchase callbacks. CS_OnBuyCommand is pre-attempt, not success; CS_OnGetWeaponPrice may fire repeatedly (three quotes for one weapon) and excludes some equipment. item_pickup occurs before money deduction and includes free spawn items. OnGameFrame observes net balance, which can combine multiple transactions. Ordered per-client attempt balances, pickup evidence and subsequent balance observations together establish individual costs for several observed sequences, not a universal exact transaction contract. Example uid 3 tick 286: AWP attempt/pickup at 16000, next attempt at 11250, vesthelm pickup at 11250, next attempt at 10250, later ammo/vest attempts unchanged; frame 287 balance 10250. Observed costs AWP 4750, M249 5750, M4A1 3100, MAC10 1400, flashbang 200, vesthelm 1000, defuser 200. Starting money directly observed at 16000. Free knife/Glock/USP/C4 pickups observed. No successful ammo purchase verified. Test server was closed using its own window; this probe did not record SourceTV and native log closure was not confirmed.

Next: test a synchronous post-buy hook or result correlation for final attempts, failed purchases and intervening money changes; validate catalogue command (compiled but not invoked), other grenade/armor/ammo purchases, controlled drops/pickups and reward variants. Do not equate every attempt or pickup to a purchase. Step 9 remains open.

### Synchronous purchase boundary (2026-12-08)

Research source: research/match-telemetry/buy-boundary.sp. SourceMod DHooks pre/post observation of HandleCommand_Buy_Internal uses installed sm-cstrike.games signature on Windows x64 build 11003710; never changes arguments or return values. Direct DHooks CharPtr decoding produced invalid item strings in v1, so discard that attribution. V2 captures alias through CS_OnBuyCommand inside the observed boundary. Raw result code retained, not universally mapped. Four-bot loopback test: 35 calls and 35 aliases, 17 result-0 positive debits and 18 result-1 zero debits; no missing aliases or arithmetic mismatches. Observed item costs: AK47 2500, M249 5750, vesthelm 1000, defuser 200, elites 800, M3 1700, P228 600, AUG 3500. Ammo and redundant vest attempts in this fixture debit zero. Multiple same-tick calls remain separate. V1 and V2 logs preserved locally in economy workspace; test servers closed and deployed observer removed from active plugins. No new SourceTV capture in this experiment.

Limitations: build/ABI-specific detour and return-code semantics require independent validation; alias order with other plugins, nested calls, free purchases, successful ammo, blocked/invalid commands, human transactions, purchases outside buy zone, drops/pickups and Linux runtime remain untested. Price catalogue command compiled but not executed. Exact debit is observed, not necessarily a universal success indicator. Step 9 remains open pending catalogue, targeted cases and reward reconciliation.

### Engine price catalogue and economy regression (2026-12-08)

A temporary timer-driven catalogue probe invoked CS_GetWeaponPrice(client,id,true) on build 11003710, using a local four-bot server with starting money 800. 32 valid IDs returned prices; shield ID 30 was not valid. CS_WeaponIDToAlias returned empty names, so the catalogue maps IDs using the installed cstrike.inc enum. Defuser 200 is separately observed, not part of this default-price API result. The 800-money run produced no buy calls (consistent with bot_eco_limit 2000, not proof of an insufficient-funds rejection). Test server stopped and temporary plugin removed. Filtered bot-only fixtures economy-catalog.json and economy-buy-boundary.txt contain no human identity or private logs. test-economy.ps1 passed: 32 default prices, 35 sequential calls and paired aliases, 17 positive debits, 18 zero-debit attempts, 26450 total debit; observed paid calls matched catalogue or separately measured defuser price. This regression is fixture-specific and does not imply replenishment always costs the default price. Human purchases, insufficient funds, grenade limits, successful ammo, objective and loss-streak reward tests remain open. No production changes.

### Low-money purchase and reward fixture (2026-12-08)

Four bots, loopback Windows x64 build 11003710, starting money 800, bot_eco_limit 0, freeze time 1. Research-only economy-edge-probe.sp adds tick-stamped balance, round-end, death and objective observers to the synchronous buy boundary. Filtered economy-edge.txt contains 176 paired calls: result 0: 22 paid (22150 total); result 1: 26 zero-debit; result 2: 93 zero-debit; result 3: 15 zero-debit; result 4: 20 zero-debit. No arithmetic or alias mismatch. Result 2 is consistent with insufficient money in observed cases (AWP at 800, vesthelm at 800, defuser at 150); code 3 and 4 semantics not established. All failed calls retained without inventing spending. Five enemy kills each followed by +300 on next tick. Two completed elimination rounds, one win for each side, rewarded +3250 per winning player and +1400 per losing player, at ticks 2556 and 3861, respectively 390 and 339 ticks after round-end. Note Source engine team IDs 2=T, 3=CT; initial game-commencing marker winner 1 is excluded. No bomb objective events or consecutive losses captured in this run. Regression test-economy-edge.ps1 passed. Test server stopped, probe removed from active plugin directory. Remaining: objective rewards, loss streak escalation, account cap under real transactions, human purchase and replenishment/limit cases. No production changes.

### Controlled loss streak and account cap (2026-12-08)

Research-only reward-probe.sp forces nine outcomes using CS_TerminateRound on a loopback four-bot Windows x64 server, starting money 800, bot_eco_limit 16001. Six CT wins yield T balances 800,2200,4100,6500,9400,12800,16000 on both players: +1400,+1900,+2400,+2900,+3400, then +3200 actual credit at the 16000 cap. Forced winner balances did not increase, unlike natural elimination victories; therefore the forced API is not a valid simulation of all economic rewards. Following the winner reversal, CT balances rise 800 to 2300 to 4300 (+1500,+2000); preserve these observations but do not extrapolate to natural games. Forced TargetBombed and BombDefused reason codes are not actual plant/explosion/defuse events; no objective rewards validated. Final forced defuse outcome has no subsequent balance sample. Filtered fixture economy-reward.txt and regression test-economy-reward.ps1 preserve evidence. Server stopped and temporary plugin removed. Natural objective rewards and human purchase edge cases remain open. No production changes.

### Genuine bomb objectives and Step 9 closure (2026-12-08)

Two isolated four-bot runs, build 11003710, starting money 800, purchases suppressed by bot_eco_limit 16001. First run 15-second bomb timer: five plants and five explosions. First plant tick 4329 uid 5, explosion tick 5340, reward tick 5675: both T +3500, both CT +1400; no immediate plant credit observed. Second run 45-second timer: genuine plant tick 20985 uid 3, defuse tick 23452 uid 6, CT win reason 6. Reward tick 23787: both T +2700; CT uid 4 15150->16000 and uid 6 14550->16000. Cap prevents identification of nominal CT defuse reward or individual bonus. No immediate credit at plant/defuse in these samples. Two additional plants followed by T elimination wins, not explosions. Both servers stopped via window close; raw demos and logs retained externally; first demo extracted 6347 packets, 94 events, 39130 updates, zero property errors, no parser error, no clean stop marker. Second demo preserved but native extraction pending. Filtered objective fixtures and observer source saved. Step 9 closes at research scope: sufficient evidence for balance observations, debit records, raw result codes and objective/reward provenance; do not invent nominal amounts or treat every net change as a transaction. Deferred: uncapped defuse reward, human edge cases, cross-platform hook compatibility, precise attribution of all rewards and production integration. No production changes.

### Step 10 - Weapon usage and accuracy (2026-12-08)

Research-only weapon-probe.sp observed live weapon_fire, bullet_impact, player_hurt, player_death, weapon_reload and round events on Windows x64 build 11003710, four bots on de_dust2. Final raw capture: 524 fire, 826 impact, 142 hurt, 36 death, 6 reload, 16 start, 15 end. Demo native extraction: 12574 packets, 85434 entity updates, zero property errors, 182 decoded game events, zero event decode errors; missing stop marker and EOF parser error, so not a clean recording. SourceTV contains all 36 ordered death tuples (attacker/victim/weapon/headshot), 16 starts and 15 ends, but zero fire, impact, hurt or reload events. Live observer is required for reliable accuracy on this build. Filtered fixture weapon-events.txt and analyze-weapons.py use fixed bot team mapping only for this fixture. Completed gameplay rounds only, from start to end inclusive of events before end in stream order; exclude game commencing, incomplete and post-round events. Firearm-only count 471, 135 enemy damage events, 131 unique matched hit shots, accuracy 27.81%, 35 firearm kills, 12 headshot kills. Matching key round/attacker/weapon/tick; multiple hits per unique shot count once, ambiguous or absent shot keys remain unresolved; none in fixture. 15 non-firearm fire events excluded, 756 impacts, 6 reload events in eligible windows. Impact events cannot serve as shot counts; same-tick penetration/multiple impacts observed. Synthetic regression validates multi-victim, duplicate fire key, unmatched hurt, friendly/self exclusion, grenade exclusion and post-round/incomplete filtering. Python executed using existing gcc:13-bookworm container; no Windows installation. Reload weapon association, actual cartridge count for burst modes, shotgun pellets, dynamic teams/reconnect, effective HP joins and production readiness remain deferred. Accuracy here is observed matched fire-event accuracy, not independently proven cartridge-level accuracy for every weapon mode. Unknown associations must not be reported as confirmed misses. Raw capture retained externally under native-research/weapons. Server stopped, plugin removed, no production changes. Step 10 closes at research scope.

### Step 11 - Grenade lifecycle and effects (2026-12-08)

Research-only utility-probe.sp observed live grenade fire, detonation, projectile spawn/position/destruction, HE hurt and player_blind with m_flFlashDuration and m_flFlashMaxAlpha. Four bots, friendly fire enabled, Windows x64 build 11003710, five completed rounds. Five throws (3 HE, 1 flash, 1 smoke), all five uniquely associated to observed projectile spawn and detonation using owner, type and tick window. All spawn delays were seven ticks. HE reported damage: enemy 85, friendly 54, self 42; not a general effective-HP calculation. Flash detonation tick 960, uid5, two blinds at same tick: teammate 5.327 s, self 4.340 s, alpha255. Duration property is not independently measured full-white duration. Smoke detonation tick6188, projectile removed tick7333, approximately17.2 s entity persistence, not proof of visual coverage duration. Raw trajectory points sampled every eight ticks; player origin at fire is not exact projectile release origin. Three initial destroy-only records have no owner/spawn and are excluded. Fixture analyzer uses unique same-tick flash detonation to infer thrower; simultaneous or missing candidates unresolved. Synthetic enemy-flash and simultaneous/missing detonation cases pass; no live enemy-flash sample. test-utility.py passed. Native demo extraction 5719 packets, 45376 entity updates, 209 DT_BaseCSGrenadeProjectile updates, 84 decoded events, zero property and event decode errors; missing stop marker and EOF parser error, exit 1, partial file only. Demo contains no explicit grenade fire/detonation/blind/hurt events. Raw capture retained externally in native-research/utility. Server stopped and plugin removed. Step 11 closes at research scope; deferred live enemy flash, overlapping flash effects, exact smoke visibility, owner changes, per-purchase utility cost joins and production implementation. No production changes.

### Step 12 - Movement and map analytics (2026-12-08)

Reused partial weapon demo: 62852 DT_CSPlayer updates. Stable fixture userinfo mapping entities 2/3/4/5 to user IDs 3/4/5/6; entity 1 SourceTV excluded. Repeated type-2 snapshots with same handle do not reset generation; prefer non-local origin when both present; consolidate per tick. Research analyzer carries health/life/team/angles, excludes samples not confirmed alive, bounds segments to completed rounds and stable handle/team, rejects gaps over 16 ticks and horizontal speed over 400 units/s. Assumed tick rate 66.6667, not independently calibrated. Four players: 29240 alive position samples, 29076 accepted segments, 108 rejected discontinuities, 3465 excluded alive-state samples. Horizontal distances uid3 80881.050, uid4 67854.425, uid5 66479.004, uid6 69000.509 units; observed segment durations 446.925/446.610/443.925/410.235 seconds. 990 per-player 128-unit heatmap cells weighted by accepted segment duration, not total time alive. 35/35 victim locations and 19/35 attacker locations reconstructed from nearest preceding sample within 16 ticks; 16 attacker locations unresolved. Nine bomb plants with native XY coordinates, site IDs 208 and 211. No invented location for missing samples. Installed Dust2 VPK overview metadata pos_x -2440, pos_y 3383, scale 4.4, rotate 1, zoom 1.1. Unrotated arithmetic tested; texture orientation, rotation and site letter mapping not verified. Synthetic test-movement.py passes duplicate, teleport, death, round/handle, spectator, incomplete and location age cases. Limitations: static fixture identity, handle reuse after entity deletion needs stronger generation tracking, same-tick event order not guaranteed, stationary sparse samples not represented as full dwell time, distances/speeds approximate, no exact live ground truth, map visual calibration deferred. Source demo partial with EOF error as documented in Step 10. Raw analysis external native-research/movement. Step 12 closes at research scope for movement and spatial data, not calibrated visual overlay. No production changes.

### Step 13 - Unified telemetry contract (2026-12-08)

Research schema 0.1.0, build-contract.py and test-contract.py. Same weapon capture combines decoded demo rounds, userinfo, native-log combat analysis, live weapon analysis and demo movement analysis. Capture ID is demo SHA256; eight source/derived files fingerprinted with lengths. Four fixture identities, 14 completed rounds, 471 shots, 131 matched shots, six assists, 990 heatmap cells, 35 death locations, nine plants. One player has unknown effective damage and ADR, retained as null rather than zero. Economy and utility unavailable in this capture and explicitly null; other experiments must not be merged as if same match. Demo ticks, server ticks and native log line order remain separate; round count agreement only, no proven clock alignment. Combat display-name join accepted only for unique names in this bot fixture. Output 65291 JSON bytes, 7967 gzip bytes, raw telemetry excluded from size comparison. Deterministic rebuild, gzip roundtrip, aggregate invariants, null preservation and six negative mutation tests passed. Contract is a research prototype, not a general ingest schema: fixed workspace, fixture identity restrictions, assert-based validation, no independently established capture linkage for all derived inputs, no complete economy/utility sections or full event timeline yet. Partial demo and estimated metrics explicitly marked. Raw artifacts outside Git. Step 13 prototype closed at research scope; generalized validation, capture manifest and complete sections remain implementation requirements. No production changes.

### Step 14 - Extraction reliability (2026-12-08)

Research test-extraction-reliability.py runs seven genuine demos and five malformed copies in the existing Linux gcc:13-bookworm container. Initial regression exposed an actual false acceptance: replacing the eight-byte demo magic with BADDEMO! still produced exit 0 and byte-identical native JSON. Added independent 1072-byte header, HL2DEMO NUL magic and protocol 3/24 preflight to research wrapper; native parser itself unchanged. Clean acceptance requires schema 1, header record, exit 0, zero property errors, null parser error and stop marker. Final results: clean combat and economy clean; original combat, objective defuse, objective explosion, utility and weapons partial; all seven zero property errors. Empty, bad magic and short header invalid; mid-file and missing-tail truncations partial. All five malformed inputs rejected from clean status. Repeated clean extraction SHA256 identical. Report and synthetic copies external native-research/reliability. This is structural validation, not proof of authenticity, official eligibility or complete live telemetry. Header protocol allowlist fixture-specific. Missing-source contract checks, dynamic reconnect identity, capture manifest linkage, full resource limits, adversarial parser isolation, native Windows portability and durable ingestion idempotency remain unverified. No production changes. Step 14 structural reliability prototype validated at research scope.

### Step 15 - Domain and persistence design (2026-12-08)

Inspected existing Tournament aggregate, map/participant/team membership, start policy, ConnectedAccount Steam provider, EF mappings and AGENTS.md. Proposed design in match-telemetry-domain-design.md separates official map slot, execution attempt, locked roster, capture/artifacts, immutable analysis revisions and published projections. PostgreSQL for relational/query data, MinIO for immutable raw and dense telemetry; no new service. Existing host-or-admin authorization vs requested admin-only official start requires decision before implementation. Design-only scope; no production code, migrations or database operations. Step 15 design completed, pending implementation validation.

### Step 16 - Manual ingestion architecture (2026-12-08)

Design in match-telemetry-ingestion-design.md. Inspected actual Web authentication/CSRF, controller patterns, Wolverine discovery, repository, Aspire MinIO and production Dockerfile. MinIO adapter and durable Wolverine persistence not yet implemented. Proposed independent staging import, versioned capture manifest, verified streaming artifacts, immutable capture/revision, transactional durable dispatch, idempotency, bounded native execution, optional-source quality and explicit audited publication. Limits are provisional, not measured. No production implementation, package changes, migrations or runtime tests. Step 16 design completed; pending implementation validation.
