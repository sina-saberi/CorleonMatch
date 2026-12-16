#!/bin/sh
set -eu
dep="$1"
out="$2"
src="$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)"
test "$(git -C "$dep" rev-parse HEAD)" = 1774b5c1097e31c5baff9dd0d824f725acba75f5
test -z "$(git -C "$dep" status --porcelain --untracked-files=no)"
mkdir -p "$out/obj"
cc=${CC:-gcc}
cxx=${CXX:-g++}
for f in arena bitstream conversions bitwriter filereader hashtable parser parser_datatables parser_entity_state parser_netmessages parser_packetentities parser_stringtables parser_usercmd streams utils vector_array version_utils writer; do
    "$cc" -std=gnu17 -O2 -DNDEBUG -I "$dep/include" -c "$dep/src/$f.c" -o "$out/obj/$f.o"
done
for f in freddie freddie_props freddie_demosplicer; do
    "$cxx" -std=gnu++17 -O2 -DNDEBUG -I "$dep/include" -c "$dep/src/$f.cpp" -o "$out/obj/$f.o"
done
"$cc" -std=gnu17 -O2 -Wall -Wextra -I "$dep/include" -c "$src/extractor.c" -o "$out/obj/extractor.o"
"$cxx" "$out"/obj/*.o -static-libgcc -static-libstdc++ -lm -o "$out/corleon-extractor${EXE_SUFFIX:-}"