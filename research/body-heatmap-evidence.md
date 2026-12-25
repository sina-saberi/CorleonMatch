# HEAT-01 — Tournament body heatmap evidence

## Decision

Implementation may proceed using reconciled native attack records. These are
damage observations, including nonfatal hits, not just kill hitgroups. A hit
means one recorded native attack/damage event; it does not mean one bullet,
pellet, discharge, or successful shot. No accuracy inference is permitted.

## Owning sources inspected

- NativeExtractor/extractor.c preserves encoded SourceTV events and schemas;
  SourceEventDecoder decodes their fields. A declared player_hurt schema is
  not proof that the demo contains all hurt events.
- SourceServerCombatDecoder parses native attacked lines with attacker/victim
  connection IDs, teams, weapon, raw damage and remaining HP/armor. It currently
  discards the trailing hitgroup. Kill records carry only a headshot flag.
- SourceDamageReconciliation validates identities, enemy membership, official
  rounds and the ordered remaining-HP ledger; its native fallback checks lethal
  attacks against deaths when SourceTV omits hurt events.
- MatchExtraction already gates damage on complete reconciled rounds/combat.
- ExtractedStatistics is persisted in MatchAnalysisRevision.StatisticsJson;
  old revisions lack body evidence and must remain unavailable until reprocessed.
- ReprocessTournamentHandler creates new revisions with the current policy;
  original artifacts, previous results and immutable snapshots remain preserved.
- Existing weapon breakdowns count kills/headshots, not all hits.

## Original evidence inspected

Local preserved source index: artifacts/flash-evidence/evidence-index.json
(Dust II and Inferno, acceptance tournament
dfcffa88-9b30-4a48-8e59-9478b1b7b93c). Across the indexed native logs there are
769 attack lines, all with hitgroups, including hits with health remaining.
This is an inventory across overlapping logs, not an official eligible total.
Observed labels include all seven supported regions and generic. Official
totals must be reconciled after round selection and overlap handling.

## Availability and denominators

Only reconciled eligible official rounds contribute; self/friendly/world damage
is excluded. Use capped effective HP loss from the existing ordered ledger, not
raw overkill. Missing hitgroup evidence is unavailable, never zero. Generic,
unknown and unsupported labels retain separate explicit buckets and contribute
to denominators; they are not silently reassigned to the silhouette. Percentages
use all recorded eligible enemy damage events / effective HP damage in the
selected scope. Zero denominator has no percentage. Damage availability is
independent of hit availability. Old JSON without body evidence remains valid.

Native-log reconciliation is evidence of recorded events, not an independent
certification of every engine hit. This feature does not modify capture, Agent,
native extraction, shot association or historical evidence in place.

## HEAT-07 — Reconciliation and repeatability

Run `./research/reconcile-body-heatmap.ps1` from the repository root with .NET 10
and Python available. Optional `-EvidenceRoot` and `-ReportPath` select an
authorized preserved capture index and its corresponding saved report. The
default uses the local acceptance artifacts above. No service is started and no
database, game process, secret or persisted revision is changed.

The C# replay verifies artifact hashes, parses SourceTV/native observations,
and runs the current identity, team, official-round, ordered-death and damage
reconciliation gates before body aggregation. It checks every player's damage
against the saved successful analysis. Its output is compared with a separate
Python parser of the original text, with its own HP ledger, official round
selection, region mapping and filter denominators. The independent parser does
not import application calculations. Generated results stay under ignored
artifacts/body-heatmap-reconciliation/.

Result: 224 map/team/player/weapon scopes reconciled, including zero-hit
player/weapon combinations. Dust II: four official rounds, 177 recorded enemy
hit events, 3066 effective enemy HP. Inferno: four official rounds, 191 events,
3023 HP. No generic/unknown/unsupported observations survived eligible enemy
selection in these two maps; targeted fixtures cover those buckets and their
denominators. The 769-line source inventory above includes overlapping logs
and ineligible observations and must not be used as the report total.

Policy v18 stores body evidence in the existing revision JSON. Reprocessing uses
the existing authorized command and creates fresh revisions. The offline replay
and old/new JSON tests establish calculation and serialization compatibility;
this session did not enqueue persistent reprocessing or certify a live capture.

Verification: Release solution build passed with zero warnings/errors; Debug
solution build was blocked by the existing Web/Agent/Visual Studio DLL locks.
Those processes were preserved. Focused backend tests passed 85/85. Frontend
type checking, production build, lint and explicit Orval drift check passed.
There are three new automated SVG/localization/source-render tests, three
existing statistics tests and eighteen report-data tests, all passing. The
existing Vite bundle-size warning and offline exporter WebRootPath warning
remain.

An additional existing source-render suite passed the tournament acceptance
report assertion but failed its unrelated player-directory assertion: the
unchanged PlayersPage excludes bots, while the old test expects a bot link.
That suite reported two passes, one failure and four missing-fixture skips.
No unrelated player behavior or assertion was changed to obtain a green run.
No computer use, visual inspection or live interaction acceptance was performed;
the owner explicitly reserved those checks.

## Modified file inventory

Feature changes relative to the completed reporting phase (`cd4fc95`):

```text
PROJECT.md
docs/project-roadmap.md
research/BodyHeatmapReconciliation.cs
research/body-heatmap-evidence.md
research/reconcile-body-heatmap.ps1
research/reconcile-body-heatmap.py
src/CorleonMatch.AppHost/MatchAnalyses.http
src/CorleonMatch.Application/Matches/Processing/BodyHitEvidence.cs
src/CorleonMatch.Application/Matches/Processing/ExtractedAnalysisPolicy.cs
src/CorleonMatch.Application/Matches/Processing/ExtractedStatistics.cs
src/CorleonMatch.Application/Matches/Results/BodyHeatmapCalculator.cs
src/CorleonMatch.Application/Matches/Results/GetTournamentBodyHeatmap.cs
src/CorleonMatch.Infrastructure.Tests/BodyHeatmapTests.cs
src/CorleonMatch.Infrastructure/Telemetry/MatchExtraction.cs
src/CorleonMatch.Infrastructure/Telemetry/SourceBodyHitEvidence.cs
src/CorleonMatch.Infrastructure/Telemetry/SourceServerCombatDecoder.cs
src/CorleonMatch.Web/ClientApp/openapi.json
src/CorleonMatch.Web/ClientApp/package.json
src/CorleonMatch.Web/ClientApp/scripts/body-heatmap.test.mjs
src/CorleonMatch.Web/ClientApp/src/api/generated/models/bodyHeatmapReport.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/models/bodyHitCoverage.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/models/bodyHitEvidence.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/models/bodyRegionStatistics.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/models/extractedStatistics.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/models/getTournamentBodyHeatmapParams.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/models/index.ts
src/CorleonMatch.Web/ClientApp/src/api/generated/tournament-results/tournament-results.ts
src/CorleonMatch.Web/ClientApp/src/components/organisms/body-heatmap.tsx
src/CorleonMatch.Web/ClientApp/src/components/organisms/sticky-report-filters.tsx
src/CorleonMatch.Web/ClientApp/src/constants/body-regions.ts
src/CorleonMatch.Web/ClientApp/src/features/reports/reports-page.tsx
src/CorleonMatch.Web/ClientApp/src/features/tournaments/tournament-body-heatmap.tsx
src/CorleonMatch.Web/ClientApp/src/features/tournaments/tournament-statistics-page.tsx
src/CorleonMatch.Web/ClientApp/src/localization/body-heatmap.ts
src/CorleonMatch.Web/ClientApp/src/localization/en.ts
src/CorleonMatch.Web/ClientApp/src/localization/fa.ts
src/CorleonMatch.Web/Controllers/TournamentResultsController.cs
```
