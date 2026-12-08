#!/bin/sh
set -eu
test "$(git -C demogobbler rev-parse HEAD)" = 1774b5c1097e31c5baff9dd0d824f725acba75f5
mkdir -p obj
for f in arena bitstream conversions bitwriter filereader hashtable parser parser_datatables parser_entity_state parser_netmessages parser_packetentities parser_stringtables parser_usercmd streams utils vector_array version_utils writer; do
    gcc -std=gnu17 -O3 -DNDEBUG -I demogobbler/include -c demogobbler/src/$f.c -o obj/$f.o
done
for f in freddie freddie_props freddie_demosplicer; do
    g++ -std=gnu++17 -O3 -DNDEBUG -I demogobbler/include -c demogobbler/src/$f.cpp -o obj/$f.o
done
ar rcs obj/libdemogobbler.a $(find obj -name '*.o' ! -name extractor.o ! -name identity.o | sort)
gcc -std=gnu17 -I demogobbler/include -c extractor.c -o obj/extractor.o
g++ obj/extractor.o obj/libdemogobbler.a -lm -o corleon-extractor
gcc -std=gnu17 -I demogobbler/include -c identity.c -o obj/identity.o
g++ obj/identity.o obj/libdemogobbler.a -lm -o identity
