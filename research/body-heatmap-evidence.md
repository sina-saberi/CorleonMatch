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
