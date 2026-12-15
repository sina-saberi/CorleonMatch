# Implementation checkpoint

## Current slice

Connected implementation: administrator opens Players (persisted human/bot catalog), creates tournament with existing configuration form + host/team selectors, POST persists settings/maps/confirmed roster/team assignments, list/detail read backend data, edit PUT persists settings/host/roster with expected-version check. Existing Agent synchronization reads the same tournament; roster now includes IsBot and localized bot labels. No preview-store writes on these routes. This journey is compiled, not verified against a live database/UI.

## Decisions and modified areas

- Player is now a Domain entity independent of Identity; existing human player IDs remain identical to account IDs, while ten stable bot IDs have no login accounts. IsBot has no public mutation API or domain mutator. Only migration seeding creates bots; human factory always produces IsBot=false.
- PostgreSQL migration IndependentPlayers creates Players, backfills humans BEFORE rebinding participant FK, seeds ten bots, then adds restricted participant FK. Startup adds missing human profiles in development/production; never changes seeded bot records. Migration generated but NOT applied. Do not execute Down against bot-containing data.
- Administration handlers enforce Administrator role independently of HTTP. Host must resolve to a human profile. Duplicate/unknown roster IDs and team/capacity violations rejected. PUT checks aggregate Version and EF concurrency; configuration/roster changes share one SaveChanges boundary.
- Backend CQRS/controller, Domain player/host assignment, EF configuration/migration/seeding, Agent read models/labels, Orval-generated client, existing web list/detail/editor/player routes, English/Persian strings. Existing user startup/session/package changes preserved. No commits/pushes.

## Verification

- Full solution build: passed, zero warnings/errors (latest includes Agent bot labels).
- Frontend TypeScript/production build: passed; Vite reports large bundle warning.
- Frontend lint: passed without warnings after submit-handler correction.
- Offline Orval generation and explicit api:check: passed; no contract drift. Expected development wwwroot warning during export.
- EF has-pending-model-changes: no pending model changes. Database migration/queries have NOT been exercised against PostgreSQL. No SQLite portability claim.
- git diff --check: passed, line-ending notices only.
- Named API smoke requests added: src/CorleonMatch.AppHost/Tournaments.http. They have NOT been executed. Prior RCON loopback smoke remains the only protocol runtime check.

## Remaining/disconnected

- Operational MVP remains incomplete. A08–A16 server coordinator, global server ownership/authorization, Launch & Join, exact bot orchestration/match identity mapping, warmup plugin, official state machine, scores/halftime, admission, capture/ingestion/synchronization and recovery remain disconnected/unimplemented. Existing internal SourceRcon/DedicatedServerSession are still not UI-wired. Never claim these as playable.
- A17 clean-PC distribution acceptance and A18 LAN acceptance pending; A19 deferred.
- Web catalog now uses authenticated GET /api/tournaments (latest 100 authorized records, all lifecycle statuses/archive flags, real map/participant counts). Agent shortlist remains four. Detail permits authorized historical/archived records and returns actual participant/ready counts. Server-confirmed scores remain unavailable and display unknown/approved empty state.
- Player creation/account/detail/report/dashboard routes outside the replaced list still contain previews. No human CRUD/ranking/achievement backend exists; seeded bots are not yet integrated with statistics. Do not claim ranking exclusion or statistics support as accepted.
- Mandatory UI correction completed in source: approved tournament grid/search/filter popover, detail hero/summary/tabs/Outlet, player table/search/sort/pagination/action popovers, configuration card arrangement and responsive/RTL classes restored. Real data stays in query adapters. No Agent XAML redesign; pre-existing user startup/retry screen preserved.
- Domain/API warmup configuration still only exposes existing three editable flags; duration/respawn/weapon enforcement needs server-side implementation, not invented engine cvars.

## Exact next action

Run targeted PostgreSQL API smoke for this slice using existing development configuration without resetting data: migration preservation, idempotent ten-bot seed, admin/non-admin/CSRF checks, create mixed/all-bot roster, duplicate rejection, edit/stale version, and Agent host visibility. Then implement backend-authorized durable server operation claim/report contract and wire a tournament operational coordinator into existing Agent controls using actual readiness evidence; integrate assigned bot reconciliation through verified CS:S commands/server plugin. Continue from docs/agent-operational-roadmap.md and relevant telemetry design sections. Do not stop at adding another unused primitive.

## UI correction and continued implementation

- Source-only restoration compared against Git HEAD; original literal className sets retained for tournament list/detail/card/form/teams and player table. This is a static check, not visual acceptance. New host selector is inside existing General card; participant selection uses existing team-card conventions after existing form sections. Bot badges use existing identity rows. No screenshots/browser/computer use.
- Restored original tournament action dialogs now submit generated Orval ApplyTournamentAction API calls (admin-only, handler authorization, expected version + EF concurrency), refresh affected catalog/detail/Agent queries, and retain dialog on errors. Domain restricts lifecycle transitions. This implements real cancel/abort/archive/restore, not match execution.
- Original team drag/click swaps and equal-size auto-assignment persist through existing versioned configuration API using player IDs, including bots. No fixture skill ratings used; unknown rating/score cells remain unknown. Team membership additions/removals are in the configuration editor. Existing player account actions remain unavailable for persisted rows until human CRUD is implemented; no fake password/deletion behavior enabled.
- Player name/bot catalog is readable to authenticated users; create/update/actions remain Administrator-only in HTTP and handlers. Public bot mutation remains absent. Optional non-link PlayerIdentity presentation preserves styling where no real profile consumer exists.
- Final checks: Release solution build passed zero warnings/errors; frontend build/typecheck and lint passed; explicit api:check passed. Vite large-bundle and export wwwroot warnings remain. Active Debug Web/Visual Studio session locked assemblies; it was left running. Contract script supports CORLEONMATCH_CONTRACT_CONFIGURATION=Release for isolated builds. No migration/live API/gameplay acceptance performed in this pass.
- Next: verify current slice against PostgreSQL/current owner-controlled runtime; then implement durable backend host-operation claim/report + Agent coordinator and bot reconciliation. A08–A16 operational workflow is still pending. Preserve approved UI structures while connecting consumers; do not replace pages again.

## Targeted startup fixes

- GetPlayerCatalogQuery codegen failure: added IRepository<Player> to the existing explicit Wolverine scoped-service allowlist, alongside the other EF-backed repositories. ServiceLocationPolicy remains strict; no global relaxation or application service lookup introduced.
- Aspire frontend public HTTP endpoint fixed at localhost:5173 via WithEndpoint; API reference/proxy and Vite strictPort unchanged. AppHost restart needed to apply. No layout/style changes in this fix.
- Release solution build passed zero warnings/errors. Temporary terminal-only harness used real infrastructure registration/runtime compilation with anonymous auth: generated/invoked GetPlayerCatalogQuery, GetTournamentCatalogQuery, CreateTournamentCommand, UpdateTournamentCommand and ApplyTournamentActionCommand; all reached their expected authorization gate without InvalidServiceLocationException. No database access/migration, HTTP listener or game launch in harness. Harness restore reported an existing Identity 10.0.8 NU1902 advisory; no package versions changed.
- Existing debug session left running. Aspire restart/port observation and authenticated DB queries remain unverified in this targeted fix.
