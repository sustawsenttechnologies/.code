@echo off
rem .code 18 development build (see Build.ps1). Double-click to build Setup into the builds folder.
where pwsh >nul 2>nul || (echo PowerShell 7 is needed: https://aka.ms/powershell & pause & exit /b 1)
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1" %*
set code=%errorlevel%
if "%~1"=="" pause
exit /b %code%
