# Match telemetry research

Research only, excluded from production runtime. See ../../docs/match-telemetry-research.md for architecture and earlier experiments.

## Reproduce the controlled fixture

Run from the repository root using Windows PowerShell 5.1 or PowerShell 7 (the latter is portable; tested here on Windows):

    powershell -NoProfile -File research/match-telemetry/scripts/test-fixture.ps1

Expected: 19 hits, 575 raw HP, 472 effective HP, 103 overkill, 3/3 ordered kills and three armor discrepancies.

The fixture contains only selected native bot combat/round lines and eight extracted SourceTV events. Original server line numbers are not retained in the filtered fixture. It contains no human player identifiers, connection addresses or credentials. The original binary demo and full log remain local; no executable or third-party code is vendored.

## Analyze a new recording

Obtain Demoscope 1.0.0 from https://github.com/programmer1o1/demoscope/releases/tag/v1.0.0 for your OS. Run its --check and --html commands against a local demo, then:

    ./research/match-telemetry/scripts/extract-demo-events.ps1 -HtmlPath <local-html> -OutputPath <local-json>
    ./research/match-telemetry/scripts/validate-damage.ps1 -LogPath <local-log> -OutputPath <local-json>

Keep inputs and outputs outside Git. HTML is treated as text, never executed by the extraction script.

## Capture notes

Use a normal dedicated server console, not redirected stdin/stdout on this Windows build. Configure a loopback-only test server with SourceTV, log on, mp_logdetail 3 and sv_logflush 1. Set a temporary RCON password locally, never in tracked config. The tested RCON helper is in scripts/rcon.js; it reads CORLEON_RCON_PASSWORD from the environment, accepts a command argument and defaults to loopback port 27125. Node is research-only, not an Agent dependency. Clear the variable after use. Stop the recording with tv_stoprecord, then quit, and verify both artifacts closed normally. SourceTV delay can create unmatched tail events; drain/validate capture boundaries before claiming completeness.

## Limitations

This is a research prototype, not a production extractor. Initial HP is assumed to be 100 for an observed active round; missing spawn, reconnect, health change or attack records can invalidate this assumption. Round starts alone do not prove official eligibility. Armor loss is only a difference between consecutive observations, not necessarily exact per-hit loss. The ordered kill comparison is fixture-specific. Friendly fire, assists, ADR denominator, log rotation, full/delta entity health and capture alignment remain open. No production dependencies are introduced.

Earlier Demogobbler C and Python scripts are still on the offline home PC; import and review them here when available rather than pretending they have been recovered.
