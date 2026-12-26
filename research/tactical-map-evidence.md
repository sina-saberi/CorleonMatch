# RPT-04.01 — Tactical map evidence and calibration audit

## Decision and scope

Audited on `sina/reporting-completion` for the owner's RPT-04 request. Stop at
the calibration gate before production implementation: there is no independently
validated world-to-image calibration bound to an original captured map edition.
Candidate stock assets and newer paired positions exist; this is **not** a claim
that the feature is impossible, that every historical capture lacks positions,
or that Leaflet is unsuitable. The brief expressly requires stopping on a map
calibration blocker rather than shipping a speculative overlay.

No frontend/backend feature, dependency, generated contract, migration, capture
mechanism, analysis policy or persisted revision was changed. No server, Agent,
game or browser was launched. Existing opening statistics, duel matrix, spatial
bins and body heatmap remain intact.

## Reproducible inventory

From the repository root:

```powershell
python research/audit-tactical-map.py > artifacts/tactical-map-audit.json
```

Optional `--game` and `--server` specify candidate CS:S `cstrike` directories.
Defaults are the installed Steam CS:S and the preserved isolated shutdown-test
server. The script reads VPK metadata/textures, VTF dimensions and hashes, BSP
hashes and embedded overview filenames, original capture manifests/logs, and
the older evidence index. It does not extract assets into the application or
modify originals. Output is an ignored local artifact. This is an inventory,
not an alternative opening-duel calculator or a calibration test.

The eight older indexed original files passed length/SHA-256 verification.
Current Steam and isolated-server BSP hashes match for Dust II, Inferno, Nuke,
Train and Aztec. That comparison binds those two **current local copies only**;
it does not establish which BSP bytes produced a historical capture. The four
inspected manifests have no map-version/checksum field. Original demo bytes
remain available; recovering and validating any engine map CRC from them was
not performed and must not be described as impossible.

## Assets and map identity

The existing catalog lists the eight competitive maps below plus `aim_warmup`
(warmup only). Its Dust II and Mirage images are promotional artwork, not radar
assets or calibrated overviews. No reusable metadata registry or world-to-image
transform exists in the frontend.

| Catalog identifier | Actual CS:S candidate overview evidence | Calibration/edition status |
| --- | --- | --- |
| `de_dust2` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-2440, 3383), scale 4.4, rotate 1, zoom 1.1 | Uncalibrated; runtime rotate/zoom must not be blindly applied to the raster |
| `de_inferno` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-2087, 3840), scale 4.8 | Uncalibrated |
| `de_nuke` | Stock VPK overview VTF 1024×1024; origin (-3049, 2541), scale 7; no separate `_radar.vtf` in this archive | Uncalibrated; no verified floor bands |
| `de_train` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-2303, 2442), scale 4.3 | Uncalibrated |
| `de_aztec` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-3176, 2833), scale 6, rotate 0, zoom 1.7 | Uncalibrated |
| `de_mirage` | Isolated-server BSP embeds `de_mirage_csgo_new` overview text/material/VTF; name differs from catalog identifier | Custom CS:S port; embedded naming is not evidence that a CS2 asset is suitable. Alias, image, dimensions and transform not certified |
| `de_cache` | No candidate in the inspected stock archive or isolated-server BSP set | Unsupported by this audit; not a claim about all installations |
| `de_overpass` | No candidate in the inspected stock archive or isolated-server BSP set | Unsupported by this audit |
| `aim_warmup` | No candidate in the inspected set | Warmup only; outside official duel visualization |

No map is declared calibrated or supported for a production tactical overlay.
No image-to-world landmark residual was measured. Metadata arithmetic alone is
not actual raster/landmark validation. Existing research in
`research/match-telemetry/research-notes.md`, Step 12, already records Dust II
arithmetic while leaving texture orientation, rotation and site mapping
unverified. This audit confirms that gap; it does not upgrade the old result.

No elevation thresholds or floor-specific image layers were established. Retain
Z as evidence; do not infer a floor from arbitrary heights or silently flatten
Nuke's overlapping levels into a certified floor visualization.

## Historical position compatibility

Two distinct preserved source sets were inspected:

| Source | Dust II | Inferno | Meaning |
| --- | ---: | ---: | --- |
| `artifacts/flash-evidence` | 0 matching structured CMCAP rows | 0 matching structured CMCAP rows | Older body-report acceptance sources lack the paired event-position stream |
| `artifacts/fresh-validation-20261219/first-evidence` | 8523 unique matching rows; 63 Live enemy death observations | 8095 unique matching rows; 53 Live enemy death observations | Newer sources retain paired event-time position fields; zero conflicting duplicate rows in each map |

The newer source run is `bf4b7fee-2d73-4754-895e-2d05db371d14`.
Each map has eight candidate first-enemy-death rounds in the structured stream.
These are raw inventory counts, **not certified official opening-duel totals**.
Both newer streams are contiguous from begin to end (zero sequence gaps); all
63/53 observed Live enemy deaths contain six finite coordinate values within
the existing ±32768 bound. This verifies numeric presence, not spatial accuracy.
Phase=Live alone does not establish eligibility, completed-round reconciliation,
identity continuity or agreement with SourceTV/native death order.

Representative original rows (retained verbatim in local audit JSON):

| Map | Capture sequence / tick / raw round | Attacker → victim connection IDs | Weapon | Killer XYZ | Victim XYZ |
| --- | --- | --- | --- | --- | --- |
| Dust II | 311 / 8843 / 1 | 11 → 5 | usp | (-1364.48010, 2707.85668, 117.45404) | (-1830.85925, 1933.49108, 55.71637) |
| Inferno | 286 / 13194 / 1 | 18 → 21 | glock | (128.24450, 628.52349, 73.81554) | (547.98632, 506.15637, 149.27084) |

The same row carries connection serials, teams, weapon, run/map/session, sequence
and tick; `k*` means attacker and `d*` means victim. Those IDs are not application
user IDs. A future extractor must reuse the existing session/roster/serial and
official-boundary reconciliation before exposing them. This audit does not
claim measured positional accuracy against independent engine ground truth.

The older demos contain sparse entity positions, but the existing Step 12 probe
reported only 19/35 attacker positions in its separate partial fixture. That
fixture is not a completeness result for these acceptance demos. There is no
validated general event-time reconstruction here. Do not recover missing
positions from another event, a nearest sample, or the centers of stored bins.

`SpatialEvidence` stores integer 128-world-unit bins with kind, round, side and
count. `SourceFirearmEvidence.ReadActivity` floors XYZ/128 and groups identical
observations, losing event order, exact XYZ and attacker/victim association.
It cannot support an exact opening-duel overlay. The existing spatial heatmap
draws these bins against data-derived bounds, with Y inverted; it has no overview
image, map calibration or floor registry. Leave it unchanged for this task.

`DuelEvidence` retains aggregate directional kills and opening-kill counts;
there is no persisted per-opening event with positions. Even newer existing
analysis JSON needs a new, separately versioned derived extraction for this
feature. Original artifacts and previous successful revisions must remain.

## Existing selection and API paths to reuse after the gate

- `SourceAdvancedStatistics.Build` owns opening selection: first enemy death
  per eligible official completed round, after `SourceKillReconciliation.Ordered`
  verifies ordered SourceTV/native death agreement. Team/self deaths do not
  claim the opening. Do not add a competing report-time calculation.
- Attach optional paired position evidence at that selected event, preserving
  event order and distinguishing missing evidence from a round with no enemy
  death. Raw structured rows alone are not certified duel events.
- `GetTournamentResultsHandler` in `Application/Matches/Results/TournamentResults.cs`
  applies `CanViewTournament` and selects the latest successful analysis revision,
  falling back to other status information only when necessary. Reuse that
  authorized result scope, as the body-heatmap handler does.
- Tournament results already carry map identifiers, roster/application identities,
  team membership, official round winners and CT assignments. A future event
  contract can join these to selected per-round evidence without a schema migration.
- Add explicit evidence states before filters; never turn unknown coverage into
  a verified empty selection. Preserve existing map/team/player filter conventions
  and define whose side/player the filter addresses in the duel UI.

## Library compatibility

The project declares React/React DOM `^19.3.1`. Read-only npm metadata queries
reported `react-leaflet@5.0.0` peers React/React DOM `^19.0.0` and Leaflet
`^1.9.0`; Leaflet `1.9.4` exists. These ranges are compatible with the declared
React versions. No package was installed and bundler/runtime compatibility was
not tested. React Leaflet supplies its own TypeScript declarations and needs
`@types/leaflet`; see the [official installation documentation](https://react-leaflet.js.org/docs/start-installation/).

No concrete reason to reject the requested React Leaflet/Leaflet `CRS.Simple`
approach was found. Keep that direction after calibration. A future generic
TacticalMap should own metadata, transformation, image/viewport lifecycle and
shared availability states, with reporting layers supplied through composition.
Use the official library styling plus project Tailwind composition; do not
implement another map engine, bespoke navigation controls or a heatmap migration.

## Gate to resume and verification limits

Resolve an exact supported CS:S BSP/overview pair, validate independent world
landmarks against the actual raster (including handedness, origin, scale,
rotation and bounds), record measured error, and establish how captured map
editions are matched or explicitly rejected. Dust II and Inferno are candidates;
none has passed this calibration in this audit. Decide floor support from actual
evidence rather than catalog names. Recover historical edition information from
preserved demo/server sources if available; missing edition/position evidence
must remain explicit, never be guessed.

Only then proceed with RPT-04.02–RPT-04.10. No new gameplay capture mechanism or
replay of a human tournament is proposed as an automatic repair.

Executed: read-only audit, eight original length/hash checks, VPK/VTF/BSP inventory,
Python syntax parsing and npm peer inspection. Three existing backend tests passed
under Release: `OpeningDuelsCountOnlyFirstEnemyDeathPerRound`,
`OpeningDuelsRemainUnknownWhenNativeOrderDisagrees` and
`OpeningDuelEvidenceSurvivesPersistenceAndHistoricalApiSerialization`. The test
project and its dependencies compiled successfully. Production solution/frontend
builds, Orval drift, API access and
filter integration, map lifecycle states, calibration, browser/mobile/RTL visual
checks and live acceptance were not run for a feature implementation: none was
created. No previous session's test result is claimed as a new run.
