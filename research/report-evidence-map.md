# Existing reports — evidence and capture contract

2026-12-18. Clarification/design record, not implementation approval or capture certification. Companion: research/report-requirements-clarification.md. Scope: make existing reports work; add no reports or speculative statistics. Bots participate as ordinary ranked players. Maps and tournaments are distinct units. Agent orchestration is a later discussion.

## Source policy

Prefer reconstruction from original demos wherever completeness, identity and ordering can be demonstrated. Store source facts rather than only today's statistics, so formulas and extraction can change without reenacting matches. Use native server logs or versioned live telemetry for facts the demo omits, or whose recovery remains unproven. Keep complementary sources for reconciliation; neither a schema definition nor an observed property proves complete coverage.

Demo playback does not reproduce the original authoritative server simulation or regenerate arbitrary missing SourceMod callbacks. Unimplemented decoding may still unlock facts already in retained demo bytes. This makes demo preservation valuable without making demo-only capture sufficient.

**Required outcome:** after upload, all raw inputs needed by the agreed reports are durably present, or a specific failed/unsupported capability is reported. Later extraction should not require replaying the human tournament. No finite capture contract guarantees every conceivable future metric; expand it deliberately if report requirements change.

## What was actually checked

Source snapshot inspected: 7f8e751, plus the current report clarification documents. This pass reread existing generated native JSON for the two acceptance maps, using the existing bit reader; no game/server/Agent launched, no new native binary deployed and no historical artifacts changed. These are whole-demo observations, not official statistical totals.

| Actual recorded evidence | Dust2 | Inferno |
| --- | ---: | ---: |
| round_start / round_end events | 5 / 4 | 5 / 4 |
| player_death | 33 | 27 |
| bomb_planted | 1 | 2 |
| player_team | 10 | 10 |
| weapon_fire / player_hurt / bullet_impact | 0 / 0 / 0 | 0 / 0 / 0 |
| bomb_defused / bomb_exploded | 0 / 0 | 0 / 0 |
| HE / flash / smoke detonation, player_blind | all zero | all zero |
| Decoding errors in this event inventory | 0 | 0 |

Both saved native outputs label structural integrity Complete. Both contain player origins, team/life/health observations, PlayerResource health/alive flags, account balances and sparse weapon/ammunition properties. Their death/round evidence has previously supported accepted reporting with server-log/context reconciliation. Zero observed objective/grenade events does not establish that the mechanism would capture them if they occurred.

Additional candidate: DT_BaseAnimating.m_nMuzzleFlashParity has 409/450 observations across retained entities. A parity observation is not a discharge: entity/weapon ownership, counter wrap, snapshot repetition, omitted changes and weapon-mode semantics require investigation. Do not convert these counts into shots.

Prior offline probe found 582/565 temporary-entity messages (1156/1157 declared entries). Their classes, recipient coverage and hit association remain unproven. User-message records also exist without a certified shot contract. Research/match-telemetry/research-notes.md documents earlier live/server versus demo comparisons, economy probes and partial spatial reconstruction. Those fixture-specific results are research evidence, not universal production guarantees.

## Report-to-evidence map

**Demo preferred** means a viable extraction route with stated conditions, not unconditional demo-only certification. **Live required now** means current demo recovery is insufficient/unproven; reevaluate if independent demo research establishes coverage. **Application** means domain context, not combat telemetry.

| ID / existing report fields | Raw facts to retain | Preferred reconstruction and required supplement |
| --- | --- | --- |
| E01 Map/tournament counts, recent history, outcomes, wins and win rates | Stable run/map/attempt IDs; frozen roster; actual participation; finalized official rounds/scores; tournament completion; gameplay dates | Application context plus demo rounds and live phase/score markers. Do not substitute upload/reprocessing dates for gameplay time or count a retry twice. |
| E02 Kills, deaths, most kills, KD, KDA, friendly fire | Ordered deaths: victim, attacker, weapon, headshot, cause; team/side and identity at event; damage contributors for assists | Demo deaths preferred, reconciled with native kills/suicides and official boundaries. Count enemy kills separately from all deaths; derive KD from totals, not averages of per-map KD. |
| E03 Headshot count/percentage, weapon HS leader | Death headshot flag and weapon; enemy kill denominator | Demo death evidence preferred. These are headshot kills, not all head impacts. Missing flag is unknown. |
| E04 Effective damage, ADR, assists, career support | Damage source/victim; HP and armor before/after; raw damage; weapon/type; contributor history; ordered events and boundaries | Live required now: native attack logs preserve damage omitted by demos. Versioned live events should add exact ordering/identities/health context. Demo health transitions can corroborate, not attribute every hit. Preserve contributors to recompute the existing 40-HP assist policy. |
| E05 Accuracy, most accurate, shots, weapon accuracy, kills per 100 shots | Every eligible discharge including misses; unique actual discharge ID; shooter/weapon generation; all associated damage/trace observations; explicit association certainty and capture coverage | Finish demo temporary-entity/user-message/parity investigation first. Live required now unless lossless recovery is established. Event name, tick, damage count or clip decrement alone cannot certify discharge identity. One shotgun shell or multi-victim penetrating discharge may produce many observations but at most one successful shot. |
| E06 Weapon kills/share/category/popularity/users/specialists/variety, favorite weapons | Death weapon and stable owner; catalog aliases/category version; full uncatalogued weapon keys; participation | Demo deaths preferred. Derive aggregations later. Define whether share covers all enemy kills or catalog firearms only; retain all raw weapons so UI catalog choices do not discard evidence. No extra live sampling needed for kill-based favorites. |
| E07 Survival, clutch attempts/wins/rate, best clutch | Full alive/eligible roster at round start; ordered deaths, spawns, disconnects and side changes; round winner; identity/side generations | Demo life/death/PlayerResource evidence preferred where complete. Live identity/participation and round-boundary markers required for omissions/reconnects and official eligibility. Preserve attempts and changing opponent counts, not merely final winners. |
| E08 Longest streak, best kills, monthly records | Ordered enemy kills and all deaths; player/map/round scope | Demo preferred with identity/order validation. Derive across official rounds on one map; retain death cause so suicide/friendly death can reset streak. Best-kills aggregation unit remains a definition question. |
| E09 Opening kills/duels, traded deaths | Exact order/time of kills; attacker/victim chains; side; round eligibility; positions if a distance rule is chosen | Demo ordered deaths preferred. Preserve native/source order and tick interval; same-tick order must be demonstrable. Live event ordering supplements ambiguity. Trade window and opening-rate denominator are definitions, not missing capture mechanisms. |
| E10 HE utility damage/award and career utility damage | Grenade type, thrower/projectile generation, explosion identity, damage observations and victim/team/health context | Live/native damage required now; demo projectile/owner observations are useful corroboration. Apply enemy HP/overkill rules later. Throwing a grenade is not proof of damage; no throw is distinct from an unsupported observation mechanism. |
| E11 Profile flashes / utility attribute inputs | Throws, projectile ownership/lifecycle, detonations, affected players, blindness parameter transitions, self/friendly/enemy context and unresolved candidates | Demo entity properties preserve some observations; they do not prove thrower/effect association or actual visual impairment. Live required now for event preservation and association research. Never force a unique thrower where simultaneous effects make it ambiguous. Exact profile label/meaning still open. |
| E12 Smoke evidence relevant to existing utility context | Detonation origin, projectile/owner identity, map/round/tick, observed lifecycle | Demo projectile evidence first; retain live detonation coordinates where demos omit them. No tactical smoke score or additional report authorized. Coordinates alone do not prove effectiveness or visual duration. |
| E13 Plants, defuses, explosions and objective outcomes | Plant/defuse start, abort and completion; planter/defuser; bomb entity/site; location; kit state where available; explosion and round reason | Demo events preferred when present; current plants have a demonstrated route. Preserve live/native objectives because other event coverage is not demonstrated in acceptance demos. A forced round reason is not proof of an actual plant/defuse/explosion. |
| E14 Team rounds/kills, T/CT wins, pistol wins, team clutch/plant/HE totals | Official round identity/outcome, frozen membership, actual sides, half boundary and starting equipment/settings; component events above | Demo rounds plus application configuration/live lifecycle markers. Deduplicate a team's won round; halftime does not change Alpha/Bravo membership. Current pistol counter means half-opening rounds; confirm label if configuration permits non-pistol equipment. |
| E15 Corleon Rating v1, MVP, career rating, progression, top players, rank | Kills, effective damage, assists, survived/eligible rounds; original per-map facts; formula version and eligibility | Derived from E01–E07; do not capture ratings as the sole evidence or add a new server mechanism. Career rank/progression/change must have agreed aggregation semantics; persistent competitive skill is not implied by performance rating. |
| E16 Achievements: MVPs, cups, best kills/streak/clutch | Tournament outcome, qualifying participation, event records and versioned award decisions | Derived/application. Retain historical inputs and formula provenance; exact ties remain shared under existing tournament policy. Cup participation requirements and corrected-result treatment remain open. |
| E17 Comparison/radar: aim, firepower, utility, support, survival, clutch; consistency | Underlying accuracy/HS, damage, assists, utility, survival/clutch facts; per-map values/coverage and common population | Derived from retained facts. Definitions/scales require agreement; no generic “skill” telemetry event exists. Preserve unrounded counts; missing axes stay unavailable, not zero. |
| E18 Economy: spending, categories, average purchase, cost/kill, eco/force/full outcomes | Paired purchase attempt/result and actual debit; item/quantity, buyer, weapon/entity; balance before/after; inventory/ownership; round-start equipment; rewards/refunds/pickups and boundaries | Demo money/inventory first for reconciliation, but sparse balance deltas mix purchases and rewards. Live purchase-boundary evidence required now, reusing existing research; default price is not actual spending. Store failed/zero-debit attempts separately. Buy-type thresholds and averaging denominator remain open. |
| E19 Map activity, specialists and side combat | Map identity/version, participation, kills/deaths/outcomes and sides | Demo plus application identity and E01–E03. No positional telemetry needed for count-based map summaries. |
| E20 Kill/death location heatmaps | Death tick/order, attacker/victim identity and spatial samples; position age/coverage; map overview metadata | Demo positions preferred. Prior fixture resolved all victim but only 19/35 attacker locations; stale or missing position is unknown. Need independent sample-age and map projection acceptance. Add targeted live event-time positions if demo coverage fails, not guessed nearest positions. |
| E21 Movement heatmap | Player entity generations, origins, alive/connected/side state, ticks/interval, discontinuities and map projection | Demo preferred; validate update gaps, stationary dwell, teleports, floors and level transitions. Sparse positions do not certify every moment. Live samples only if required heatmap resolution cannot be validated from demos; proposed resolution must be tested before choosing its sampling/storage cost. |
| E22 Chemistry: pair co-play/wins/KD, matrix, ranking/history | Stable teammate identities, overlapping participation and map outcome, E02 totals | Derived from E01/E02; no extra teamwork telemetry required for the existing descriptive report. Frozen roster alone does not establish overlapping participation. Do not call correlation a causal chemistry score. |
| E23 Dashboard operational cards, readiness, upcoming tournament, activity | Application account/configuration/schedule/audit state | Application data, not demo extraction. Metric meaning/orchestration discussion deferred. |
| E24 Player profile links, career history and team-balance rating totals | Real application identity linkage, aggregate/report version, historical membership and rating scope | Backend/application binding and derived reports; not a telemetry deficit. Disabled links/preview stores cannot be repaired by collecting more game events. |

This covers tournament statistics, personal dashboard, directory and career profiles, rankings/comparison, weapon/map/economy/chemistry reports, plus existing rating consumers. Cross-period charts, filters and records reuse these facts; they do not each need a separate capture stream.

## Raw capture contract proposed for implementation after clarification

### Always preserve

- Original, closed SourceTV demo bytes, including schemas, identities, packets and unrecognized payloads. Do not trim the archived original to official rounds. Derived extracts can select official windows later.
- Original native game logs and versioned structured live event records; preserve ordinary logs too for independent comparisons. Console output is supplementary, not a second independent copy of the same event.
- Atomic manifest with capture/run/map/attempt/session IDs, original filenames, content lengths and SHA-256; server/game/plugin/capture-schema versions; map name/checksum; measured tick interval; relevant gameplay configuration; frozen player/team snapshot and application identity mappings.
- Separate UTC gameplay start/end, capture start/end and receipt times, represented as date/time pairs. Record event ordering and clocks independently; retain synchronization anchors rather than claiming server and demo ticks align automatically.
- Start/end and interruption markers, actual official-round boundaries/outcomes, round/half/side transitions and segment identity. Preserve nonofficial observations with phase/context so future extraction can distinguish them without pretending they never happened.
- Connection generation/userid, entity index+generation, application player identity and team/side snapshots, plus disconnect/spawn/admission changes. Names are display labels, not join keys. Bot management metadata must not create separate reporting populations.

### Structured live evidence where currently necessary

Use the existing plugin/Agent path, not another service. Exact serialization and storage layout remain implementation choices subject to existing size/path rules.

- Per-record schema, session and monotonic sequence, server tick and local callback order, event kind and explicit source. No sensitive credentials or unnecessary chat/command payloads.
- Raw damage observations with health/armor/context, deaths and objective events, grenade spawn/throw/detonation/effect observations, and lifecycle/participation markers needed to fill demonstrated demo gaps.
- Actual discharges and explicit hit-association records only after controlled validation; retain all related raw callbacks and their order. Distinguish proposed/candidate associations from proven ones. Do not mark an unassociated hurt as belonging to the nearest shot or an unresolved discharge as a confirmed miss.
- Paired purchase attempts/results, debit and inventory context using validated boundaries. Retain unsuccessful attempts without treating them as spend.
- Spatial snapshots at relevant event boundaries only where demo sampling fails required coverage; resolution-controlled periodic sampling is conditional on heatmap requirements. Do not start indiscriminate per-tick logging without measuring size and loss.
- Source capability declaration, counter/checkpoint summaries, session completion footer, dropped-event/buffer/write failures and plugin reload/map-change markers. An expected hook that fails is Missing/Unsupported evidence, not an observed zero event count.

### No-loss lifecycle and upload requirements

1. Establish capture identity/context and readiness before the first eligible action. Keep pre-roll, but explicitly mark it nonofficial.
2. Record official transitions before accepting scoring events. Label half switches and reconnects without resetting stable player/team identity.
3. End official eligibility on the final outcome. Drain SourceTV without letting another official round start. Separately detect an extra engine round actually started versus delayed packets merely included in the recording. Current fifth starts require this distinction; this document does not declare the issue solved.
4. Close/flush evidence before copying. Detect mutation during preservation; publish manifest last. Preserve partial/interrupted captures too, with explicit failure state and durable recovery; never relabel them completed to make upload succeed.
5. Upload all referenced artifacts under existing authorized paths with content checks, bounded size, immutable naming and idempotent retries. Backend verifies bytes/hashes and independently assesses semantics; do not trust a client certificate as proof of completeness.
6. Preserve local copies until the entire backend bundle is confirmed and verified, not merely one HTTP success. Retention and paired database/object-storage recovery must protect future reprocessing. Do not delete historical originals.

Existing Agent accepts only demo, manifest, console and native-log filenames; backend also imposes file/aggregate budgets. A dedicated journal cannot simply be added to a manifest and assumed uploaded. Measure structured-log volume and rotation; if a sidecar is needed, extend both allowlists, manifests, ingestion budgets and completion checks together. Do not split oversized data into silent omissions.

## Agreed transfer and disconnected-operation policy

- A backend disconnection or temporary upload failure must not interrupt a started tournament. An accepted tournament must remain locally orchestratable by the Agent without an active backend connection.
- Preserve the complete local evidence bundle and durable transfer state; retry and reconcile on reconnection. Continue between maps when local capture/storage readiness passes; lack of backend acknowledgement alone does not block continuation.
- Verify every uploaded artifact against its manifest; distinguish capture readiness, transfer completion and independent capability certification. Preserve originals locally; deletion/retention policy is not yet agreed.
- Offline initial start, cached run/configuration/roster, local operator controls, ownership/recovery and reconnection conflicts require the later orchestration design. Do not infer permission to bypass authentication, invent run IDs or blindly replay remote commands.

## Agreed pre-start capture gate

Official play must not start while a known fault in a required capture mechanism or required evidence validation is unresolved. Resolve the cause and pass relevant revalidation before enabling start; no silent bypass based on files/hashes alone. Recheck readiness before each official map/replay, including after transitions or recovery. The required capability checklist and concrete readiness tests remain design work. This does not claim that future failures can be eliminated, nor require replaying a normally completed map solely for missing reporting evidence (D11).

## Agreed map-result versus evidence-failure policy

- Server crash during a map: replay that map as a separate attempt, preserve interrupted originals, and do not double count the failed attempt. Previously completed maps do not need replay merely because another map crashed.
- Map completed normally: do not require a replay because later validation finds missing or damaged evidence. Preserve the gameplay result; make affected metrics explicitly incomplete/unavailable.
- “Corrupted telemetry” is not a catch-all diagnosis. Distinguish physically truncated/malformed data, valid text with omitted events, conflicting identities/associations, unsupported recording capability, and an incomplete upload whose intact local source can still be retried. A readable log or correct hash does not establish semantic completeness.

## Certification independent of statistics

Report capabilities individually as Verified, Unsupported, Missing expected evidence, or Incomplete/conflicting. Recording zero valid events can be Verified zero only when the mechanism and coverage were validated. Include checks/reasons, schema/check versions, input hashes, identities, covered intervals and last reliable checkpoint. Final certification is not simply a single green flag.

- Transport: every manifest reference resolves to immutable bytes with matching length/hash, bounded/valid paths and no orphaned completion marker.
- Structural: correct supported demo header/framing, finalized stop, no truncated records; log/journal parse and complete footer. Passing structure alone does not certify report evidence.
- Continuity: session and record ordering, gaps/conflicts/reloads, capture boundaries, all official rounds and expected participants. Exact repeated records can be idempotent overlap; contradictory identity/sequence content is a conflict.
- Semantic reconciliation: compare independent native combat/round/objective observations with demo/live journal where supported. Two copies of the same plugin output are one source. Score agreement alone does not prove complete damage/discharge capture.
- Capability validation: test known misses/hits/zero opportunities, automatic/burst fire, pellets, penetration/multiple victims, self/friendly effects, natural objectives, purchase success/failure, spatial gaps and identity changes. Inject real truncation, missing records, duplicate conflicts and interruptions; verify checks detect them.
- Keep capture assessment separate from extraction revision success and statistics. New extractors may append new assessments of the same immutable bundle. Partial capabilities should not erase valid independent evidence, but missing rows must not become zeros.

Current shared CaptureIntegrityValidator checks framing and structured continuity, explicitly leaves firearmAccuracy Unsupported, and returns overall Incomplete with other feature capabilities awaiting reconciliation. This is a foundation, not a completed certification system. CaptureRegistration transport checks and existing hash/manifest ingestion can be reused; do not claim Golden Tournament readiness from their presence.

## Definitions still needing business agreement

Existing tournament Corleon Rating v1, clutch/streak/HE policies and exact-tie rules remain as recorded. Recommended defaults below are proposals, not silent changes or additional reports.

| Existing ambiguous field | Proposed meaning / remaining decision |
| --- | --- |
| Career/monthly rating and leaderboard | Recalculate the same performance formula from pooled eligible round totals, retain formula version, show participation count and exact ties. No invented persistent skill system or Elo. Confirm before binding. |
| Rating progression/change | Per-map performance rating progression; a change can mean difference from the previous comparable performance, explicitly labeled. It does not imply skill points gained/lost. Decide the desired meaning before showing a delta. |
| Skill radar and consistency | Reuse underlying measured accuracy/HS, damage, utility, assists, survival and clutch facts. Axis mappings, normalization/scale and consistency formula remain open; no arbitrary 0–100 scores or invented reference population. Preserve raw denominators now. |
| Flashes | Choose throws versus uniquely attributed enemy blindness/effectiveness. These are different questions with different evidence. Do not call duration parameters measured visual impairment. |
| Economy | Average per purchase versus per player-round; eco/force/full classification thresholds and equipment value remain open. Preserve actual transactions and round-start inventory to support the later decision. |
| Spatial heatmaps | Prefer time-weighted observed alive movement occupancy and separate event-location counts, with explicit gaps/age; exact resolution, position age and multilevel display require acceptance. Do not interpolate through missing evidence as if observed. |
| Cups, opening rate, trades, best kills | Set award participation, opening denominator, trade time/identity window and per-round/map/tournament record unit. These are analysis definitions; preserve fine-grained participation/death timing before choosing them. |

## Next work and limits of this pass

- [x] Existing report fields mapped to raw facts, preferred source and supplements; application-data defects distinguished from telemetry gaps.
- [x] Current saved demo event/property coverage reread; temporary entities, user messages and muzzle parity explicitly retained as research leads.
- [x] Demo-preferred preservation/certification contract proposed without assuming unsupported recovery or adding reports.
- [ ] Resolve the few business meanings above; validate demo candidates and choose final live coverage based on measured completeness.
- [ ] Audit implementation against this contract, run controlled normal/failure matrix and certify each required capability before human acceptance.
- [ ] Discuss Agent orchestration separately. Capture timing requirements above constrain its future design but do not approve a redesign here.

No feature code changed, no build/tests run and no live experiment conducted during this clarification pass. This is not a claim that existing demos can backfill every report or that the current live recorder already satisfies the contract.
