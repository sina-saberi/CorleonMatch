#!/bin/sh
set -eu
fail() {
    printf '%s\n' "$*" >&2
    exit 2
}

[ "$#" -eq 2 ] || fail "Usage: build.sh <demogobbler-directory> <output-directory>"
dep="$1"
out="$2"
src="$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)"
revision=$(git -C "$dep" rev-parse HEAD) || fail "Cannot read demogobbler revision"
[ "$revision" = 1774b5c1097e31c5baff9dd0d824f725acba75f5 ] || fail "Unexpected demogobbler revision: $revision"
git -C "$dep" diff --quiet HEAD -- || fail "Demogobbler has tracked changes"
cc=${CC:-gcc}
cxx=${CXX:-g++}
command -v "$cc" >/dev/null 2>&1 || fail "C compiler not found: $cc"
command -v "$cxx" >/dev/null 2>&1 || fail "C++ compiler not found: $cxx"
mkdir -p "$out/obj"
# Link only objects compiled by this invocation, not stale files.
set --
for f in arena bitstream conversions bitwriter filereader hashtable parser parser_datatables parser_entity_state parser_netmessages parser_packetentities parser_stringtables parser_usercmd streams utils vector_array version_utils writer; do
    "$cc" -std=gnu17 -O2 -DNDEBUG -I "$dep/include" -c "$dep/src/$f.c" -o "$out/obj/$f.o"
    set -- "$@" "$out/obj/$f.o"
done
for f in freddie freddie_props freddie_demosplicer; do
    "$cxx" -std=gnu++17 -O2 -DNDEBUG -I "$dep/include" -c "$dep/src/$f.cpp" -o "$out/obj/$f.o"
    set -- "$@" "$out/obj/$f.o"
done
"$cc" -std=gnu17 -O2 -Wall -Wextra -I "$dep/include" -c "$src/extractor.c" -o "$out/obj/extractor.o"
"$cxx" "$@" "$out/obj/extractor.o" -static-libgcc -static-libstdc++ -lm -o "$out/corleon-extractor${EXE_SUFFIX:-}"