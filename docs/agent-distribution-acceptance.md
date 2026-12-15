# Agent distribution and manual acceptance

Publish on a Windows .NET 10 SDK machine:

    ./scripts/agent/Publish-Agent.ps1

Copy the complete published folder to the destination PC and run:

    ./Install-Agent.ps1 -ApiUrl https://your-tournament-host

The installer uses a per-user installation, creates a desktop shortcut, and preserves LocalAppData/CorleonMatch settings, sessions and pending data. Exit the Agent before updates, publish into a fresh output folder, and run the new installer over the same install location. No elevation or firewall changes are performed. The runtime is bundled; the game/server installation is separate. Restart the Windows session after initial endpoint setup. Use a certificate trusted by Windows; certificate validation is never disabled.

Permit only required LAN game/SourceTV ports through the host firewall and keep RCON inaccessible from untrusted networks. No automatic firewall configuration is supplied. Pin backend and Agent to the same release; protocol version negotiation is not implemented.

## Required acceptance (pending)

- Second clean Windows PC: installer, icon/shortcut, settings and pending artifact preservation after update.
- Login, restart/session restoration, backend outage/retry, invalid session, logout; verify no passwords or cookies in diagnostic output.
- Invalid installation/storage, missing local game identity, identity conflict; confirmed roster and host permissions.
- DedicatedServerSession is an internal primitive, not wired to controls: exercise only with an authorized coordinator after lifecycle integration. Confirm selected map/RCON readiness, duplicate start refusal, crash marker retention and graceful stop. Reconcile ownership manually before clearing any stale lock; never kill an unrelated process.
- Remaining operational acceptance: two clients, warmup settings, roster admission/reconnect, halftime, pause/resume, two maps, distinct official recordings, backend interruption, Agent/server restart, tray exit, artifact upload retry and duplicate prevention.

No live game, LAN tournament, installer-on-second-PC, recording or ingestion acceptance has been performed. The platform is not yet a playable operational MVP.
