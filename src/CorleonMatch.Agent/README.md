# CorleonMatch Agent

Separate Windows WPF application targeting .NET 10. Run from the repository root:

    dotnet run --project src/CorleonMatch.Agent/CorleonMatch.Agent.csproj

Configure CORLEONMATCH_API_URL with the HTTPS backend address (HTTP allowed on loopback). Development launch settings supply the local endpoint.

Implemented foundations include cookie/CSRF authentication, DPAPI session storage, startup retry, installation/storage validation, linked local game identity, backend tournament synchronization, cached snapshots and capability-aware display. Preserve the distinction between stale cached configuration and current authorization.

Server controls remain disabled. DedicatedServerSession and SourceRcon are internal primitives pending backend-authorized coordinator integration; they do not implement a playable match lifecycle. Ambiguous ownership leaves a durable interlock requiring operator reconciliation. Raw server stdout/stderr is drained but not retained or displayed, to avoid leaking secrets through untrusted output.

See [implementation progress](../../docs/implementation-progress.md) and [distribution and acceptance](../../docs/agent-distribution-acceptance.md). Agent publishing is separate from Web deployment; no Node, Python or Docker runtime is needed on the Agent PC.
