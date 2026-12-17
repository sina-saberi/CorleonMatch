> Fresh-start update: the owner requested empty application data while preserving administrator access and the ten bots. The local tournament/result/evidence/audit tables are now empty, MinIO was already empty, old Agent snapshots are archived outside its active data directory, and frontend sample data/synthetic report generators have been removed. Refresh Web and restart Agent to discard old in-memory state. See the latest reset entry in `project-roadmap.md`.

# Bot match through Web and Agent

Implementation checkpoint: 2026-12-18. Builds and live acceptance belong to the owner. This document does not claim that a match has been run with these changes.

## Run after rebuilding

1. Rebuild and restart Web/Aspire and the Agent. Keep the existing PostgreSQL/MinIO volumes and credentials. Web startup applies its existing migrations; this change adds no schema migration. The existing debug session was left running with its old binaries.
2. Sign in to Web and exactly one Agent with the same operator account. In Agent settings, validate the CS:S dedicated-server installation and storage. The installation needs the selected maps, SourceMod, SDKTools, SDKHooks, the Corleon plugin/gamedata and either the published `.smx` or the installed SourceMod compiler. No human game client is needed for an all-bot roster.
3. In Web, create a tournament with capacity ten, two installed maps, four rounds per map and switch after two rounds. Choose five seeded bots per team in the existing participant fields. Alternatively use **Teams → Add bots** on an upcoming tournament; selection registers, readies and assigns the bots. Do not include an unready human in an all-bot acceptance run.
4. Open **Overview** and use the existing operation button, now bound as **Start match**. The calling account's Agent hosts the server. It waits for the full bot roster, performs configured warmups and starts official play unattended. Scheduling does not gate startup. Keep Web and Agent open; Agent may remain in the tray.
5. The same Overview button offers pause/resume according to server-confirmed phase. It offers recovery only for interrupted runs, with the coordinator's existing ownership/pre-match guards. **Actions → Abort** marks the tournament aborted; the owning Agent reconciles and stops its server. The global slot remains held until stop acknowledgement. Tray Exit still performs safe shutdown.
6. **Matches** shows map score and evidence/analysis state. Scores come from confirmed server observations and remain visible before upload/analysis. Hover the existing status text for round outcomes and extractor/policy versions. Administrators may click **Analysis failed** to request a new immutable analysis revision; keyboard activation is supported. A retry never reruns the match. The request ID is retained across an uncertain retry within the mounted page.
7. **Statistics** shows the actual roster, map progression, nullable kills/deaths, K/D, headshot fraction, ADR and team comparisons where evidence supports them. Hover a player's name cell for coverage/provenance. Unknown or partially covered totals remain `—`; zero is shown only when the stored result confirms it. These are draft statistics and do not publish rankings. Tournament cards and the dashboard's recent scores/counts also read the backend.

## Development extractor configuration

Scores do not require extraction. Demo statistics require a configured native extractor, matching SHA-256 pin, MinIO access and a running analysis dispatcher. AppHost now forwards supported `Telemetry:*` settings from its configuration/user secrets to Web. It does not enable extraction implicitly.

The AppHost user-secrets store had no Telemetry settings when inspected during this checkpoint. The binary found at `/home/sina/corleon-extractor` cannot be read by `corleon-extractor` and its hash differs from the older roadmap pin. It was not executed, copied or enabled. Build/publish the intended current native extractor to a location readable by the worker account; preserve the private home directory permissions.

After the owner supplies the built binary and its explicit pin, this helper saves only local development configuration:

```powershell
./scripts/telemetry/Set-DevelopmentExtractor.ps1 `
  -Runtime wsl -Distribution Ubuntu `
  -ExtractorPath /opt/corleonmatch/corleon-extractor `
  -Sha256 '<SHA-256 of the intended built extractor>'
```

The helper reads the hash as `corleon-extractor`, checks it against the supplied pin and writes `Telemetry:EnableTrustedDevelopmentExtraction`, `ExtractorRuntime`, `ExtractorPath`, `ExtractorSha256` and `WslDistribution` to AppHost user secrets. It does not build or execute the extractor. Restart Aspire/Web afterwards. An existing Pending revision can then be picked up by the dispatcher. Production isolated extraction remains a separate, unaccepted deployment concern.

## Endpoints and control semantics

- `GET /api/dashboard`: actual player/active-tournament counts, next tournament/readiness, up to three recent confirmed map scores. The recent candidate window is bounded to 100 visible tournaments/eight runs; this is not a historical archive API.
- `GET /api/tournaments/{id}/operations`: host/admin Agent connection availability for the calling account. Multiple Agents are rejected rather than choosing an arbitrary machine. Presence does not replace Agent installation checks.
- `POST /api/tournaments/{id}/operations`: cookie/CSRF-protected `start`, `warmup`, `pause`, `resume`, `stop` or `recover`; expected tournament version required. Application authorization and active-run ownership are checked before dispatch; Agent refreshes authorization/version before operation. No automatic mutation retries.
- `GET /api/tournaments/{id}/results`: same visibility policy as tournament detail; ordered maps, operational score, analysis status/version, frozen identities, nullable metrics, rounds and coverage. Internal paths, object keys and raw failure diagnostics are omitted.
- Existing administrator `/api/matches/{mapMatchId}/analyses` inspection/retry routes are generated and the failed status control uses the retry route.

Web sends the operation through a transient SignalR request to the sole connected Agent for the operator. Commands are never queued/replayed after reconnect. The server waits up to 90 seconds; an unconfirmed reply is not proof that the action failed. Inspect Agent logs and refreshed run state before issuing another command. The existing persisted run, Agent checkpoint and manifest upload receipts own recovery/idempotency. Bot startup success may mean the unattended sequence is armed while bots are still joining; Web reads the actual phase independently.

## Preserved design and deferred data

No WPF XAML, assets, theme or layout classes were redesigned. Existing Web card/table/chart slots and operation/status controls were bound to live data. Unavailable tournament metrics now show `—`. Other unsupported report panels retain their approved composition with empty sources/unknown placeholders and have searchable `TODO(BACKEND_REPORT)` source comments: rating/rankings, historical growth/performance, weapons, economy, chemistry, utility/clutch/streak, career/profile reporting. Unbound administration/settings bindings are marked `TODO(BACKEND_BINDING)` and remain outside this match flow. Their values must not be used as evidence of actual match performance or backend configuration.

## Verification handoff

- Ran only `npm run api:generate` and `npm run api:check` from ClientApp, including the permitted offline backend compile/export. Both completed; no contract drift. Generation uses the separate `ContractGeneration` output configuration to avoid locks held by Visual Studio/Web. The export warns that `wwwroot` does not exist before an SPA production build.
- No frontend build/type check/lint, solution or Agent build, SourceMod/native compilation, automated tests, API requests, migration execution, browser/computer automation or live tournament was performed. No debug session was stopped, database/object evidence deleted, credential changed, commit created or push performed.
- Owner checks: authentication/authorization and CSRF; one/offline/multiple Agent behavior; uncertain reply; stale configuration; bot admission; both maps/halftime; pause/resume/abort; manifest upload including native uppercase `L*.log`; backend outage/restart; analysis disable/failure/retry; null metric coverage and language changes. Start with `src/CorleonMatch.AppHost/TournamentOperations.http` and `MatchAnalyses.http`.
