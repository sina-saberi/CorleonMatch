# Operational implementation checkpoint

> **Continuation pointer:** The current, checkable project status and next tasks are maintained in [project-roadmap.md](project-roadmap.md). This file records the earlier operational implementation checkpoint and its evidence; use the roadmap for current execution status.

Baseline: 33fdc1a. Existing web/WPF layouts preserved; no XAML or stylesheet edits.

## Connected functionality

- Scheduling is informational in Domain, frontend validation and date picker. Agent already prioritizes Ongoing and includes past Upcoming tournaments.
- Existing Start Warmup/Start Match/Pause/Resume call the coordinator, authenticated backend capabilities, DedicatedServerSession and SourceRcon. Launch & Join uses the actual endpoint and -hijack for an existing same-installation client; launch is not claimed as admission proof.
- POST/PUT/GET /api/agent/runs: scoped claim, owner-authorized monotonic observations, idempotent repeats, persisted phases/results/endpoint. Claim and Tournament.Start share SaveChanges. Unique nullable TournamentRun.ActiveSlot plus unique Tournaments.Status WHERE Status=2 enforce global exclusivity. Pause, crash, disconnection and restart retain the lock; only stopped-server acknowledgement/completion releases it. Browser abort is reconciled by the owning Agent.
- SourceMod plugin: warmup respawn, money/random allowed weapons and bans; identity admission; assigned bots mapped to actual server user IDs; competitive cvars; native round scores; Alpha/Bravo halftime restoration; official-only per-map SourceTV. Existing web/Agent consumers show real state/score/progress; no fixture analytics published.
- Last-map completion and existing tray Exit stop recording, preserve hashed artifacts/manifests, gracefully stop the owned server, then report completion/abort. Tray Exit is the explicit termination path. Sign-out/settings changes cannot abandon a run.
- DPAPI checkpoint and PID/start-date/time/executable checks support reattachment without match-start replay. Durable map-change intent reconciles actual map before configuration. Stopped acknowledgements retry after backend loss. Ambiguous ownership stays blocked; production code has no forced server-kill path.
- Bounded rolling diagnostics, redacted native console tail and real server/SourceTV health use existing UI consumers. Raw originals remain in game storage; copied captures remain in configured data/artifacts.

## Verification

- Release solution build: passed, zero warnings/errors. SourcePawn 1.12.0.7264 compilation and self-contained win-x64 publishing passed.
- Frontend build/typecheck/lint and offline Orval generation/check passed. Existing bundle-size/export wwwroot warnings remain.
- Wolverine runtime smoke: three operation messages and five existing tournament messages generated and reached expected authorization gates using real registrations, without DB queries. Existing Identity package advisory appeared during temporary harness restore; versions unchanged.
- Bounded native CS:S build 11003710 smoke, two bots/no human client: RCON readiness; mapped bots on correct teams; warmup recording off; competitive cvars; official demo; actual engine pause flag/resume; two genuine round-end outcomes induced by slay; halftime Alpha CT->T / Bravo T->CT; MapComplete 1:1; recording closure (302522 bytes, finalized header 22.89 s / 1526 ticks / 368 frames); graceful shutdown. PID/start-time recovery and graceful shutdown also passed.
- Found/fixed adapter binding, Windows native-console input incompatibility, startup-auth readiness race, command-only pause acknowledgement and Wolverine handler-name discovery. Failed startup-smoke processes were interrupted only after validating their recorded PID/start time/executable; evidence retained. All owned smoke servers stopped.
- Additional native smoke passed maxplayers=12, interface guards and nine mapped bots (Alpha 5 CT / Bravo 4 T), warmup recording off and graceful stop.
- Read-only PostgreSQL smoke loaded the existing 10 participants, 10 assignments and 3 maps through repository FindAsync with AutoInclude. In-memory domain checks passed past scheduling and pause/interruption lock retention versus explicit stop release.
- EF model consistency passed; generated SQL contains both unique constraints. Migrations NOT applied in this pass. Concurrent PostgreSQL requests/authenticated HTTP workflow not runtime-tested. Existing debug session untouched.
- Static screen class-sequence comparison passed; no browser, screenshots, Computer Use or interactive client test. Diff reviewed before commit.

## Activation and remaining work

Restart/rebuild Aspire/Web and Agent to load the new API/migrations. Multiple legacy Ongoing rows require explicit reconciliation.

Owner acceptance: existing ready one-human/nine-bot tournament -> Start Warmup -> wait for bots -> Launch & Join -> Start Match -> Pause/Resume -> finish or tray Exit/confirm stop -> start another tournament. Also check existing-client join, reconnect, two-map transition/separate demos, backend interruption, Agent/server restart, pending acknowledgements and concurrent-start rejection. Full end-to-end LAN acceptance is not claimed.

Capture structural integrity remains Unverified in manifests. Full extractor/stop-marker validation, artifact upload/MinIO ingestion, normalized analytics/rankings, highlights and Telegram remain pending A15/A19. Originals are retained; no verified advanced results are published.

SourceMod with cstrike/sdktools/sdkhooks is required. Engine pause uses Windows IServer SDK calls guarded by read-only interface checks, verified on installed x64 build 11003710. Review gamedata after incompatible engine updates. Interface source: https://github.com/alliedmodders/hl2sdk/blob/css/public/iserver.h . Compiled .smx is ignored, not committed. Publishing uses a current compiled asset or -SourceModCompiler; source runs can compile bundled trusted source using the installation compiler into local runtime cache.

Ports: game/RCON 27015, SourceTV 27016 preferred; the next free pair up to 27053/27054 is selected if occupied. CORLEONMATCH_SERVER_ADDRESS selects the LAN IP on a multihomed PC; otherwise prefer an active IPv4 interface with a gateway. No firewall changes/elevation.

Next: owner acceptance above, then durable artifact ingestion/structural validation. A08-A14/A16 consumers are connected; A18 manual acceptance and A15/A19 ingestion/analytics remain open.

Publication: codex/playable-tournament preserves this tested checkout. Remote master has eight independent overlapping server-library/UI commits; they are preserved, not silently merged or overwritten. Review integration separately before merging these competing runtime paths into master.
