# Agent tournament operations

For the latest Web start/control bindings, real score/statistics display, extractor configuration and owner verification steps, see [Bot match through Web and Agent](bot-match-web-agent.md).

Restart/rebuild Aspire/Web and the Agent after updating. Web startup applies the TournamentOperations and GlobalActiveTournament migrations. If several legacy tournaments are Ongoing, reconcile them explicitly before applying the unique index.

Use the existing ready tournament and existing controls:

1. **Start Warmup** starts the owned server, verifies RCON/map readiness, installs the Corleon plugin, applies configuration and spawns assigned bots. Scheduled time does not gate startup.
2. **Launch & Join** requests connection to the published LAN endpoint. An already-running same-installation client receives `-hijack`; another installation or multiple clients requires operator intervention. Every human needs a linked game ID. Server-side identity observation determines admission and restores the current team.
3. Wait for bots and the human to connect, then **Start Match**. Competitive rules replace warmup rules and a separate SourceTV demo begins automatically. Initial native Game Commencing events are not counted as competitive results.
4. **Pause / Resume** use the engine pause interface and read its actual pause flag. Native round-end events drive scores, halftime and completion; clicks do not supply results.
5. After a map completes, the Agent preserves evidence and advances to the next configured map. Warmup runs where configured; official play on the next map requires Start Match. The global active slot remains held across maps.
6. To terminate, use existing tray **Exit** and confirm safe stop. Recording is stopped, evidence preserved and only the owned server is shut down. Another tournament stays blocked until the backend acknowledges termination/completion. Offline acknowledgements remain on disk for recovery.

For an all-bot roster, **Start Match** runs the configured maps unattended. The Agent launches the dedicated server and waits for every roster slot. It runs configured warmups and leaves a ten-second warmup interval after the bots are admitted before starting official play. SourceTV records each official map. **Start Warmup** is available for operators who want to inspect warmup before starting unattended play.

The host must keep its validated installation and data paths stable during an active run. Restore the original operator account after session loss. Recovery checks PID, UTC start date/time, executable, run and map; it never blindly repeats official start. Ambiguous ownership requires explicit reconciliation and cannot release the platform lock automatically.

If server startup times out and **Recover Server** is available, the Agent can finish configuring the original process after confirming that it is owned and remains on the original map in the plugin's idle phase. A server crash after official play still requires an operator to review the saved evidence.

## Realtime synchronization

- The Agent connects to `/hubs/agent` with its existing authenticated session cookie. The hub supports tournament and identity queries, identity linking, claiming a run, reporting confirmed game state, subscribing to one tournament, and an authenticated heartbeat.
- The browser connects to `/hubs/tournaments`. Catalog events carry no tournament data, and detail subscriptions require existing read permission. Events invalidate the matching React Query entries. The browser continues to submit its changes through the existing REST routes.
- Initial session establishment, snapshots, reconciliation and file transfers use HTTP. Both hubs enforce authenticated sessions and same-origin browser requests. The Agent reconnects, restores its subscription, and reloads a snapshot before showing Connected.
- The claim uses a stable run ID. The Agent records an observation and its sequence before sending it, and can resend the same observation after a lost acknowledgement. The backend rejects out-of-order observations. RCON remains local. A connection loss preserves the global execution slot and lets the current game continue. Progression past a completed map waits for the backend to acknowledge its result.
- To synchronize the browser's event names and payload with the C# contract, run `npm run realtime:generate` from ClientApp. `npm run realtime:check` verifies the generated file.

## Server/build requirements

- SourceMod with cstrike, SDKTools and SDKHooks is required in the selected CS:S installation. The Agent installs only its own plugin and gamedata.
- Native compatibility checked: Windows CS:S x64 build 11003710, SourceMod 1.12.0.7264. Engine pause uses the public IServer interface with read-only runtime guards; review gamedata after incompatible engine updates. [Interface source](https://github.com/alliedmodders/hl2sdk/blob/css/public/iserver.h).
- Source and gamedata are versioned; compiled `.smx` is ignored. Publish with `scripts/agent/Publish-Agent.ps1 -SourceModCompiler <installed-spcomp64.exe>` from a clean checkout. Development source runs can compile bundled trusted source using the selected installation's scripting compiler into local runtime cache. Published packages include the compiled plugin, source and gamedata.
- Ports: game/RCON 27015, SourceTV 27016 preferred; the next free pair up to 27053/27054 is selected if occupied. Set `CORLEONMATCH_SERVER_ADDRESS` to the LAN IP if adapter selection is unsuitable. No firewall rules or elevation are performed; keep RCON protected from untrusted networks.

## Evidence and acceptance

Raw demos/native logs remain in the game folder. Hashed snapshots/manifests remain under configured `data/artifacts`; operational recovery state is encrypted with Windows user-scoped DPAPI. UI log clearing does not remove evidence. Completed-map demo, native log, console log and manifest snapshots are queued for authenticated hash-verified MinIO upload. Existing demo keys are preserved; evidence keys include the content hash and filename. Logs may contain preceding maps and must be reconciled using run/map boundary markers. Structural capture integrity remains Unverified pending ingestion; no automatic deletion or advanced statistics is implemented. At the final official round, the plugin drains SourceTV for its configured delay plus two seconds before stopping recording and reporting MapComplete. Runtime validation of this change is required.

Bounded native smoke passed server readiness, nine assigned bots in the twelve-slot configuration, warmup/official recording, engine pause/resume, actual round scores, halftime, map completion and graceful stop. Recovery/reattachment and graceful stop were also exercised. No human client was launched.

Owner acceptance still covers the existing one-human/nine-bot tournament, running-client join, reconnect, two-map transition/separate recordings, concurrent start rejection, backend interruption, Agent/server restart and tray termination. PostgreSQL migration application/concurrent request acceptance and full LAN play remain unverified. See [checkpoint](implementation-progress.md).
