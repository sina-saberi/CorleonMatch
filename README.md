# CorleonMatch

Self-hosted Counter-Strike: Source LAN tournament management. The Web application manages players, teams, tournaments and reports; a separate Windows Agent owns the game server, roster admission, match control and capture uploads.

## Architecture

- .NET 10 modular monolith: Domain, Application (Wolverine CQRS), Infrastructure (EF Core, Identity, PostgreSQL, MinIO), Web (API and SPA).
- React, Vite, TypeScript, Tailwind, shadcn/ui, React Query, Zustand and Orval.
- Windows WPF Agent, SourceMod plugin and local RCON; SignalR coordinates Web and Agent, HTTP handles snapshots and uploads.
- Native extractor processes captured demos and server logs into revision-scoped draft statistics. Operational scores are independent of extraction.
- Aspire orchestrates local development; Docker Compose deploys Web and infrastructure. Agent distribution is separate.

Engineering rules: [AGENTS.md](AGENTS.md). Business decisions, history and remaining work: [PROJECT.md](PROJECT.md). Research: [telemetry research](research/match-telemetry/research-notes.md).

## Prerequisites

.NET 10 SDK, Node/npm, Docker, and Windows for the Agent. A compatible CS:S dedicated server installation with selected maps is required for matches. The Agent provisions its bundled server plugins and dependencies automatically. Use WSL Ubuntu and the pinned native extractor for development analysis.

## Local development

Set CorleonMatch.AppHost as the startup project in Visual Studio and press F5.
When keeping a manually launched hosting Agent alive, select the solution launch
profile **Aspire only (keep Agent running)**. The existing **Aspire + Agent**
profile remains available for starting both. Restarting only the `web` resource
in Aspire does not launch an Agent. A duplicate Agent launch raises the existing
instance and exits; it does not replace that process's build or session settings.
Aspire runs ASP.NET Core and Vite as native processes, with PostgreSQL and MinIO
as containers. The frontend listens on all network interfaces at port 5173 when launched through Aspire.
Keep port 5173 free before starting AppHost. Vite proxies
API calls to Web and provides hot reload. Production Docker builds are not part
of the development startup path.

On the PC, use http://localhost:5173. On a phone connected to the same LAN, use
`http://<PC-LAN-IP>:5173`. Browser API, realtime and avatar URLs use that same
origin through Vite's proxy; internal Web/database/storage addresses stay local.
The frontend endpoint is proxyless so Aspire does not restrict it to loopback.
Restart AppHost after changing its endpoint configuration. Keep Windows Firewall
access to TCP 5173 scoped to Private networks and the local subnet; no router
port forwarding is needed. A router DHCP reservation for the PC keeps its LAN
address stable. If its address changes, use the new address without editing the
project. To inspect the current address, run `Get-NetIPConfiguration` in PowerShell.

For command-line development or live acceptance, build and launch the Debug
configuration together:

    dotnet build CorleonMatch.slnx -c Debug
    dotnet run --project src/CorleonMatch.AppHost --configuration Debug --no-build --launch-profile http

The bundled Aspire CLI can select existing Debug project resources even when
the outer `dotnet run` command selected Release. A Release build alone does not
prove that the running Web application contains the changes. Build the actual
resource configuration before an authorized restart; compare a completed map's
`analysis.policyVersion` with `ExtractedAnalysisPolicy.CurrentVersion` when
checking which analysis implementation produced it. Never restart an active
match or debugging session merely to load a build.

For a full frontend type check, run `npm run typecheck` from
`src/CorleonMatch.Web/ClientApp`. The production
frontend build runs the same check before bundling. Visual Studio IntelliSense
uses the TypeScript project settings, which target ES2022 for compatibility
with its bundled language service.

## Production deployment

Install Docker Engine (or Docker Desktop) with Docker Compose. From the repository
root, use this command if `.env.production` does not exist.

    Copy-Item .env.production.example .env.production

Edit .env.production to set POSTGRES_PASSWORD, MINIO_ROOT_PASSWORD and
ADMIN_PASSWORD to separate strong values. Set the desired admin username,
display name and email. The file is ignored by Git. Do not copy development
credentials or commit the production file.

Build and start:

    docker compose --env-file .env.production up -d --build

On the host, open `http://localhost:8081`. On another device connected to the
same trusted LAN, open `http://<host-LAN-IPv4>:8081`. Use `WEB_PORT` from
`.env.production` if you chose a different port. Run `ipconfig` on Windows
to find the IPv4 address under the active Ethernet or Wi-Fi adapter.

Compose publishes only the Web port on the host. It listens on all host
addresses, so a DHCP address change requires only sharing the new URL. Users
may need to sign in again at the new address. For a stable URL, reserve the
host's address in the router's DHCP settings.

If Windows Firewall blocks access from another device on a trusted LAN, run
this once in an elevated PowerShell. Replace `8081` if you chose a different port.

    New-NetFirewallRule -Name CorleonMatch-Web-LAN -DisplayName 'CorleonMatch Web (LAN)' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 8081 -RemoteAddress LocalSubnet -Profile Private

Set the connection's Windows network profile to Private only if you trust that
network. Keep HTTP on the trusted LAN. For Internet-facing deployments,
configure HTTPS with a trusted reverse proxy and appropriate forwarded-header
configuration before exposing the service.

For subsequent starts, open Docker Desktop and bring up the stack with this command.

    docker compose --env-file .env.production up -d

To have existing containers resume after a Windows sign-in, enable Docker
Desktop's start-on-sign-in setting and leave the stack running when you shut
down. Compose services use `restart: unless-stopped`.

The image builds the SPA with Node and publishes ASP.NET Core with the compiled
SPA in wwwroot. The final image uses only the ASP.NET Core runtime, running as
a non-root user. The web service applies the existing PostgreSQL migrations
and seeds the administrator on first startup.

The Compose project has separate persistent PostgreSQL, MinIO and Data
Protection volumes; it never reuses Aspire's development volumes. To update,
pull the desired source revision and repeat the up command. To stop without
deleting persistent data:

    docker compose --env-file .env.production down

Do not use down -v unless you intend to permanently delete deployment data.
Changing environment passwords does not reset credentials in existing
PostgreSQL databases or administrator accounts. Back up persistent data before
updates. MinIO_TAG can be pinned to an approved image release for reproducibility.
PostgreSQL and MinIO are the current runtime dependencies.

### Updating Web on the single-node K3s deployment

Run `./deploy/kubernetes/Update-Web.ps1` from the Windows checkout for an
existing one-replica Web deployment in `counter`. It builds the committed
revision for Linux amd64, copies the image to the node, imports it into K3s,
and waits for the Web rollout. Use `-SshTarget user@host` if the node address
changes. The SSH account needs node access and permission to run `sudo k3s ctr`.
The upload uses the existing private `~/corleonmatch-migration` directory.
PostgreSQL, MinIO, and their volumes stay in service during the Web restart.

To deploy local edits, run `./deploy/kubernetes/Update-Web.ps1 -IncludeWorkingTree`. This builds a distinct local image from tracked changes and new, non-ignored C# and client TypeScript sources in the Web, Application and Infrastructure projects. Review the working tree first. The default command builds HEAD.

Replay assets live in the writable `corleonmatch-replay-asset-uploads` claim.
Manage them through **Settings → Monitoring → Uploaded replay assets**.
For a deployment using an earlier read-only asset mount, migrate its GLBs
into the upload claim and verify their checksums before rolling out the
upload-only release. Keep a rollback copy on a separate machine and preserve
any uploaded files with matching names. Remove the legacy mount from the
deployment after verifying playback from the upload claim.

`deploy/kubernetes/counter-lan.yaml` provides a Web-only NodePort on 30080.
On this installation, trusted LAN browsers use `http://192.168.0.219:30080`.
The service stays in place through Web updates. Apply the bootstrap data and
Web manifests when provisioning a new deployment, and use the updater for
subsequent Web releases. Remote Windows Agent connections require trusted
HTTPS.

Production match analysis uses the non-root bubblewrap extractor. After
verifying namespace isolation and extraction on the deployment host, set
`TELEMETRY_ENABLE_ISOLATED_EXTRACTION=true`,
`TELEMETRY_SECCOMP_PROFILE=./deploy/seccomp-bubblewrap.json` and
`TELEMETRY_EXTRACTOR_SHA256` to the verified image binary's SHA-256 in
`.env.production`. Reverify the pin after rebuilding the native extractor.
The profile is based on the Moby default seccomp profile at revision
`9d58f27ab0a9f63de127e6ab0f6ccc249ef22ec3`, with namespace setup calls
required by bubblewrap. Its license is included in `deploy/LICENSE.moby`.
Keep capabilities dropped and no-new-privileges enabled.

## Profile pictures

In player Settings, the avatar edit button opens the image picker. Selection previews the picture locally; the existing profile Save action persists it together with the other personal fields. PNG, JPEG and static WebP images are limited to 2 MiB and 4096 × 4096 pixels. The server validates image headers and dimensions independently of filenames and browser MIME types.

Saved pictures are reused in the player directory, tournament participant/team lists, rankings, reports, profile banner and signed-in account header. Shared player rows observe the existing player catalog cache; saving a picture refreshes that metadata. Players without a picture, or whose image cannot load, retain the two-letter initials fallback.

Pictures use the private `corleonmatch-avatars` bucket in the existing configured MinIO/S3 service and the existing Identity avatar reference. Authenticated image requests enforce player-view/self/account-management permissions. Replacement changes the image URL version; no public bucket or storage credentials are exposed. Include the avatar bucket in storage backups. Previous objects are retained; automatic avatar cleanup is not configured. No avatar schema migration is required.

## Run the Agent

Portable Agents request Windows administrator approval through their executable
manifest. Debug/framework-dependent launches now request the same UAC approval
before settings detection or server provisioning and relaunch the Agent elevated.
Cancelling approval stops that launch without retrying the prompt. For attached
Visual Studio debugging, run Visual Studio as administrator; otherwise the
elevated Agent runs separately from the original debugger bootstrap. The relaunch
explicitly carries the validated backend origin from the launch profile across
UAC; it does not depend on inherited environment variables or relay credentials.
All build modes can use the saved backend address or the existing address dialog
when no backend is configured. Installer
provisioning waits for its elevated helper and preserves its actual exit code.
Close CS:S clients using the selected installation before dependency updates:
administrator rights cannot replace a DLL that a running game has loaded.

Agent releases embed an offline server dependency bundle: CSS:DM `2.1.6-git328`
(SourceMod 1.12 package), SourceMod Windows `1.12.0.7265` with the CS:S gamedata
from commit `b1761f4` / build `7268`, and Metamod:Source `1.12.0.1231`.
Build 7268 has no official Windows archive at preparation time; only its CS:S
gamedata is overlaid on the reviewed Windows package. Both x86 and x64 CSS
native modules are included and their PE architecture is checked before use.
These are pinned dependencies, not a claim of in-game acceptance against every
future Valve update.

`Install-Agent.ps1` invokes the installed Agent's headless provisioning hook.
With no selected/discovered valid game yet, provisioning is deferred to Agent
setup. First launch after a portable update, installation detection/settings
save and every stopped-server startup verify and repair the same embedded
bundle. Installation and gameplay require no external plugin downloads.
File hashes are verified before writes; valid files are left untouched. Repairs
back up replaced managed files under the selected data folder's
`dependency-backups/<old-content-hash>/`. Existing configs, INI/VDF files and
unrelated plugins are preserved. A server lease or running SRCDS defers disk
changes until ownership is reconciled and the server stops; failures are logged
in `%LOCALAPPDATA%/CorleonMatch/Logs/agent.log` and retried before startup.

CSS:DM plugins reside under `cstrike/addons/sourcemod/plugins/disabled/cssdm`.
Legacy active CSS:DM copies are preserved under that disabled directory.
The Agent loads CSS:DM for standalone Deathmatch and tournament warmup. Regular
Casual uses standard rounds. CorleonMatch owns bot quotas, so dm_bot_quotas
stays disabled. The native extension initializes once per server process with
a level reload before the join address is published. No level reload is
needed to move from warmup to official play. Clients use standard CS:S.

Upstream sources and licenses accompany the binaries in
`cstrike/addons/corleon-dependencies/sources.zip` and `NOTICE.txt`: CSS:DM is
GPL-2.0-or-later, SourceMod is GPL-3.0 with its upstream exceptions, and Metamod
uses zlib/libpng. Source trees include pinned recursive submodules and build
instructions. Optional GeoIP/MySQL/cURL extensions and the separate MaxMind
database are excluded. The reviewed package URLs/hashes are in
`scripts/agent/Prepare-ServerDependencies.ps1`; maintainers rebuild with
PowerShell 7 (`pwsh -File scripts/agent/Prepare-ServerDependencies.ps1`).
Publishing verifies the checked-in bundle checksum and embeds it in the
single executable, including the accompanying source; no extra sidecar is
needed by the existing portable updater. Web deployment remains separate.

Use **Actions > Abort match** to terminate Deathmatch administratively. It
retains `Aborted`/`Stopped` status and stores the stopped player totals without
awarding natural completion. Timer expiry follows normal completion. An offline
host stops on reconnection; abort is not a synchronous offline shutdown. Completed standalone sessions now record SourceTV and structured/native evidence
through the shared capture/upload path. Interrupted captures remain local evidence;
they do not become completed reports.

From the repository root:

    dotnet run --project src/CorleonMatch.Agent/CorleonMatch.Agent.csproj

Configure CORLEONMATCH_API_URL for the backend (HTTPS, or HTTP on loopback). Sign in to Web and exactly one Agent with the same operator account. Validate the server installation and storage in Agent settings. Preferred game/RCON and SourceTV ports are 27015 and 27016; the Agent can select a free pair. The engine may listen on different nearby ports: the Agent discovers only listeners owned by its verified server process, authenticates RCON and confirms the actual map; use the confirmed SourceTV port rather than assuming 27016. CORLEONMATCH_SERVER_ADDRESS overrides LAN address selection. Keep RCON protected and configure firewall access only as needed.

The Agent automatically links an unlinked operator only when the selected game's
logs contain one unambiguous identity and no local dedicated server is running.
Background checks preserve existing account links without replacement prompts.
To deliberately replace a link, save Agent settings while no tournament or local
dedicated server is active; an unambiguous different identity requires confirmation.
Logs containing multiple accounts are ignored because server and client can share
the same log. Use
the stable backend address (`http://localhost:5072` in local development), rather
than an Aspire-assigned internal process port. Recovery checkpoints are bound to
the configured origin and operator account. Closing the Agent window only hides
it; tray Exit stops an active hosted tournament. Process-loss recovery uses the
retained checkpoint and verified server ownership. Preserve those files and
historical match identities when troubleshooting.

Start Server launches the dedicated server with `-insecure +sv_lan 1` and the selected match map. Launch & Join starts a closed client with `cstrike.exe -steam -game cstrike -insecure +sv_lan 1 +connect IP:port` using the authorized match endpoint. The Agent reuses an open client and refreshes the endpoint before sending the connection command to the game window. The connection command beside the tournament name copies a freshly authorized `connect IP:port` command for manual fallback, with copy feedback. Confirm actual server admission; process startup or command delivery alone does not establish a connection.

Official start requires each non-excluded roster member to be connected, on the assigned team, and to have spawned during the current warmup. Warmup death/respawn does not revoke readiness. Disconnect, team change, exclusion, a map reload or a fresh warmup clears it; a new valid spawn is required. When the last human disconnects, bot replenishment waits while a human roster member is still required. If every human is explicitly excluded, the remaining bot roster resumes without requiring a spectator connection. Both the Agent and server plugin enforce this rule. Use the matching Agent and plugin (1.3.10 or later); missing readiness evidence keeps official start disabled.

The plugin synchronizes the engine bot quota to admitted roster bots plus a single pending admission, so excluding or withdrawing a bot does not cause automatic unassigned replacements. Warmup disables native round-win conditions after the engine’s initial Game Commencing transition and resets native warmup scores; official start restores normal round-win conditions.

Deathmatch warmup runs on each scheduled tournament map, in tournament order. Change the order in tournament map selection. The host needs the scheduled BSP files and should prepare NAV files for maps used with bots before hosting. Existing client downloads and FastDL cover the scheduled maps.

Warmup uses CSS:DM free-for-all with the warmup weapon list minus tournament
bans. Players choose their own equipment in the CSS:DM menu. Warmup scores
reset at official start. The Agent restores the scheduled rules and disables
CSS:DM, including active spawn protection, before recording official rounds.

Start Match begins official play and recording on the already loaded map once the roster is ready. The level changes between scheduled maps. An active Agent checkpoint from an older version can still reconcile a previously configured separate warmup map.

Tournament controls always show Start Warmup/Start Match, Pause, Resume, Launch & Join and Recover Server. Unavailable actions are disabled. Launch & Join is available for a ready ongoing server even without a team assignment; the server plugin keeps unassigned players on the spectator team. Ongoing tournaments are visible to signed-in Agent users for spectating; operator permissions remain required for match controls.

Ready participants can copy the connection command from the Web tournament page and join without installing the Agent. An unlinked player remains a spectator. In their own Web profile action menu, **Link game account** opens a dialog with a copyable `!link CODE` command and a local expiry time, even if they already have a game link. Enter the command from the game client you want to use during tournament warmup. Successful redemption replaces the player's previous game link for the current and future maps. Each code works once, expires after 20 minutes, and is replaced when the player generates another code. Code generation requires an enabled account with participation permission. Each game identity can belong to one player.

Operations plugin 1.3.13 handles the chat command without broadcasting it and
passes a SHA-256 verifier, rather than the displayed code, through the owning
Agent. Its startup checks include standard and code-length hash vectors.
The host must own the active run; the backend rechecks warmup phase, readiness,
team membership, identity uniqueness and current/future frozen roster slots.
Earlier maps are preserved. Failed redemption attempts are limited per observed
game identity/run/map; five attempts exhaust a 20-minute window. Account security
stamp changes invalidate outstanding codes. Only verifier/expiry metadata is
kept in the existing Identity token store, so no database migration is needed.
Replace the Agent and bundled plugin together through normal startup; do not
reload a new plugin into an active match. The legacy HTTP admission form remains
for compatibility but is no longer opened by the normal `!link` flow.

Aspire can start offline without a Telegram bot token. To enable Telegram, set the
Aspire secret from the repository root, then restart Aspire:

```powershell
dotnet user-secrets set "Parameters:telegram-bot-token" "YOUR_BOT_TOKEN" --project src/CorleonMatch.AppHost
```

AppHost forwards it as `Telegram__BotToken` to Web. For production, supply that
environment variable (Compose reads `TELEGRAM_BOT_TOKEN` from the ignored
`.env.production`). Set `Telegram:ChatId` in Web's environment-specific appsettings
JSON. Development uses test group `-1005935655465`; Production uses
`niku-cs-solutions` (`-5457923993`). Token and destination changes require
restarting Web. Tokens are protected in memory and are not copied into the
configuration database; legacy database credentials/destinations are ignored.
All messages target the group's general conversation, with no topic ID.

Bot messages use fixed conversational Persian copy with familiar gaming terms;
they do not follow the website's selected language. `Pulse:PublicBaseUrl` is
`https://counter.emtedaad.com/` in Production and `http://localhost:5173/` in
Development. Tournament announcements include website and Telegram-connection
buttons; results include statistics and available map-demo buttons. Late uploaded
demo links are added by editing the existing results post. The connection button
opens `/players/me/settings?section=connected&connectTelegram=1`, preserves that
destination through sign-in/required password changes, and starts the existing
account-link operation once. It opens the returned Telegram bot link; the user
still completes Telegram's Start action. Already-linked accounts remain unchanged.

Settings retains enable/disable, proxy and notification choices, plus connection
and test-message actions. Bot-token, group-ID and topic-ID inputs are removed from
the page and save contract. Announcements are in Persian and display tournament
time in UTC. Players link Telegram in their profile and use Ready/Withdraw on an
upcoming tournament's message. The server verifies the link and applies the same
participation rules as the website. Updates use long polling, so the bot must be
free of other simultaneous pollers or webhooks. Changing bot identity resets its
update cursor; restarting with the same identity preserves it.

To distribute the portable Windows x64 Agent, compile the current SourceMod plugin and publish a self-contained executable:

```powershell
./scripts/agent/Publish-Agent.ps1 -Version 1.0.0 -SourceModCompiler 'C:\path\to\spcomp64.exe' -ApiUrl https://your-tournament-host
```

The release is `artifacts/agent/releases/1.0.0/win-x64/CorleonMatch.Agent.exe`. The .NET runtime, Agent artwork, fonts and compiled Corleon plugin are bundled. Omit `-ApiUrl` to prompt for the HTTPS server origin on first launch. The Agent requests administrator privileges at runtime and runs without an installer or Windows startup registration. It still requires a compatible local game installation for game operations.

Sign in to Web as an administrator and open **Administration settings → Agent releases**. Upload the executable with its matching three-part version. Versions must increase. Releases are stored in the private MinIO `corleonmatch-agent-releases` bucket (override with `Minio:AgentReleasesBucket` when isolating a deployment). The authenticated header download menu always downloads the current release. Keep this bucket in the existing object storage backup scope and use trusted HTTPS certificates.

Web sends the Agent EXE in 512 KiB chunks. To resume after refreshing, sign in as the same administrator, enter the same version and reselect the same file. Web checks its SHA-256 and resumes at the last confirmed offset. Temporary files share the replay upload volume under `.uploads/agent`. The next upload check removes parts idle for seven days. The current release stays available until the entire executable passes validation and is stored in MinIO.

After signing in, portable Agents check for newer releases periodically when idle, ask for approval, verify the downloaded size, SHA-256 and executable version, then replace the executable and restart. An active owned tournament defers the update. Settings, sessions and captures remain under LocalAppData/CorleonMatch or the selected data folder. Publish matching Web and Agent versions and test new releases before uploading them. The executable can also be replaced manually after exiting the Agent.

## Standalone matches

Open **Matches**, choose **Create match**, select Casual match or Deathmatch,
pick one installed map, set capacity and configure weapon restrictions. Select a
category to allow only that group, or use Ban all and enable individual choices.
Create the match with an empty roster. On the match page assign registered players
or bots before starting. Casual uses Alpha/Bravo teams; free-for-all Deathmatch
shows an individual roster and assigns engine sides internally.
The host needs tournament creation and own-match management permissions, and a
signed-in Windows Agent connected to the same Web instance. Start once. The
server goes straight into play without waiting for the full roster. Casual
initialization needs a connected player on each side. Roster players can join
or reconnect during play and link their account with `!link CODE` if needed.
Players can use the connection command on the match page.
Use **Abort match** in the match action menu to end a saved session and release
its slot, including when its Agent is offline. If the server continues running,
stop it on the host.
Casual defaults to 16 rounds with a side switch after eight. Deathmatch defaults to five
minutes. Pick five or ten minutes, or enter a whole number from 1 to 60.
The timer starts when play goes live and stops during pauses. At expiry the
server saves the final scores through the same flow as **Finish Deathmatch**.
The operator can still finish early. Use **Actions → Abort match** to abort an
ongoing session. This releases its reservation and asks the hosting Agent to stop
its owned server on synchronization or reconnection; existing results and capture
files are retained. The operational panel keeps start, reset, pause, resume, join,
recover and Deathmatch finish separate from administrative actions.

**Actions → Configuration** opens the saved settings. Managers can edit an
unarchived match only before its first run; other states are read-only. Editing
preserves the match ID, mode, host and roster. Capacity changes must accommodate
the existing teams. Concurrent changes require a refresh before retrying.
**Actions → Archive match** hides an unstarted or terminal session from the
normal match list without deleting its statistics or recording references.
Existing detail links remain readable. Abort an ongoing match before archiving it.
The Agent's **Reset map** discards the current attempt and restarts the same
map without warmup. Round scores, player kills/deaths and the Deathmatch timer
start fresh; only the replacement attempt appears in the completed match report.
Standalone sessions record SourceTV and detailed combat evidence. Completion
waits for the SourceTV frame queue to drain before preserving and uploading the
finished capture. Reset retains discarded evidence separately.

Reopen a completed session under **Matches**. Casual uses the same full Statistics
panels as tournaments. Deathmatch retains individual kills/deaths, K/D, headshots,
accuracy, kill streaks, awards, everyone-versus-everyone duels, weapon performance,
body hits and kill/death location heatmaps. Team comparisons, round/opening/clutch
reports, objectives, economy, ADR and tournament ratings are omitted for Deathmatch.
Both modes remain outside global Reports, career ratings and Dashboard results.
Older sessions without detailed captures retain their saved kill/death summary;
missing detailed evidence cannot be reconstructed.
Deploy the Web migration, updated Windows Agent and recompiled Corleon plugin
together. Existing records default to tournament mode.

### Deathmatch host setup

Standalone Deathmatch and tournament warmup use the same bundled CSS:DM
plugins. Both use free-for-all and random respawns. A kill against another
player counts even when both players share an engine side. Only standalone
Deathmatch saves these kills to a match report. Older reports retain the
rules recorded when they were played.

CSS:DM's equipment plugin builds its usual player menus and bot pools from
the allowed firearms for the current map. Standalone Deathmatch excludes the
host's bans. Warmup also applies the tournament warmup allowlist. The pool
is set in memory after host configuration loads. No host equipment file is
overwritten. Players retain CSS:DM's New, Same and Random choices wherever
multiple options are available.

CSS:DM's preset plugin chooses random spawns. For a map with no supplied
preset, the server creates a preset file from reachable navigation areas or
collision-checked expansion around native spawn points. A map with too few
valid points fails setup. Prepare custom maps and their NAV files in advance.

The Agent bundles [CSS:DM 2.1.6-git328](https://github.com/alliedmodders/cssdm/releases/tag/v2.1.6-git328)
with changes to equipment and protection. The modified plugin sources, patches,
upstream source archives and license notices accompany the binaries. Rebuild
the Agent and compile the matching Corleon plugin together. Detailed reports
require the configured extractor and object storage.

## Bot difficulty presets

The Agent assigns a fixed CS:S difficulty by bot player ID on every map and
replacement spawn. Renaming a bot or changing its team does not change its tier:

| Difficulty | Bots |
| --- | --- |
| Easy | Fredo, Tessio |
| Normal | Tom, Tattaglia |
| Hard | Sonny, Barzini, Sollozzo |
| Expert | Vito, Michael, Clemenza |

Presets are defined in `TournamentBotDifficulty.cs`; additional bot IDs default
to Normal. The Agent writes each tier into the per-map roster configuration,
and the plugin passes it explicitly to `bot_add_t`/`bot_add_ct`.
`cm_roster` includes `requestedDifficulty` (0–3 for bots, -1 for humans) as
configuration evidence, not a measurement of observed playing strength.
Use the rebuilt Agent and plugin together. These presets require no database
migration and do not alter historical reports or the installation's BotProfile.db.

## Enable development reports

Build the intended native extractor from src/CorleonMatch.NativeExtractor using its build script and pinned dependency. Install the executable at a path readable by the dedicated WSL worker, for example /opt/corleonmatch/corleon-extractor. Obtain its SHA-256 and configure AppHost:

    ./scripts/telemetry/Set-DevelopmentExtractor.ps1 -Runtime wsl -Distribution Ubuntu -ExtractorPath /opt/corleonmatch/corleon-extractor -Sha256 '<actual SHA-256>'

Restart Aspire. The analysis dispatcher processes pending revisions. Production extraction remains disabled until its isolated runtime is verified.

## Play and report a tournament

1. Create a tournament, choose installed maps, configure rounds and halftime, assign ready participants to Alpha/Bravo. For a bot smoke run use ten bots, two maps, four rounds per map and switch after two.
2. Warmup is enabled by default and follows the selected tournament map order. In the Agent, use Start Warmup, then Start Match after admission. Official play requires an explicit operator start, including all-bot games. Humans need linked game identities and Launch & Join. Scheduled time does not gate startup. Only one active run is allowed. Enable warmup before starting a tournament.
3. Use pause/resume as needed. The Agent reports confirmed scores, switches sides, records each official map and advances maps. Each official map requires its own operator start; a pending cross-map start finishes only after fresh readiness, without a second click.
4. Abort via Actions to end the tournament and release its active slot immediately, including when its Agent is offline or the run is interrupted. The Agent shuts down its owned server and preserves files when it next synchronizes. Before a fresh launch, it can archive an exited server’s stale installation marker and private configuration after verifying that its owning tournament is aborted and manageable by the operator. Markers for live or non-aborted servers remain protected. Old Agent reports cannot reactivate the aborted run. An interruption alone retains the slot; a normal Agent stop or completion releases it after acknowledgement. On uncertain replies, inspect the current run before retrying; do not start a duplicate server.
5. Completed maps upload demos, native/console logs and manifests to MinIO. Matches displays scores and analysis status; Statistics displays available draft metrics. Unknown metrics are not zero.
6. Administrators can request tournament reprocessing from its banner without replaying the game. Original captures and prior revisions are retained.

For troubleshooting, inspect Agent logs, Aspire Web logs, upload receipts and analysis status. Preserve existing volumes and evidence. See PROJECT.md for known limitations and acceptance status.
## Draft historical reports

Archiving a tournament, casual match or deathmatch removes it from ordinary lists, dashboard activity, reports, player statistics and replay access. The underlying records and files are retained. Administrators can use **Settings → Archive** to restore a session and return it to its original visibility. A delegated manager can archive within their existing permissions. Only the Administrator role can browse the archive or restore a session.

The authenticated GET /api/reports/matches?skip=0 endpoint pages through visible tournaments (follow nextSkip until null). Each row represents one completed map and its latest successful draft analysis; pending or failed retries do not duplicate or erase that revision. Reports use frozen roster identities, with nullable metrics for incomplete evidence. Period filters use the original capture receipt date because gameplay timestamps are not yet persisted. CT/T filters select per-round combat; map wins remain whole-map outcomes.

Player profiles derive flash throws and average spending per round from live game-server telemetry. Spending capture uses the SourceMod DHooks extension and matching CS:S gamedata for the purchase hook. The profile shows covered-map counts when only part of a player's history has verified telemetry.

Apply the pending PlayerCombatBreakdown PostgreSQL migration through the normal approved deployment procedure before using the updated application. Existing evidence is retained: use administrator reprocessing to create v3 weapon/side breakdowns for old captures. The migration has not been applied or verified against a database in this development checkpoint. SQLite migration/provider acceptance remains pending.

In ClientApp, npm run test:reports exercises source report aggregation with Node 24 built-in test support. Use npm run build, npm run lint and npm run api:check for consolidated frontend/contract checks. PostgreSQL integration tests require the existing dedicated local *_test database configuration; never point them at tournament evidence storage.

## Tournament statistics v4

The tournament results API now includes calculated statistics with value, evidence status and explanation codes. Immutable analysis JSON preserves survival, streaks, clutch attempts, official plants and available flash/smoke observations; TournamentStatisticsSnapshots preserves each source-revision set and its formula version. Corleon Rating v1 is calculated from combined tournament totals, with shared awards for exact ties. HE damage is the only utility award criterion. Weapon Performance dynamically selects five weapons and retains all weapon aggregates.

The additive TournamentStatisticsEvidence migration has been applied to the current local PostgreSQL databases. Existing results/evidence are preserved. Other deployments must apply their normal migrations. SQLite acceptance remains pending.

Use the existing administrator reprocess action normally. For controlled acceptance without stopping a running debugger, scripts/acceptance/run-statistics-acceptance.ps1 -TournamentId <id> -RunName <name> authenticates the existing configured administrator and invokes the same supported Wolverine commands in an isolated in-process host. It opens no HTTP server and does not initialize/reset accounts or databases. Its request ID is retained under ignored artifacts for idempotent repetition; choose a new run name for an intentional new revision set. Original snapshots and artifact metadata are checked before/after.

ClientApp commands: npm run test:statistics, npm run test:reports, npm run build, npm run lint and npm run api:check. Set STATISTICS_RENDER_REPORT to the acceptance tournament-results.json, then npm run test:statistics:render to render the actual page source in English/Persian. This is not browser interaction testing. See docs/project-roadmap.md for current verification and remaining research. Restart a running Web debug session to load the updated API before live page acceptance.


## Corleon Pulse

`/pulse` manages persisted announcements and single-answer polls. Administration
requires `pulse.manage` (included for administrators); authenticated users receive
website publications through the header bell. Drafts can be edited, published now
or scheduled, archived, and deleted while still drafts. Published polls accept only
their predefined options and can be closed manually or at their closing time.
Read/dismissal state and votes are stored per account. Linked Telegram and website
votes use the same account identity, so voting on both channels does not add a
second vote. Vote changes follow the poll's setting.

The notification menu includes Mark all as read. It marks all currently visible
website publications as seen for the signed-in account, including entries older
than the latest five, and clears their automatic-opening eligibility. New
publications remain unread. Existing votes, dismissal timestamps and other
accounts are unchanged. Read state survives refresh and sign-in on another device.

Administrators with `pulse.manage` can see a paginated viewer list in each Pulse's
details, showing display names and first-read times. It uses the same saved
website read states as the viewer count, including Mark all as read. Telegram
group-only views are not individually tracked. No email, account credentials or
individual poll answers are included in the viewer response.

Manual Telegram publications retain the editor's bold, italic, underline,
strikethrough and safe links using standard Bot API text entities; paragraphs,
bullets and numbered lists retain their text structure. Premium is not required.
Emoji and Persian text use UTF-16 entity offsets. Poll answer buttons remain
separate from the formatted message. Restart Web after upgrading, then publish a
new draft to check the presentation; already delivered posts are not reformatted
automatically by this change.

Apply the additive `20261230220946_PulseFoundation` migration through the normal
approved deployment procedure, then restart Web to load the new endpoints. The
existing Telegram synchronization worker advances scheduled publications and
closing times even when Telegram is disabled. Telegram delivery uses the existing
bot/chat/topic settings. Optionally configure `Pulse:PublicBaseUrl` to the public
HTTP(S) application origin for website links on manual Telegram publications.
API requests and expected responses are in `src/CorleonMatch.AppHost/Pulse.http`.

Tournament announcements, readiness messages, results and highlights now create
source-linked Pulse posts and share its delivery tracking. Existing tracked
Telegram message IDs are adopted for edits; readiness callbacks retain their
tournament behavior. A destination change does not automatically replay old
system posts. Private account-linking replies and connection-test messages remain
part of their existing account/settings workflows.

Delivery claims are saved before calling Telegram. Confirmed receipts record the
message ID; subsequent content updates edit that message. Definite failures retry
with bounded backoff. A message must be sent for the first time within 24 hours
of its intended publication time; unsent deliveries then expire and cannot be
revived with Retry. Scheduled Pulses use their scheduled instant. Tournament
announcements use tournament creation time; results and highlights use the
completed run's time. Worker restarts, content updates and late discovery do not
renew that window. Existing delivered messages can still be edited to close
buttons or add demo links. Website visibility and poll voting deadlines remain
independent of the Telegram delivery cutoff.
Timeouts, interrupted sends and missing receipts remain
uncertain and require an explicit retry decision because the message may already
have arrived; retrying a first send is also subject to the 24-hour cutoff.
The administration details show the recorded outcomes, including expired delivery.

The migration is generated but has not been applied at this checkpoint. Offline
Pulse tests cover the new migration operations and queries on isolated SQLite,
Wolverine authorization/lifecycle handlers, shared voting identity/concurrency,
and Telegram delivery receipts. This does not certify full SQLite deployment or
live PostgreSQL/Telegram acceptance. See PROJECT.md for verification status.

## Tournament demo playback

`/demo-player` plays registered tournament recordings from MinIO. Choose a recording by clicking the empty viewport or the tournament name in the existing match-information header. A tournament map's existing status control opens its recording when one is available; failed-analysis retry keeps its existing priority. Links accept `tournamentId` and `captureId` (or `mapId` to select the newest registered capture for that map). Both the catalog and every demo/asset read enforce the existing tournament visibility permissions. Replay parsing runs in a disposable browser worker and validates downloaded length/SHA-256 before decoding. It does not change saved results or require an analysis reprocess.

The player reuses the local `D:/css-3drendered-browser` engine, with GDR 0.2.0 and Three.js 0.188.0. Its narrow temporary-entity parser patch is applied idempotently by `npm ci`/`npm install` through `scripts/patch-gdr.mjs`; a changed upstream parser fails the patch explicitly. The existing controls drive playback, recorded-time statistics/events and the selected player's first- or third-person camera. A single camera button beside playback speed displays the current view and toggles first/third person. First person is the default when a recorded player is available. When the followed player dies or becomes unavailable, auto follow waits five replay seconds, preferring a living teammate before an opponent and preserving the view mode. A respawn cancels the pending switch; seeks and manual selection reset it. If no living player is available, selection holds. The Auto follow control disables handoffs. In third person, drag the viewport to orbit and use the mouse wheel or a two-finger pinch to zoom. Pointer Lock is not used. The event log supports combined searches such as `headshots`, `round 3 bomb plants`, player names and weapons, including localized labels and Persian round numbers. Space and arrow shortcuts operate only with canvas focus. Scores attribute recorded round outcomes to the frozen Alpha/Bravo roster at each outcome, preserving team identity across halftime. Player rows also show health and armor from the current replay sample; absent samples remain unavailable, and a recorded dead player has zero health with no live armor value. Player rows show recorded kills/deaths and sampled health/armor; assist and damage-dealt fields are omitted. Below the vitals, a time-based inventory strip shows flashbangs, smoke, HE, secondary and primary firearms, and carried C4. Knives are omitted. Multiple recorded flashbangs use a stacked icon with a localized count badge. Unknown/dead inventories are withheld, and ambiguous gun transitions are not guessed. Sampled HP/AP are separate from attacker-attributed damage and are not used to invent damage totals. The reference has no decoded replay audio, so the existing volume slider stays disabled. Official reconciled statistics remain in tournament Reports.

The planted C4 appears at its recorded ground position and orientation until defuse, detonation or the next round. Its dedicated model is included by the fidelity converter. Smoke, flash blindness, explosions, grenade flight/throw presentation and sniper zoom are rebuilt from the current replay time, including after seeking. First-person flash/scope overlays never apply to third-person or free cameras. The worker retains grenade paths, blindness, FOV changes, planted-C4 positions and recorded explosion/light packets. Lightweight smoke shapes, flash fade, sampled grenade release lead-in, first-person release gestures and Elites hand alternation are visual approximations; they do not alter gameplay events or statistics.

Knife swings use recorded primary/secondary player-animation events, including misses. Current fidelity packs preserve the original first-person hands rig and slash/stab clips. Third-person slashes use the shared knife swing, while stabs use a cosmetic arm reach. Older baked packs retain a simpler first-person motion until rebuilt. All knife motion follows replay time, including pause and backward seeking. Rebuild and replace the three fidelity packs together to obtain the authored first-person knife animations; asset setup preserves existing packs.

In first-person view, an active planted bomb keeps a countdown notification in the event-feed corner until defuse, explosion or the next round. The timer uses the recorded C4 timer length and plant time. Defuse progress appears only when following the player actively defusing, and disappears on cancellation, death, completion or a camera/player change. Native player defusing flags, progress-start time and duration reconstruct attempts even when SourceTV omits begin-defuse events. Native bomb deadline differences align that timing with the replay clock; event-based begins remain a fallback. Objective timing is independent of the bomb's world-model position. Both displays follow replay time through pauses, speed changes and seeks; missing timing stays unknown rather than assuming a bomb duration.

The browser stores recording and GLB binaries in OPFS for one hour from the first cache write, scoped to the signed-in user and file URL/version. Downloads use sequential 4 MiB byte ranges; each chunk is committed separately so refreshing resumes from the first unfinished chunk. A one-byte range request checks current authorization, ETag and total size before reusing local files. The cache has a 2 GiB reservation budget, evicts expired/old idle entries as needed, and is cleared on login/logout. Expiry is enforced on access and cleanup, rather than promising physical deletion while the browser is closed. OPFS and Web Locks require a supported secure browser context (HTTPS or localhost); unsupported contexts or storage quota failures fall back to an uncached download. Browser eviction/clearing site data also removes the cache. Parsing, integrity checking and 3D scene construction still run after refresh; parsed replay state is not persisted. No HTTP response cache, credentials or authentication tokens are stored by this feature.

Manual replay range requests are in `src/CorleonMatch.AppHost/TournamentReplays.http`. The native OPFS regression can be run from ClientApp with `node --test scripts/binary-file-cache.test.mjs`; it launches an isolated headless Chromium profile and fixture server, with no production database/account access. Set `CORLEONMATCH_TEST_BROWSER` if Chrome/Edge is not at a standard Windows installation path.

On a new Windows machine, run the replay asset setup from the repository root. Supply your game/server installation containing `cstrike` and `hl2`, and the local replay converter checkout with its npm dependencies installed under Node 24. Follow the converter's README to install Blender 4.5, Plumber and the pinned SourceIO under its `.tools` directory. You can also pass their paths with `-Blender`, `-Plumber` and `-SourceIO`.

```powershell
./scripts/replay/Prepare-ReplayAssets.ps1 -GameRoot 'X:\Counter-Strike Source' -ConverterRoot 'X:\css-3drendered-browser'
```

By default the script prepares the eight playable maps in the tournament catalog: Dust II, Inferno, Mirage, Nuke, Train, Aztec, Cache and Overpass. Aim Warmup is only used for practice. Put the matching server BSPs in `cstrike/maps` under their catalog filenames, including `de_mirage.bsp`, `de_cache.bsp` and `de_overpass.bsp` for the custom maps. Pass `-Maps de_dust2,de_inferno` to prepare a subset. The script installs successful exports, reports missing BSPs with a failing exit status, and preserves existing GLBs on rerun.

The script uses CorleonMatch's fidelity exporter for `t.glb`, `ct.glb` and `gear.glb`. Keep these three packs together for authored weapon grips and stance clips, dual Elites, grenade throw animations, first-person weapon models and the planted C4. To rebuild an old set, move all three files to a private backup folder before rerunning. If you already have the current map and model packs on another machine, you can copy the private `replay-assets` folder instead of exporting again.

Prepare self-contained `<map>.glb`, `t.glb`, `ct.glb` and optional `gear.glb` using the reference project's existing converters and the matching installed game files. The converter output in `ClientApp/.local/replay-assets` is a staging folder for uploads. Game assets stay out of Git, Docker build context and the SPA bundle. The authenticated `/api/tournaments/{tournamentId}/replays/assets/{name}.glb` endpoint serves uploaded team/equipment packs and maps configured for that tournament. Missing map assets keep playback unavailable while preserving decoded metadata. Use the original map revision. The filename alone cannot identify a map revision when the recording exposes no comparable CRC.

Administrators can view and upload GLB packs in **Settings → Monitoring → Uploaded replay assets**. Uploads accept GLB 2.0 files up to 512 MiB and resume by content checksum. After a disconnect, select **Resume upload**, or choose the same file again after refreshing. A replacement becomes visible to playback after validation completes.

Web needs a private writable `ReplayAssets:UploadDirectory` for uploaded packs and resumable partial files. Development defaults to `ClientApp/.local/replay-assets/.uploaded`, and native production defaults to `ReplayAssetUploads` under the Web content root. Compose mounts a volume at `/app/ReplayAssetUploads`. Kubernetes uses the matching claim in `deploy/kubernetes/counter-data.yaml` and mount in `counter-web.yaml`. Abandoned files in the upload directory's `.uploads` subdirectory can be removed during a maintenance window when no uploads are in progress.

### Monitoring and backups

Administrators can use **Settings → Monitoring** to see Web RAM and uptime, host or container RAM, free space on the backup filesystem, and sizes by data category. Object usage is the sum of stored object payloads. Storage cleanup can permanently remove demo recordings, match evidence, and uploaded replay assets after confirmation. Removing demo recordings or manifests takes affected recording or reprocessing features offline while retaining existing analysis results.

**Back up now** queues a ZIP. Web also starts an automatic backup every 24 hours and retains the two newest completed archives, including manual backups. An existing archive remains available if a replacement fails. Downloads can contain user data and should be kept private. The ZIP includes the PostgreSQL custom-format dump, uploaded GLBs, and the application's demo, avatar, and Agent release buckets with object metadata. Backups exclude application configuration, credentials, the Data Protection key ring, and unfinished upload chunks.

Set `Monitoring:BackupDirectory` to a private, persistent writable directory. Development defaults to `ClientApp/.local/backups`, and the Compose volume and Kubernetes claim mount storage at `/app/Backups`. Allow room for the two retained ZIPs, the working ZIP, and the database dump. Existing Kubernetes deployments need the backup claim and the corresponding Web environment setting and mount from `deploy/kubernetes`. The built image includes the PostgreSQL 17 client. For a native Web host, put a compatible `pg_dump` on PATH or set `Monitoring:PgDump` to its executable. Set `Monitoring:AutomaticBackups=false` to disable the schedule.

For recovery, extract the ZIP on a trusted host and restore `database/corleonmatch.dump` into an empty database using `pg_restore`. Restore `objects/<bucket>/` into the corresponding private buckets, applying each file's content type and user metadata from `object-metadata/<bucket>/`. Restore replay GLBs into the configured upload directory. Use your deployment's existing secrets and key-ring recovery procedure.

Pass `-OutputDirectory` to stage assets for a different installation. The backend opens assets on request, so refresh the replay after provisioning the configured directory. Named requests and expected status codes are in `src/CorleonMatch.AppHost/TournamentReplays.http`.
