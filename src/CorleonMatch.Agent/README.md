# CorleonMatch Agent

Separate Windows WPF application targeting .NET 10. Run from the repository root:

    dotnet run --project src/CorleonMatch.Agent/CorleonMatch.Agent.csproj

Development endpoint: CORLEONMATCH_API_URL is set in Properties/launchSettings.json.

Current checkpoint: themed login screen, reusable XAML resources, MVVM navigation and status/tournament placeholders. Sign in temporarily opens the Status preview without checking credentials or making network requests. Preview is not an authenticated session. The existing cookie/CSRF authentication client is retained but not invoked by the button. Restore actual authentication and enforce authorization before exposing match operations.

Next milestone: status/tournament UI, backend synchronization, dedicated server execution, warmup and official recording lifecycle, local result preservation. Keep independent of Web deployment and Aspire. No Node, Python or Docker runtime on the Agent PC.
