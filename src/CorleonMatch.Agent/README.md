# CorleonMatch Agent

Separate Windows WPF application targeting .NET 10. Run from the repository root:

    dotnet run --project src/CorleonMatch.Agent/CorleonMatch.Agent.csproj

Configure CORLEONMATCH_API_URL with the HTTPS backend address (HTTP allowed on loopback). Development launch settings supply the local endpoint. The self-contained portable release accepts a deployment endpoint during publishing or asks for the server address on first launch.

Implemented foundations include cookie/CSRF authentication, DPAPI session storage, startup retry, installation/storage validation, linked local game identity, backend tournament synchronization, cached snapshots and capability-aware display. Preserve the distinction between stale cached configuration and current authorization.

Server controls are connected to backend run authorization, owned-server RCON operations and the Corleon SourceMod plugin. See [operations and acceptance](../../README.md) for startup, human/bot admission, recording, safe termination and recovery.

See [distribution and acceptance](../../README.md) for portable publishing, administrator release upload and consent-based updates. Agent publishing is separate from Web deployment; no .NET, Node, Python or Docker installation is needed for the portable Agent.
