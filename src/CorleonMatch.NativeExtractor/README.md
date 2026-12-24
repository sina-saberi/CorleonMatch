# CorleonMatch.NativeExtractor

Native command-line extractor for Counter-Strike: Source SourceTV demo files.
It converts supported demos into JSON evidence for the backend statistics pipeline.
It does not calculate player or tournament statistics.

## Files

- `extractor.c`: demo validation, parser callbacks and JSON serialization.
- `build.sh`: Linux/WSL build.
- `build-windows.cmd`: native Windows build.
- `test-regression.py`: regression tests using external demo fixtures.

## Build

Both build scripts require a clean tracked checkout of demogobbler at revision
`1774b5c1097e31c5baff9dd0d824f725acba75f5`.

Linux/WSL requires Git, GCC and G++:

```sh
sh build.sh /path/to/demogobbler /path/to/output
```

Windows requires Git, MSVC C/C++ tools and the Windows SDK.
Run from an x64 Developer Command Prompt:

```cmd
build-windows.cmd C:\path\to\demogobbler C:\path\to\output
```

## Usage

```sh
corleon-extractor --version
corleon-extractor input.dem --output match.json
```

Use the executable path if it is not on PATH. On Windows the executable
is named corleon-extractor.exe. The output file must not already exist.

The JSON contains versioned records, including game events, identity snapshots,
entity updates and raw network evidence, plus capture integrity and diagnostics.
Complete indicates successful extraction, not proof that every gameplay metric
can be reconstructed.

Exit codes: 0 for successful extraction, 1 for partial extraction or output
failure, and 2 for invalid arguments, rejected input or output-open failure.

## Verification

```sh
python test-regression.py /path/to/corleon-extractor /path/to/demo-fixtures
```

The regression script lists the required fixture paths. Linux/WSL builds,
three baseline comparisons, UTF-8 encoding and malformed-input checks were
verified during refactoring. The full original fixture collection was not
available. Native Windows compilation remains unverified because the local
MSVC installation lacks required development files.
