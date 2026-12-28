@echo off
rem ===========================================================================
rem  .code 18 development build
rem
rem  Build.cmd          everything from the current files, in one go:
rem                       closes .code 18, builds the editor and Setup and the
rem                       .code 18 Build Tools package (dotcode), and makes the
rem                       extensions the source "dev" of the Extensions window.
rem                       Then:
rem                       - .code 18 is installed: the new editor and Setup go
rem                         over it (same folder), installed Build Tools get
rem                         this build (Windows asks for administrator rights)
rem                         and the editor starts again;
rem                       - .code 18 is not installed: the new Setup opens and
rem                         you go through it and choose what to install.
rem  Build.cmd setup    the same build without opening Setup
rem                       (Setup and the Build Tools package in the builds folder)
rem
rem  Nothing is published: a version reaches GitHub only when it is pushed.
rem ===========================================================================
setlocal EnableExtensions EnableDelayedExpansion
cd /d "%~dp0"
title .code 18 - development build

for /f %%a in ('echo prompt $E ^| cmd') do set "E=%%a"
set "DIM=%E%[90m" & set "HEAD=%E%[96m" & set "OK=%E%[92m" & set "BAD=%E%[91m" & set "B=%E%[1m" & set "R=%E%[0m"

set "VERSION=?"
for /f "tokens=3 delims=<>" %%v in ('findstr /c:"<Version>" Directory.Build.props') do set "VERSION=%%v"
set "LOG=%~dp0builds\build.log"
set "MSGFILE=%TEMP%\code18-build-message.txt"
if not exist builds mkdir builds

set "INSTALL=1"
if /i "%~1"=="setup" set "INSTALL="
if /i "%~1"=="build" set "INSTALL="
set "INTERACTIVE="
if "%~1"=="" set "INTERACTIVE=1"

rem An installed editor is updated with the new build; without one the new Setup opens.
set "UPDATE="
set "INSTALLED="
if defined INSTALL (
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\dev-install.ps1 -Detect >"%MSGFILE%" 2>nul && set "UPDATE=1"
    if defined UPDATE (call :message & set "INSTALLED=!MSG!")
)

call :header
set "STEPS=6"
if defined INSTALL set "STEPS=8"
if defined UPDATE set "STEPS=10"
set "STEP=0"
set "T0=%time%"

call :step "Checking the tools"
where dotnet >nul 2>nul || (call :fail "The .NET 8 SDK is not installed: https://dotnet.microsoft.com/download/dotnet/8.0" & goto :end)
where git >nul 2>nul && git config core.hooksPath tools/git-hooks >nul 2>nul
call :done "dotnet ok, commit guard on"

if defined INSTALL (
    call :step "Closing .code 18 (save open files when asked)"
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\dev-install.ps1 -Close >"%MSGFILE%" 2>&1
    if errorlevel 1 (call :message & call :fail "Close .code 18 and run Build.cmd again: !MSG!" & goto :end)
    call :message
    call :done "!MSG!"
)

call :step "Updating the language table (TRANSLATING.md)"
where pwsh >nul 2>nul
if errorlevel 1 (
    call :done "skipped, PowerShell 7 is not installed"
) else (
    pwsh -NoProfile -ExecutionPolicy Bypass -File tools\gen-translating.ps1 >"%LOG%" 2>&1 && call :done "" || call :done "skipped, see the log"
)

call :step "Building the editor and Setup"
dotnet publish src\Code18.Installer\Code18.Installer.csproj -c Release -nologo -v q >>"%LOG%" 2>&1
if errorlevel 1 (call :fail "The build failed." & call :tail & goto :end)
call :done ""

call :step "Packing .code 18 Build Tools (dotcode, not installed)"
powershell -NoProfile -ExecutionPolicy Bypass -File tools\pack-buildtools.ps1 -OutDir builds >>"%LOG%" 2>&1
if errorlevel 1 (call :fail "The Build Tools package failed." & call :tail & goto :end)
for /f "delims=" %%f in ('dir /b "builds\code18-buildtools-*.zip" 2^>nul ^| findstr /v /i /c:"code18-buildtools-%VERSION%.zip"') do del /q "builds\%%f"
call :done ""

rem The extensions of this repository, listed in the Extensions window before a release.
call :step "Packing the extensions (source dev, not installed)"
powershell -NoProfile -ExecutionPolicy Bypass -File tools\pack-extensions.ps1 -Source builds\extensions >>"%LOG%" 2>&1
if errorlevel 1 (call :fail "Packing the extensions failed." & call :tail & goto :end)
powershell -NoProfile -ExecutionPolicy Bypass -File tools\dev-install.ps1 -Extensions builds\extensions -Dotcode artifacts\buildtools\bin\dotcode.exe >"%MSGFILE%" 2>&1
if errorlevel 1 (call :message & call :done "skipped: !MSG!") else (call :message & call :done "!MSG!")

call :step "Saving the build (older builds removed)"
for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd-HHmm"') do set "STAMP=%%t"
set "OUT=%~dp0builds\Code18Setup-%VERSION%-dev-%STAMP%.exe"
copy /y "dist\Code18Setup.exe" "%OUT%" >nul || (call :fail "dist\Code18Setup.exe was not written." & goto :end)
for /f "skip=1 delims=" %%f in ('dir /b /o-d "builds\Code18Setup-*.exe" 2^>nul') do del /q "builds\%%f"
call :done ""

rem .code 18 is installed: the new editor and Setup go over it (no languages or tools), installed Build Tools get this
rem build (Windows asks for administrator rights) and the editor starts again. Not installed: Setup opens as it does for a user, nothing is installed until you go through it.
if defined UPDATE (
    call :step "Updating the installed .code 18 (editor and Setup)"
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\dev-install.ps1 -Install "%OUT%" >"%MSGFILE%" 2>&1
    if errorlevel 1 (call :message & call :fail "Updating failed: !MSG!" & type "%MSGFILE%" & goto :end)
    call :message
    call :done "!MSG!"

    call :step "Updating the installed Build Tools to this build"
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\dev-install.ps1 -BuildTools "builds\code18-buildtools-%VERSION%.zip" -Dotcode artifacts\buildtools\bin\dotcode.exe >"%MSGFILE%" 2>&1
    if errorlevel 1 (call :message & call :done "skipped: !MSG!") else (call :message & call :done "!MSG!")

    call :step "Starting the editor"
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\dev-install.ps1 -Start >nul 2>&1 && call :done "" || call :done "not started"
)
if defined INSTALL if not defined UPDATE (
    call :step "Opening Setup (finish it and choose what to install)"
    start "" "%OUT%" && call :done "" || call :done "not opened, start it from the builds folder"
)

call :finish
echo   Setup        %B%builds\Code18Setup-%VERSION%-dev-%STAMP%.exe%R%
echo   Build Tools  builds\code18-buildtools-%VERSION%.zip %DIM%(install from Languages and tools)%R%
echo   Extensions   builds\extensions %DIM%(source "dev": menu Extensions in the editor)%R%
if defined UPDATE echo   Updated      the installed editor and Setup to %VERSION%
if defined INSTALL if not defined UPDATE echo   Opened       Setup %VERSION% %DIM%(nothing is installed until you finish it)%R%
echo.
goto :end

rem ---------------------------------------------------------------------------
:header
echo.
echo   %HEAD%%B%.code 18%R%  development build
echo   %DIM%-----------------------------------------------------------%R%
echo   Version   %B%%VERSION%%R%  %DIM%(not published)%R%
echo   Folder    %~dp0
if defined INSTALLED echo   Installed %B%.code 18 !INSTALLED!%R%  %DIM%(updated with this build)%R%
echo   %DIM%-----------------------------------------------------------%R%
echo.
exit /b

:step
set /a STEP+=1
set "S=%time%"
set "LINE=%~1 ............................................................"
<nul set /p "=%R%  %DIM%[%STEP%/%STEPS%]%R% !LINE:~0,58! "
exit /b

:done
call :elapsed "%S%" SECS
if "%~1"=="" (echo %OK%done%R% %DIM%^(!SECS! s^)%R%) else (echo %OK%done%R% %DIM%^(%~1, !SECS! s^)%R%)
exit /b

:message
set "MSG="
if exist "%MSGFILE%" set /p MSG=<"%MSGFILE%"
exit /b

:fail
echo %BAD%failed%R%
echo.
echo   %BAD%%~1%R%
exit /b

:tail
echo   %DIM%Last lines of builds\build.log:%R%
powershell -NoProfile -Command "Get-Content -LiteralPath '%LOG%' -Tail 15 | ForEach-Object { '    ' + $_ }"
exit /b

:finish
call :elapsed "%T0%" TOTAL
echo.
echo   %OK%%B%Finished%R% in !TOTAL! s.
echo.
exit /b

rem Seconds since a %time% value (works across midnight).
:elapsed
set "A=%~1"
set "Z=%time%"
set "A=%A: =0%"
set "Z=%Z: =0%"
set /a "a=(1%A:~0,2%-100)*3600+(1%A:~3,2%-100)*60+(1%A:~6,2%-100)" 2>nul
set /a "z=(1%Z:~0,2%-100)*3600+(1%Z:~3,2%-100)*60+(1%Z:~6,2%-100)" 2>nul
set /a "d=z-a"
if !d! lss 0 set /a "d+=86400"
set "%~2=!d!"
exit /b

:end
if defined INTERACTIVE (echo. & echo   Press any key to close. & pause >nul)
endlocal
