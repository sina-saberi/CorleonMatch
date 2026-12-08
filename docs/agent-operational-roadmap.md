# CorleonMatch Agent — operational roadmap

Date: 2026-12-08. Status: design and implementation checklist; not a claim of completed functionality.
Target: first playable LAN tournament on 2026-12-09. Keep the Windows WPF Agent separate from the web deployment.

## Current checkpoint

Baseline Agent commit: ec02b5d. Five approved screens, English/Persian runtime localization, bundled Geist/Vazirmatn, installation discovery and validation, mandatory installation setup, local game ID extraction, and a bounded live session log are implemented. Build succeeds; full runtime and end-to-end coverage remain incomplete. Login still uses preview navigation, tournaments/metrics/activities and operator actions still use fixtures. The extracted ID is latest local client-log evidence, not proof of Steam ownership. Missing identity is a warning, not a setup blocker. No backend identity binding has been implemented.

## Approved control design

Rename "Operator Controls" to "Controls" (Persian: کنترل‌ها). Preserve the existing panel, design and native WPF controls.

- Administrator or authorized host of the selected tournament: retain Start Warmup, Start Match, Pause and Resume. Enable only actions valid in the current phase. A participating operator also needs a Launch & Join action; exact placement remains to be approved.
- Confirmed participant without operator permission: show Launch & Join and assigned team. No server-operation buttons.
- Other users: read-only tournament information; spectator connection only if permitted by tournament policy.
- Backend must authorize every state-changing operation; local button visibility is not authorization. Host authority is tournament-scoped. The backend supplies effective capabilities and roster, not an arbitrary client claim.
- Launch & Join resolves the validated client executable, checks for an existing game process, connects to the selected server endpoint, and reports success/failure. Do not terminate a running client or spawn duplicates. Server observes the joining identity and restores the assigned team, including on reconnect. The client is never authoritative for team assignment.
- Alpha/Bravo are permanent logical teams for the tournament; CT/T is the current map/half assignment. Restore the correct side after halftime and reconnection.
- CorleonMatch user ID is permanent; locally observed SteamID64 is an updateable linked identity. Preserve historical identity snapshots. Missing identity only logs a warning; enforce uniqueness and explicit authorized relinking later, never silently reassign historical matches. No hardware fingerprinting or ownership claims.
- Strict admission automation may be deferred for the first LAN event if necessary, with operator-controlled team assignment and spectators as fallback. Do not claim that fallback enforces roster security.

## Ordered implementation tasks

P0 = required for a reliable playable MVP; P1 = operational polish/distribution; P2 = later capabilities. Each task requires functional verification, not only a build. Mark complete after acceptance.

| ID | Priority | Task | Acceptance |
| --- | --- | --- | --- |
| A01 | P1 | Application icon | Create a new brand-matched icon, multi-resolution ICO for executable/window/taskbar/tray; readable at 16/24/32 px. Preserve approved logo. |
| A02 | P0 | System tray and lifecycle | Single instance; close window hides to tray; double-click or Open restores/focuses; explicit Exit really exits. Tray actions always English. Visible status and active-match warning. Dispose tray icon, cancellation and owned resources on actual exit; never stop a match silently. |
| A03 | P0 | Local configuration and startup | Persist validated game/data paths and language; validate writable data storage and free space. Restore settings after restart; missing installation locks operational navigation. Audit discovery races; missing game ID never locks navigation. |
| A04 | P0 | Real authentication | Replace preview login with existing cookie/CSRF client; get current user/roles, verify login/logout/session expiry; no credentials in logs or source. Fixed deployment endpoint configuration, not user-facing URL. |
| A04.1 | P0 | Persistent authentication | Save only identity cookies encrypted with Windows DPAPI (current user); validate against backend on startup, restore valid session, remove saved session on logout or rejection. Never save passwords. |
| A05 | P0 | Agent/backend contracts and identity binding | Authenticated capabilities, host assignment, confirmed roster, server endpoint, configuration revision, observed game ID reporting and explicit relinking. Existing ConnectedAccount and user ID semantics; no backend changes until separately authorized. |
| A06 | P0 | Tournament sync and local snapshot | Fetch eligible tournaments, prioritize active then nearest upcoming, cap four; load selected map/settings/roster/phases. Replace mock metrics and recent activity (max five) with real values. Persist authorized immutable match snapshot; bounded retry/backoff, cancellation, stale/offline indicators. |
| A07 | P0 | Role-aware Controls | Implement approved control design, actual capabilities and phase-dependent enablement; unauthorized requests rejected by backend. No fixture controls in production. |
| A08 | P0 | Dedicated server process ownership | Start selected validated srcds executable with absolute paths, correct map/ports, isolated configuration; prevent duplicate host; readiness probe via local RCON/status. Track owned process, capture output, handle crash and graceful stop; do not kill unrelated game/server processes. |
| A09 | P0 | Client Launch & Join | Detect running game, launch or connect using supported client mechanism; actual endpoint and credentials supplied securely. Verify connection server-side and assigned side; failure and retry paths. Do not mark joined on process launch alone. |
| A10 | P0 | Warmup orchestration | Configured per-map warmup, deathmatch/respawn, unlimited money, permitted randomized weapons and bans; stop/skip according to configuration, restore official cvars. Verify no warmup recording. |
| A11 | P0 | Official match state machine | Start official match, apply round/buy/freeze settings, lock roster, track completed rounds and scores, switch sides at configured halftime, pause/resume, finish/advance maps. Idempotent phase commands; actual events, not button presses, confirm transitions. |
| A12 | P0 | Admission and reconnect | Identify players from observed server IDs; enforce confirmed roster and assignments when available; others spectator. Reconnect restores correct side, with pause/hold or operator intervention; document manual fallback if strict enforcement cannot be finished for MVP. |
| A13 | P0 | SourceTV and telemetry | SourceTV enabled automatically; official-only separate demos per map, stop recording before warmup/map change; graceful flush and stop-marker verification. Capture native logs and SourceMod live evidence; preserve raw artifacts and quality status. No manual recording toggle. |
| A14 | P0 | Live logs and health | Wire server stdout/stderr, RCON results, lifecycle, capture/sync failures to existing AgentLog; preserve timestamps and levels, redact credentials. Persist bounded rolling diagnostic files; clear UI must not delete official evidence. Show real server/recording/sync/storage status. |
| A15 | P0 | Local result cache and synchronization | Persist completed and interrupted attempts, demos, native logs, manifest and hashes before upload. Retry idempotently after interruption, retain until acknowledged; no duplicate results or partial publication. Use existing ingestion design and authorized storage endpoints when implemented. |
| A16 | P0 | Recovery and safe shutdown | On network loss continue only authorized cached match; durable checkpoint with match/map/phase and owned PID/start time. On restart reconcile live server and capture files, avoid duplicate processes or blind command replay; distinguish interrupted from completed. Offer explicit recovery/stop when ambiguous. Tray Exit during active match requires confirmation and a safe finalize/stop policy; shutdown/crash cannot guarantee cleanup, recover next startup. |
| A17 | P1 | Installer and distribution | Self-contained Windows publish, icon/shortcuts, no Node/Python/Docker runtime dependency; install/update without overwriting settings or pending results. Test on clean second PC, firewall/port instructions and version compatibility. No automatic elevation or firewall disabling. |
| A18 | P0 | End-to-end LAN acceptance | Two actual clients, admin/host and participant permissions, invalid/valid install, missing ID, reconnect, halftime, two maps with separate demos, backend interruption, restart/tray exit, result recovery. Document failures and manual fallback before declaring playable. |
| A19 | P2 | Advanced automation | Missing-map installation, stronger live admission/identity verification, full telemetry ingest/analytics, replay highlights and Telegram delivery, richer recovery and multi-host concurrency. Reuse existing research; no speculative infrastructure. |

## Implementation order

1. A02–A04: stable desktop lifecycle, settings, real session.
2. A05–A07: real tournament/permission contract and UI, identity synchronization only after authorization.
3. A08–A09: one host and participant can launch/connect reliably.
4. A10–A13: warmup, official match, reconnect/halftime, recordings.
5. A14–A16: log/health integration, durable result protection and recovery (design these before running live matches).
6. A18: actual LAN test; A01 and A17 can proceed independently, but package before distribution.
7. A19: post-MVP improvements.

## Boundaries

Keep native Agent in .NET 10/WPF, no new external runtime requirement. Use existing API authentication, CQRS, PostgreSQL and object storage rather than adding services. Keep secrets out of logs, manifests and Git. Relevant references: match-telemetry-research.md, match-telemetry-domain-design.md, match-telemetry-ingestion-design.md. The plan is not authorization to change backend, install software, alter the game, commit or push. Prioritize playable and recoverable match execution over analytics and polish.
