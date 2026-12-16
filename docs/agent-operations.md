# Agent tournament operations

Restart/rebuild Aspire/Web and the Agent after updating. Web startup applies the TournamentOperations and GlobalActiveTournament migrations. If several legacy tournaments are Ongoing, reconcile them explicitly before applying the unique index.

Use the existing ready tournament and existing controls:

1. **Start Warmup** starts the owned server, verifies RCON/map readiness, installs the Corleon plugin, applies configuration and spawns assigned bots. Scheduled time does not gate startup.
2. **Launch & Join** requests connection to the published LAN endpoint. An already-running same-installation client receives `-hijack`; another installation or multiple clients requires operator intervention. Every human needs a linked game ID. Server-side identity observation determines admission and restores the current team.
3. Wait for bots and the human to connect, then **Start Match**. Competitive rules replace warmup rules and a separate SourceTV demo begins automatically. Initial native Game Commencing events are not counted as competitive results.
4. **Pause / Resume** use the engine pause interface and read its actual pause flag. Native round-end events drive scores, halftime and completion; clicks do not supply results.
5. After a map completes, the Agent preserves evidence and advances to the next configured map. Warmup runs where configured; official play on the next map requires Start Match. The global active slot remains held across maps.
6. To terminate, use existing tray **Exit** and confirm safe stop. Recording is stopped, evidence preserved and only the owned server is shut down. Another tournament stays blocked until the backend acknowledges termination/completion. Offline acknowledgements remain on disk for recovery.

The host must keep its validated installation and data paths stable during an active run. Restore the original operator account after session loss. Recovery checks PID, UTC start date/time, executable, run and map; it never blindly repeats official start. Ambiguous ownership requires explicit reconciliation and cannot release the platform lock automatically.

## Server/build requirements

- SourceMod with cstrike, SDKTools and SDKHooks is required in the selected CS:S installation. The Agent installs only its own plugin and gamedata.
- Native compatibility checked: Windows CS:S x64 build 11003710, SourceMod 1.12.0.7264. Engine pause uses the public IServer interface with read-only runtime guards; review gamedata after incompatible engine updates. [Interface source](https://github.com/alliedmodders/hl2sdk/blob/css/public/iserver.h).
- Source and gamedata are versioned; compiled `.smx` is ignored. Publish with `scripts/agent/Publish-Agent.ps1 -SourceModCompiler <installed-spcomp64.exe>` from a clean checkout. Development source runs can compile bundled trusted source using the selected installation's scripting compiler into local runtime cache. Published packages include the compiled plugin, source and gamedata.
- Ports: game/RCON 27015, SourceTV 27016 preferred; the next free pair up to 27053/27054 is selected if occupied. Set `CORLEONMATCH_SERVER_ADDRESS` to the LAN IP if adapter selection is unsuitable. No firewall rules or elevation are performed; keep RCON protected from untrusted networks.

## Evidence and acceptance

Raw demos/native logs remain in the game folder. Hashed snapshots/manifests remain under configured `data/artifacts`; operational recovery state is encrypted with Windows user-scoped DPAPI. UI log clearing does not remove evidence. Structural capture integrity remains Unverified pending the ingestion extractor; no automatic upload/deletion or fabricated advanced statistics is implemented.

Bounded native smoke passed server readiness, nine assigned bots in the twelve-slot configuration, warmup/official recording, engine pause/resume, actual round scores, halftime, map completion and graceful stop. Recovery/reattachment and graceful stop were also exercised. No human client was launched.

Owner acceptance still covers the existing one-human/nine-bot tournament, running-client join, reconnect, two-map transition/separate recordings, concurrent start rejection, backend interruption, Agent/server restart and tray termination. PostgreSQL migration application/concurrent request acceptance and full LAN play remain unverified. See [checkpoint](implementation-progress.md).
