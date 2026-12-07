@echo off
rem ===========================================================================
rem  .code 18 development build
rem
rem  Build.cmd            menu
rem  Build.cmd setup      build Setup into the builds folder
rem  Build.cmd run        build Setup, then start it
rem  Build.cmd repair     build Setup, then open Repair
rem  Build.cmd ide        build the editor only and start it (nothing installed)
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
if not exist builds mkdir builds

set "ACTION=%~1"
set "INTERACTIVE="
if "%ACTION%"=="" set "INTERACTIVE=1"

call :header
if defined INTERACTIVE call :menu
if /i "%ACTION%"=="quit" goto :end

set "STEPS=4"
if /i "%ACTION%"=="ide" set "STEPS=3"
set "STEP=0"
set "T0=%time%"

call :step "Checking the tools"
where dotnet >nul 2>nul || (call :fail "The .NET 8 SDK is not installed: https://dotnet.microsoft.com/download/dotnet/8.0" & goto :end)
set "PWSH="
where pwsh >nul 2>nul && set "PWSH=1"
where git >nul 2>nul && git config core.hooksPath tools/git-hooks >nul 2>nul
call :done "dotnet ok, commit guard on"

call :step "Updating the language table (TRANSLATING.md)"
if defined PWSH (
    pwsh -NoProfile -ExecutionPolicy Bypass -File tools\gen-translating.ps1 >>"%LOG%" 2>&1 && call :done "" || call :done "skipped, see the log"
) else (
    call :done "skipped, PowerShell 7 is not installed"
)

if /i "%ACTION%"=="ide" goto :ide

call :step "Building Setup (editor, compiler, runtime and installer)"
dotnet publish src\Code18.Installer\Code18.Installer.csproj -c Release -nologo -v q >"%LOG%" 2>&1
if errorlevel 1 (call :fail "The build failed." & call :tail & goto :end)
call :done ""

call :step "Saving the build"
for /f %%t in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd-HHmm"') do set "STAMP=%%t"
set "OUT=%~dp0builds\Code18Setup-%VERSION%-dev-%STAMP%.exe"
copy /y "dist\Code18Setup.exe" "%OUT%" >nul || (call :fail "dist\Code18Setup.exe was not written." & goto :end)
for /f "skip=5 delims=" %%f in ('dir /b /o-d "builds\Code18Setup-*-dev-*.exe" 2^>nul') do del /q "builds\%%f"
call :done "five newest builds kept"
call :finish
echo   Setup  %B%builds\Code18Setup-%VERSION%-dev-%STAMP%.exe%R%
echo.
if /i "%ACTION%"=="run" (echo   Starting Setup... & start "" "%OUT%")
if /i "%ACTION%"=="repair" (echo   Opening Repair... & start "" "%OUT%" /repair)
goto :end

:ide
call :step "Building the editor"
dotnet build src\Code18.IDE\Code18.IDE.csproj -c Release -nologo -v q >"%LOG%" 2>&1
if errorlevel 1 (call :fail "The build failed." & call :tail & goto :end)
call :done ""
call :finish
echo   Starting .code 18 %VERSION% from the build folder...
start "" "src\Code18.IDE\bin\Release\net8.0-windows\Code18.IDE.exe"
goto :end

rem ---------------------------------------------------------------------------
:header
echo.
echo   %HEAD%%B%.code 18%R%  development build
echo   %DIM%-----------------------------------------------------------%R%
echo   Version   %B%%VERSION%%R%  %DIM%(not published)%R%
echo   Folder    %~dp0
echo   %DIM%-----------------------------------------------------------%R%
echo.
exit /b

:menu
echo   1  Build Setup
echo   2  Build Setup and run it
echo   3  Build Setup and open Repair
echo   4  Build the editor and start it
echo   Q  Quit
echo.
choice /c 1234Q /n /m "  Choose: "
if errorlevel 5 (set "ACTION=quit" & exit /b)
if errorlevel 4 (set "ACTION=ide" & goto :menu_done)
if errorlevel 3 (set "ACTION=repair" & goto :menu_done)
if errorlevel 2 (set "ACTION=run" & goto :menu_done)
set "ACTION=setup"
:menu_done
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
