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

## Combat analysis follow-up (2026-12-08)

    powershell -NoProfile -File research/match-telemetry/scripts/test-combat-analysis.ps1

Both combat test suites pass. Original fixture: 22 completed rounds, 55 eligible kills, 6736 effective enemy HP and 14 assists at configurable 40 HP threshold. Native legacy sources have been recovered and rebuilt on the work PC; the older offline-PC note above is superseded. Step 8 research is closed with documented assumptions; Step 9 economy investigation is underway. See the latest sections of the main research document for policy and unresolved production limitations.

## Economy fixture regression

    powershell -NoProfile -File research/match-telemetry/scripts/test-economy.ps1

Expected: 32 default prices, 35 buy boundaries, 17 paid, 18 zero-debit, total debit 26450. Bot-only filtered fixtures; source probes are experimental Windows x64 observations, not production components.

Low-money extension: powershell -NoProfile -File research/match-telemetry/scripts/test-economy-edge.ps1

Expected: 176 calls, 22150 total debit, five kill rewards, two round reward groups. Raw engine codes retained; fixture does not establish all rejection semantics or bomb/loss-streak rewards.

## Weapon usage fixture

Run in the existing gcc:13-bookworm container with repo mounted read-only: python3 /repo/research/match-telemetry/scripts/test-weapons.py. Expected 14 completed rounds, 471 firearm fire events, 131 unique matched hit shots, 135 enemy damage events, 35 kills, 12 headshot kills. Fixture-only static team map; no production integration. SourceTV omits live fire/hurt/impact/reload events in this capture.

## Utility fixture

Existing gcc:13-bookworm container with read-only repo mount: python3 /repo/research/match-telemetry/scripts/test-utility.py. Five completed rounds, five matched projectile lifecycles, HE reported damage 85 enemy / 54 friendly / 42 self. Live teammate and self flash, synthetic enemy flash and ambiguous attribution tests. Raw observer and partial demo retained for future analysis.

## Movement research

Run test-movement.py in the existing gcc:13-bookworm container with read-only repo mount. analyze-movement.py accepts native JSON and decoded event JSON paths, currently uses the four-bot weapon fixture identity map. Output contains provisional movement totals, heatmap cells, death position coverage and bomb plant coordinates. Map rotation remains uncalibrated; do not publish overlay as verified.

## Unified contract prototype

Mount repository read-only at /repo and external native-research workspace at /work in gcc:13-bookworm. Run python3 /repo/research/match-telemetry/scripts/build-contract.py /work /work/movement/contract.json, then python3 /repo/research/match-telemetry/scripts/test-contract.py /work. Fixture-only output 0.1.0; preserves nulls and source hashes, separate clocks and quality indicators. No production ingestion.

## Extraction reliability

Run python3 /repo/research/match-telemetry/scripts/test-extraction-reliability.py /work in gcc:13-bookworm with repo mounted read-only and external workspace writable. Seven real inputs plus five malformed copies; report in /work/reliability/report.json. Clean status requires independent header validation and native diagnostics; partial data must never be treated as clean.
