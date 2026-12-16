@echo off
setlocal
if "%~2"=="" exit /b 2
set "DEP=%~f1"
set "OUT=%~f2"
for /f %%i in ('git -C "%DEP%" rev-parse HEAD') do set "REV=%%i"
if not "%REV%"=="1774b5c1097e31c5baff9dd0d824f725acba75f5" exit /b 2
git -C "%DEP%" diff --quiet HEAD -- || exit /b 2
if not exist "%OUT%" mkdir "%OUT%"
pushd "%OUT%"
for %%f in (arena bitstream conversions bitwriter filereader hashtable parser parser_datatables parser_entity_state parser_netmessages parser_packetentities parser_stringtables parser_usercmd streams utils vector_array version_utils writer) do (
cl /nologo /c /O2 /DNDEBUG /std:c17 /I"%DEP%\include" "%DEP%\src\%%f.c" /Fo"%%f.obj" || exit /b 1
)
for %%f in (freddie freddie_props freddie_demosplicer) do (
cl /nologo /c /O2 /DNDEBUG /std:c++17 /EHsc /I"%DEP%\include" "%DEP%\src\%%f.cpp" /Fo"%%f.obj" || exit /b 1
)
cl /nologo /c /O2 /std:c17 /I"%DEP%\include" "%~dp0extractor.c" /Fo"extractor.obj" || exit /b 1
link /nologo /OUT:corleon-extractor.exe *.obj || exit /b 1
popd