# Historical flash evidence investigation

Scope: tournament `dfcffa88-9b30-4a48-8e59-9478b1b7b93c`, run `c90349be-36b9-40f0-8579-2c3745cee5b6`, plus the retained original bot-combat decoded fixture. Investigation only; no production implementation, tournament reprocessing or analysis publication.

## Directly checked evidence

Read artifact metadata from the existing PostgreSQL database and copied the two demos, manifests and native logs from existing MinIO storage into ignored `artifacts/flash-evidence/`. All eight copies matched their database byte sizes and SHA256 hashes. Original artifacts and database records were not modified.

Ran offline decoding on the copies with the existing configured WSL extractor, after matching its SHA256 to the configured pin, as the existing `corleon-extractor` worker under resource limits. Both exited 0 with Complete integrity, a stop marker, no parser error and zero property errors. No Web/Aspire/Agent/game process or new container was launched. These diagnostic runs do not enqueue or publish new analysis revisions.

| Source | Decoded event instances | Event decode errors | Actual player_blind | Actual flashbang_detonate |
| --- | ---: | ---: | ---: | ---: |
| Tournament Dust2 | 101 | 0 | 0 | 0 |
| Tournament Inferno | 92 | 0 | 0 | 0 |
| Original bot-combat decoded fixture | 284 | 0 | 0 | 0 |

The decoded `player_blind` definition in all three sources contains only a short `userid` field. It supplies neither attacker/thrower nor duration/intensity. A schema definition is not an event observation. The research inventory counts decoded instances separately from definitions and checks native event-count agreement.

Raw diagnostic outputs, evidence index, property inventories and candidate ownership joins are retained under `artifacts/flash-evidence/`; these are local ignored artifacts rather than versioned evidence copies. The reproducible inventory script is `research/analyze-flash-evidence.py`.

## Entity observations and official-round eligibility

Dust2 contains the following **delta** updates at tick 19983:

| Entity | Userinfo identity | m_flFlashDuration | m_flFlashMaxAlpha |
| --- | --- | ---: | ---: |
| 6 | Fredo, connection user ID 7 | 6.43196726 | 255 |
| 9 | Tom, connection user ID 10 | 4.77554226 | 255 |

Player entity identity was checked against the observed 132-byte userinfo layout; the same session IDs appear in retained admission evidence. Both players' most recent team observations at this point are engine team 2 (T).

The fourth completed round ends at tick 18331. A new round starts at 18671 without a recorded round end. Both positive flash-duration updates occur in that trailing incomplete round. Therefore they **must not contribute to this tournament's official statistics**, even if attribution is later resolved.

There are four total FlashDuration observations in Dust2 (two positive, two zero), and two FlashMaxAlpha observations (both 255). Inferno has neither property in its extracted updates and no grenade-projectile class updates, although held HE/flashbang weapon classes are present. This is absent observation coverage, not independent proof of zero flashes.

The properties expose a reported duration parameter and maximum alpha. They do not establish independently measured full-white duration, total visual impairment, instantaneous intensity throughout the effect, or additive blindness across overlapping flashes. Do not sum repeated snapshots as new flashes. Lifetime serials must be carried from creation/full records: delta records have handle=0 and do not indicate a fresh entity generation. MuzzleFlashParity is unrelated to flashbang blindness.

## Thrower attribution

Dust2 exposes `DT_BaseGrenade.m_hThrower` on four projectile creations. At tick 19895, projectile entity 42, lifetime serial 288, has thrower handle 571401. A research join against the live player entity/serial state yields a single owner candidate: entity 9, serial 279, Tom/user ID 10. A held DT_Flashbang also has throw-state changes shortly before this projectile appears.

This establishes promising ownership evidence, **not a certified thrower-to-victim flash association**. The extractor reports the generic DT_BaseCSGrenadeProjectile class, the projectile model index is not yet resolved against model precache, and there is no recorded detonation/blind pair. Other projectile lifecycles overlap nearby; projectile disappearance alone is not a detonation event. Packet sampling/order, entity reuse, grenade type and overlap must be validated before assigning player credit. No proximity-only or nearest-grenade attribution is accepted.

If Tom is independently confirmed as the source, the observed Tom/Fredo effects would classify as self/friendly respectively. That conditional result is not published as a confirmed classification or statistic.

## Enemy, friendly and self classification

With a validated thrower-effect link and event-time identities/teams, classification is straightforward: same player is self; different players on the same playing team are friendly; opposing playing teams are enemy. Use historical team state at the effect, including halftime, and validated entity/session lifetimes. Unknown attribution or team state remains unresolved.

Earlier utility research has a retained server-probe fixture with a flash detonation at tick 960 by uid5/team2 and two same-tick victim effects: uid4/team2 (5.327 duration, alpha255) and uid5/team2 (4.340 duration, alpha255). The unique-candidate research analyzer classifies these as one friendly and one self flash. Re-ran its existing fixture tests successfully, including synthetic enemy-flash and simultaneous/missing-detonation rejection. There is still no independently checked live enemy-flash sample, and the same-tick heuristic is not a universal proof of attribution. Earlier research notes report no explicit flash events in that SourceTV demo; its raw demo was not re-decoded in this investigation.

## Current production pipeline and conclusion

The raw extractor can expose the entity properties and ownership handles. `SourceEventDecoder` can generically decode player_blind if an actual instance exists, but `SourceRoundDecoder` currently retains only death/hurt/fire/impact combat events and discards blindness/detonation events. `MatchExtraction` does not reconstruct flash effects from entity updates. No production flash-effect metric exists.

- Actual historical blindness event instances: absent in the three directly checked event streams.
- Entity duration/max-alpha parameters: present in Dust2, with two post-match observations; not measured visual impairment.
- Reliable historical thrower credit: not established by the current pipeline; candidate ownership is recoverable in Dust2.
- Enemy/friendly/self: computable only after validated attribution and historical identity/team resolution. Fixture coverage exists for self/friendly; enemy and ambiguity cases have synthetic coverage only.

Before flash contributions enter utility/rating, validate projectile type/lifetimes and effect association against controlled ground truth, including enemy, self, friendly, simultaneous, overlapping and disconnected-owner cases. Future telemetry should record an explicit thrower/grenade/victim link at effect application if a suitable server hook can be validated. Missing historical attribution must not be manufactured retroactively.
