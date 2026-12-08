# CorleonMatch Agent

Separate Windows WPF application targeting .NET 10. Run from the repository root:

    dotnet run --project src/CorleonMatch.Agent/CorleonMatch.Agent.csproj

Initial checkpoint: compact empty window, no server control or authentication implemented. Next milestone: three-page login/status/tournament control, backend synchronization, dedicated server execution, warmup and official recording lifecycle, local result preservation. Keep independent of Web deployment and Aspire. Prioritize a playable tournament over advanced analytics. No Node, Python or Docker runtime on the Agent PC.
