@echo off
setlocal
if "%~1"=="" goto usage
if "%~2"=="" goto usage
if not "%~3"=="" goto usage
where cl >nul 2>&1 || (echo MSVC compiler not found. Use a Developer Command Prompt. >&2 & exit /b 2)
where link >nul 2>&1 || (echo MSVC linker not found. >&2 & exit /b 2)
set "DEP=%~f1"
set "OUT=%~f2"
set "REV="
for /f %%i in ('git -C "%DEP%" rev-parse HEAD') do set "REV=%%i"
if not "%REV%"=="1774b5c1097e31c5baff9dd0d824f725acba75f5" (echo Unexpected demogobbler revision: %REV% >&2 & exit /b 2)
git -C "%DEP%" diff --quiet HEAD -- || (echo Demogobbler has tracked changes or cannot be read. >&2 & exit /b 2)
if not exist "%OUT%" mkdir "%OUT%" || exit /b 2
pushd "%OUT%" || exit /b 2
for %%f in (arena bitstream conversions bitwriter filereader hashtable parser parser_datatables parser_entity_state parser_netmessages parser_packetentities parser_stringtables parser_usercmd streams utils vector_array version_utils writer) do (
cl /nologo /c /O2 /DNDEBUG /std:c17 /I"%DEP%\include" "%DEP%\src\%%f.c" /Fo"%%f.obj" || goto build_failed
)
for %%f in (freddie freddie_props freddie_demosplicer) do (
cl /nologo /c /O2 /DNDEBUG /std:c++17 /EHsc /I"%DEP%\include" "%DEP%\src\%%f.cpp" /Fo"%%f.obj" || goto build_failed
)
cl /nologo /c /O2 /std:c17 /I"%DEP%\include" "%~dp0extractor.c" /Fo"extractor.obj" || goto build_failed
link /nologo /OUT:corleon-extractor.exe arena.obj bitstream.obj conversions.obj bitwriter.obj filereader.obj hashtable.obj parser.obj parser_datatables.obj parser_entity_state.obj parser_netmessages.obj parser_packetentities.obj parser_stringtables.obj parser_usercmd.obj streams.obj utils.obj vector_array.obj version_utils.obj writer.obj freddie.obj freddie_props.obj freddie_demosplicer.obj extractor.obj || goto build_failed
popd
exit /b 0

:build_failed
popd
exit /b 1

:usage
echo Usage: build-windows.cmd ^<demogobbler-directory^> ^<output-directory^> >&2
exit /b 2
