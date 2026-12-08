# Original research recovery

Recovered on 2026-12-08 from the home-PC lab. All nine Python scripts and both C sources are preserved unchanged.

Dependency: https://github.com/lipsanen/demogobbler.git at 1774b5c1097e31c5baff9dd0d824f725acba75f5. Local upstream diff is empty ignoring line endings and file modes.

Linux build: clone that revision into a separate directory named demogobbler, then run from the parent directory:

    cmake -S demogobbler -B dg-build -DCMAKE_BUILD_TYPE=Release -DDEMOGOBBLER_TEST=OFF -DDEMOGOBBLER_BENCH=OFF
    cmake --build dg-build --target demogobbler
    cc -std=c17 -I demogobbler/include -c extractor.c -o extractor.o
    c++ extractor.o dg-build/src/libdemogobbler.a -lm -o corleon-extractor
    cc -std=c17 -I demogobbler/include -c identity.c -o identity.o
    c++ identity.o dg-build/src/libdemogobbler.a -lm -o identity

Copy the two C sources into the build workspace first. Keep generated files outside Git. Python 3.8+ scripts expect fixture-specific filenames beside themselves; copy scripts to an external workspace before running. Start with extractor input.dem --output native-match.json and identity input.dem redirected to userinfo.tsv. Then decode-native-events.py, resolve-identities.py, reconstruct-rounds.py and reconstruct-damage.py. The combat variant uses combat-native.json and decode-combat-events.py; parse-server-log.py accepts input and output paths; reconcile-combat.py expects the combat outputs.

These are original experimental scripts, not a generic pipeline. Identity resolver includes fixture-specific ticks and IDs. Native exporter is not yet production-safe. Original demos, private telemetry, full logs, binaries and generated JSON remain outside Git. Fresh build and end-to-end rerun are pending.
