@echo off
REM ============================================================
REM  find-unity.bat - pick the Unity editor for a sample project.
REM
REM  Usage (from another .bat):
REM    call "<repo>\installer\common\find-unity.bat" "<projectPath>"
REM    if errorlevel 1 exit /b 1
REM
REM  Sets UNITY_VERSION (from the project's
REM  ProjectSettings\ProjectVersion.txt) and UNITY_PATH:
REM    1. UNITY_PATH already set: kept as is.
REM    2. That exact version installed in the Unity Hub folder.
REM    3. Else the newest installed editor of the same line
REM       (e.g. any 6000.4.x for 6000.4.0f1), with a note. Unity
REM       then rewrites ProjectVersion.txt and the package lock
REM       in the project: do not commit those changes.
REM  Exits 1 when no editor is found.
REM
REM  Hub folder: UNITY_HUB_EDITORS if set, else
REM  %ProgramFiles%\Unity\Hub\Editor.
REM ============================================================
setlocal
set "PROJ=%~1"
set "HUB=%UNITY_HUB_EDITORS%"
if "%HUB%"=="" set "HUB=%ProgramFiles%\Unity\Hub\Editor"

set "VER="
for /f "tokens=2" %%v in ('findstr /b /c:"m_EditorVersion:" "%PROJ%\ProjectSettings\ProjectVersion.txt" 2^>nul') do set "VER=%%v"
if "%VER%"=="" (
    echo ERROR: no m_EditorVersion in "%PROJ%\ProjectSettings\ProjectVersion.txt".
    exit /b 1
)

if not "%UNITY_PATH%"=="" goto :done_path

if exist "%HUB%\%VER%\Editor\Unity.exe" (
    set "UNITY_PATH=%HUB%\%VER%\Editor\Unity.exe"
    goto :done_path
)

REM Same line: 6000.4.0f1 -> 6000.4.*; take the highest patch number.
for /f "tokens=1,2 delims=." %%a in ("%VER%") do set "LINE=%%a.%%b"
set "BEST=-1"
set "FOUND="
for /d %%d in ("%HUB%\%LINE%.*") do if exist "%%d\Editor\Unity.exe" call :consider "%%~nxd"
if "%FOUND%"=="" (
    echo ERROR: Unity %VER% not found in "%HUB%", nor any other %LINE%.x.
    echo Install it with Unity Hub, or set UNITY_PATH to an Editor\Unity.exe.
    exit /b 1
)
echo NOTE: Unity %VER% is not installed; using %FOUND% from the same %LINE% line.
echo       Unity will update ProjectVersion.txt and packages-lock.json; do not commit those.
set "UNITY_PATH=%HUB%\%FOUND%\Editor\Unity.exe"

:done_path
endlocal & set "UNITY_PATH=%UNITY_PATH%" & set "UNITY_VERSION=%VER%"
exit /b 0

REM %1 = an editor folder name such as 6000.4.12f1. Keeps the one with the
REM highest patch number (the number before the f/b/a/p letter).
:consider
set "CAND=%~1"
set "PT="
set "PN="
for /f "tokens=3 delims=." %%p in ("%CAND%") do set "PT=%%p"
if "%PT%"=="" goto :eof
for /f "delims=abfpx-" %%n in ("%PT%") do set "PN=%%n"
if "%PN%"=="" goto :eof
if %PN% GTR %BEST% (
    set "BEST=%PN%"
    set "FOUND=%CAND%"
)
goto :eof
