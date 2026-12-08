# Original bot combat regression fixture

Partial SourceTV snapshot from the original December 8 bot-only test. Contains four bots and SourceTV; no human connections were present in the server log. The demo has an unfinished header and no stop marker. Decoder EOF error is expected.

The native log was filtered to attack, kill and trigger lines, excluding configuration and connection records. Original line numbers are not retained. Original decoded events and reconciliation report are reference outputs, not production metrics.

Expected: 314 attacks, 309 enemy, 2 friendly, 3 self; 55 demo kills and 56 log kills, 55 matching prefix; 22 matching normal round results. See the legacy README for rebuilding the native extractor. Reproduce in a separate workspace to avoid overwriting tracked fixtures.

The human-controlled fixture and its identity data are not included because they contain private player information. Generate a new controlled human fixture if needed.
