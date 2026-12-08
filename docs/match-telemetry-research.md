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
