@echo off
rem ===========================================================================
rem  .code 18 Build Tools - command line for building .code 18 projects
rem
rem  Sets up this window: dotcode and every installed language on PATH, with the
rem  variables each one needs, and the MSVC C++ tools when they are installed.
rem
rem  From a script:   call "%ProgramFiles%\.code 18 Build Tools\dotcodevars.cmd"
rem  Then:            dotcode build <project folder>
rem ===========================================================================
set "DOTCODE_BUILDTOOLS=%~dp0"
set "DOTCODE_BUILDTOOLS=%DOTCODE_BUILDTOOLS:~0,-1%"
if not exist "%DOTCODE_BUILDTOOLS%\bin\dotcode.exe" (
    echo [ERROR] "%DOTCODE_BUILDTOOLS%\bin\dotcode.exe" is missing. Install .code 18 Build Tools again in .code 18 Setup.
    exit /b 1
)
for /f "usebackq delims=" %%v in (`"%DOTCODE_BUILDTOOLS%\bin\dotcode.exe" env --vcvars`) do if exist "%%~v" call "%%~v" >nul 2>&1
for /f "usebackq delims=" %%l in (`"%DOTCODE_BUILDTOOLS%\bin\dotcode.exe" env --cmd`) do set "%%l"
if /i not "%~1"=="/prompt" exit /b 0

title .code 18 Build Tools
"%DOTCODE_BUILDTOOLS%\bin\dotcode.exe" env --banner
if /i "%CD%"=="%SystemRoot%\System32" cd /d "%USERPROFILE%"
if /i "%CD%"=="%DOTCODE_BUILDTOOLS%" cd /d "%USERPROFILE%"
exit /b 0
