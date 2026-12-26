# RPT-04 — Tactical map evidence, calibration and implementation

## Decision and scope

Implemented on `sina/reporting-completion` after the owner requested continuation
and clarified that Mirage is a downloaded CS:GO variant running in CS:S. The
initial research-only checkpoint is superseded by static BSP/overview calibration
for three concrete editions and the implementation described below. Automatic
historical captured-edition binding remains a separate limitation.

No database migration, capture mechanism, Agent behavior or persisted revision
was changed. No game/server was launched. An existing Chrome session was used
for the limited crash retest recorded below. Existing opening statistics,
duel matrix, spatial bins and body heatmap remain intact. Further commits and
pushes await the owner's confirmation; two local commits predate that instruction.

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
assets or calibrated overviews. The new registry lives in `constants/tactical-maps.ts`
and the shared transform in `lib/tactical-map.ts`.

| Catalog identifier | Actual CS:S candidate overview evidence | Calibration/edition status |
| --- | --- | --- |
| `de_dust2` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-2440, 3383), scale 4.4, rotate 1, zoom 1.1 | Supported inspected CS:S edition; runtime rotate/zoom are not applied to the static raster |
| `de_inferno` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-2087, 3840), scale 4.8 | Supported inspected CS:S edition |
| `de_nuke` | Stock VPK overview VTF 1024×1024; origin (-3049, 2541), scale 7; no separate `_radar.vtf` in this archive | Uncalibrated; no verified floor bands |
| `de_train` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-2303, 2442), scale 4.3 | Uncalibrated |
| `de_aztec` | Stock VPK overview and radar VTFs, both 1024×1024; origin (-3176, 2833), scale 6, rotate 0, zoom 1.7 | Uncalibrated |
| `de_mirage` | BSP embeds `de_mirage_csgo_new` overview; 1024×1024, origin (-3230, 1713), scale 5 | Supported downloaded CS:GO port for CS:S; client and inspected BSP SHA-256 match |
| `de_cache` | No candidate in the inspected stock archive or isolated-server BSP set | Unsupported by this audit; not a claim about all installations |
| `de_overpass` | No candidate in the inspected stock archive or isolated-server BSP set | Unsupported by this audit |
| `aim_warmup` | No candidate in the inspected set | Warmup only; outside official duel visualization |

`prepare-tactical-maps.py` decodes the original DXT5 VTF top mip without changing
pixels/orientation and reads BSP entity/model lumps for bomb-target and spawn
landmarks. Requires Pillow as research tooling only; installed locally under
ignored artifacts, with no application Python dependency. The output PNGs are
local static assets referenced only through the named asset constants.

The three decoded overviews were inspected directly. BSP bomb-target centers
and T/CT spawn footprints align with the corresponding sites and spawn regions
on each raster. Six bomb-target projections are pinned by frontend regressions:

| Map | First bomb-target pixel XY | Second bomb-target pixel XY |
| --- | --- | --- |
| Dust II | (205.455, 159.773) | (818.182, 205.227) |
| Inferno | (848.125, 710.000) | (506.458, 226.667) |
| Downloaded Mirage | (557.999, 776.200) | (236.400, 291.400) |

Regression tolerance is 0.001 pixels against the metadata/BSP arithmetic;
this is not an independent raster survey error bound. Brush-volume centers
need not coincide with a painted bomb symbol. Static visual footprint checks
validate orientation/scale/site association; live engine surveying is unperformed.
All three static rasters use zero additional rotation. Dust II's rotate=1 is a
runtime radar flag; applying it again would rotate correctly aligned landmarks.

BSP fingerprints are retained in the registry. The owner's downloaded Mirage
at `E:/Counter-Strike Source/cstrike/maps/de_mirage.bsp` matches the inspected
isolated-server copy (`0003d6eaddf67dbf8873772e2ccbee7135aacbf2f04999974fbe6d8e5ac52551`).
The renderer resolves registered map IDs; it does not compare a recovered demo
map CRC automatically. Other editions under the same name need recalibration.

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

`DuelEvidence` retains aggregate directional kills and opening-kill counts.
Policy v19 adds optional `OpeningDuels` to revision statistics JSON. Existing
analysis JSON needs a separately versioned derived extraction for this feature;
legacy payloads remain readable with null opening evidence. Original artifacts
and previous successful revisions remain preserved; no persistent reprocessing
was performed during this implementation session.

## Selection and API paths reused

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
React versions. These versions and `@types/leaflet@1.9.21` are installed with the
npm lockfile. Production bundling and TypeScript checks passed. React Leaflet
supplies its own declarations; see the [official installation documentation](https://react-leaflet.js.org/docs/start-installation/).

The requested React Leaflet/Leaflet `CRS.Simple` approach is implemented. Generic
TacticalMap owns metadata, transformation, image lifecycle and shared availability
states. Its lazy viewport uses the official Leaflet stylesheet, ResizeObserver,
stable image bounds and initial fit. Normal selection rerenders do not reset
panning. A render-function composition API supplies the shared projection to
independent reporting layers. No custom map engine, dedicated navigation controls
or heatmap migration was introduced. See the [Leaflet CRS.Simple guide](https://github.com/Leaflet/Leaflet/blob/main/docs/examples/crs-simple/index.md)
for the northing/easting convention; the shared projection converts raster Y
down to Leaflet north up exactly once.

## Extraction, reporting and integration

`SourceFirearmEvidence.ReadPlayerActivity` retains exact paired death positions
only after the existing complete capture/session/round/roster/serial/side gates
and ordered native enemy-death reconciliation. `SourceAdvancedStatistics.Build`
attaches the first matching paired record at its existing opening-selection point;
it never selects openings from another calculation or fills gaps from bins.
The original plugin captures both `GetClientAbsOrigin` values inside its death
callback. No plugin modification was needed.

`GET /api/tournaments/{id}/results/opening-duels` reuses GetTournamentResults
authorization and latest-successful-revision selection through Wolverine. Filters
are tournament-map GUID, frozen Alpha/Bravo team, application player ID, CT/T side
and Killer/Victim role. The role determines the participant being filtered; it
does not invert or recalculate the event. Invalid values return 400, existing
access failures 403, unknown tournaments 404, and anonymous HTTP access requires
authentication. Explicit event/position availability precedes filtering, and
verified empty sets are distinct from unavailable events or coordinates.

OpeningDuelLayer renders exact killer/victim markers and connecting lines, with
faint background events and an emphasized selected duel. A keyboard-accessible
selector and details remain outside the coordinate surface. The tournament card
reuses the sticky filter shell and help tooltip. All labels/states are localized;
the map keeps physical orientation in RTL. Unplottable/out-of-bounds coordinates
are not clamped onto the map; the interface reports their unavailable count.

## Verification and remaining acceptance

Run `./research/reconcile-opening-duels.ps1` from the repository root. It builds
an isolated offline tool, verifies original demo/native-log hashes, decodes the
saved SourceTV extraction and runs current official-round, roster, team and ordered
death reconciliation. The original captured XYZ and identity fields are compared
independently in Python against every reported capture sequence. Originals,
analysis revisions, database and active game/Web/Agent processes remain untouched.
Output stays in ignored `artifacts/opening-duel-reconciliation/`.

Passed: **16 official opening pairs / 160 filtered scopes**, two maps with eight
official rounds each. This certifies the fixture's source associations and filter
results, not the completeness of every conceivable capture. Mirage has static
map validation but no original-Mirage tournament replay in this verification set.

Other completed checks:

- Focused backend tests: **105/105**. Includes capture pairing/invalid spatial
  rejection, existing official enemy opening selection, missing/native-order
  failures, role/side/player/team/map filters, old revision unavailability,
  serialization, publication guards and anonymous strict-Wolverine execution.
- Tactical-map tests **8/8**, body heatmap **3/3**, statistics **3/3**, report data
  **18/18**. Includes shared states, nonfinite/off-map coordinates, rotation,
  numeric calibration anchors and real English/Persian source rendering.
- Release solution build: zero warnings/errors. Frontend typecheck/production
  build and lint passed; explicit Orval drift check passed.
- Debug solution build blocked by active Visual Studio/Web/Agent DLL locks.
  Those processes were preserved. Existing chunk-size and offline WebRootPath
  warnings remain.
- Resize lifecycle follow-up: the reported `_leaflet_pos` exception came from
  a ResizeObserver callback reaching a disposed map. Observation now stops on
  Leaflet unload as well as React cleanup, checks public pane/container liveness
  and nonzero size, and rechecks after invalidateSize emits events. Regression
  coverage includes queued callbacks, effect replay and synchronous disposal
  during invalidation. The 7-test map suite, production build and lint passed;
  no browser reproduction/retest is claimed.
- Zoom/sizing follow-up: wheel and pinch zoom enabled; max zoom 3. From 768px
  the viewport and placeholders are full-width squares, with a separate 320px
  phone height. No fit padding and `zoomSnap=0` eliminate artificial desktop
  gutters without altering image pixels or coordinates. Unchanged-size observer
  notifications no longer reset user zoom; actual size changes still refit.
  Map tests 7/7 and frontend production build/typecheck/lint passed; browser/mobile
  acceptance remains pending. No commit/push performed.
- With STATISTICS_RENDER_REPORT set to the saved acceptance report, the broader
  source-render suite passed tournament/spatial assertions but kept its unrelated
  bot-directory expectation failure: 2 passed, 1 failed, 4 missing-fixture skips.

Page-crash follow-up: a lazy visualization suspended its Leaflet host, causing
renderer-bounds and container-reuse exceptions. Layer-local Suspense now retains
the MapContainer during loading; a map-only error boundary and localized retry
keep failures from clearing the report. An added regression verifies host retention
while a child layer suspends. Before the owner stopped computer use, the affected
existing Mirage report was checked after full reload, scrolling to the map, wheel
zoom and panning: report/map remained rendered, with no errors/warnings in the
fresh console. No further computer use will be performed unless requested.

Not performed: dedicated live HTTP authorization/filter requests, mobile/keyboard/
touch acceptance, full RTL interaction, live match acceptance, historical demo
CRC binding, full floor support or persistent reprocessing. The desktop crash
smoke check does not certify that full matrix. Deliberately use the
existing authorized reprocess action to produce v19 revisions from eligible saved
captures. Sources without paired positions remain unavailable after reprocessing.

The owner requested confirmation before further commit/push. Local commits
`5a276ef` (libraries) and `7ddea1e` (assets/metadata/transform) predate that request;
neither was pushed. Remaining feature, API, tests and documentation changes await
review and commit/push confirmation.

## Changed-file groups

- Documentation/tooling: `PROJECT.md`, `docs/project-roadmap.md`, this evidence
  record, `research/prepare-tactical-maps.py`, `research/OpeningDuelReconciliation.cs`,
  and `research/reconcile-opening-duels.ps1` / `.py`.
- Application: `Matches/Processing/OpeningDuelEvidence.cs`, `ExtractedStatistics.cs`,
  `ExtractedAnalysisPolicy.cs`, and `Matches/Results/GetTournamentOpeningDuels.cs`.
- Infrastructure: `Telemetry/SourceFirearmEvidence.cs` and `SourceAdvancedStatistics.cs`.
- Backend tests: `OpeningDuelReportTests.cs`, `SourceFirearmEvidenceTests.cs`,
  `TournamentStatisticsPolicyTests.cs`, `HistoricalResultsHandlerGenerationTests.cs`.
- HTTP: Web `Controllers/TournamentResultsController.cs` and AppHost `MatchAnalyses.http`.
- Frontend assets/data: three `public/tactical-maps/*.png` files, `constants/assets.ts`,
  `constants/tactical-maps.ts`, `lib/tactical-map.ts`, `lib/tactical-map-viewport.ts`,
  `package.json`, `package-lock.json`.
- Frontend UI: `components/organisms/tactical-map.tsx` / `tactical-map-viewport.tsx`,
  `components/organisms/tactical-map-boundary.tsx`,
  `components/organisms/sticky-report-filters.tsx`, `components/templates/app-layout.tsx`,
  `features/tournaments/opening-duel-data.ts`, `opening-duel-layer.tsx`,
  `tournament-opening-duels.tsx`, `tournament-statistics-page.tsx`.
- Localization/tests: `localization/tactical-map.ts`, `en.ts`, `fa.ts`,
  `scripts/tactical-map.test.mjs`.
- Generated contracts: `openapi.json`, `api/generated/tournament-results/tournament-results.ts`,
  model index/ExtractedStatistics, six new opening-duel/world-position/filter models.
  Generated files were produced by Orval, not edited manually.

Horizontal-layout follow-up: the map and filter/detail panel share a desktop
flex row with equal flexible widths and min-width constraints; mobile stacks them.
The side filter shell is non-sticky and adds no scrollbar. The authenticated app
shell is anchored to the viewport; its main pane owns content scrolling, with the
inner flex column bounded to prevent an additional document scrollbar. No global
CSS or public/login scrolling changed. Existing 8 map and 3 body-heatmap checks,
production build/typecheck and lint passed. No browser/computer interaction was
used for this change; visual/scroll acceptance remains pending. No commit/push.

Avatar-marker follow-up: OpeningDuelLayer uses centered Leaflet DivIcons with
React-portaled PlayerAvatarImage content (32px background, 48px selected).
The existing catalog cache provides available user avatars; missing/failed
images fall back to initials. No extra profile queries or contract changes.
Solid primary/dashed destructive borders distinguish killer/victim. Marker
titles/ARIA labels and tooltips localize; keyboard activation and selection/
hover stacking are retained. User text is rendered through React, not HTML
interpolation. Existing 8 map checks and frontend build/typecheck/lint passed;
visual avatar/overlap/keyboard checks remain pending. No browser/computer use,
commit or push performed.

Screenshot-driven avatar readability correction: Leaflet's unlayered
`.leaflet-container .leaflet-marker-pane img` width:auto overrides ordinary
Tailwind avatar width. Marker-local `[&>img]:size-full!` and bounded grid tracks
keep images cropped within their frames; generated CSS contains important width
and height. Markers are now opaque 40px/56px, with bold 16px/18px default desktop
initials, thin role borders and contrasting selection halos. No global stylesheet
or avatar component changes. Map checks 8/8, production build/typecheck/lint
passed; visual confirmation pending. No browser/computer use, commit or push.
