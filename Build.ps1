<#
.code 18 development build. Builds Setup of the current, not yet published version into the builds folder.
Nothing is sent to GitHub: a version is published only when its changes are pushed.

    .\Build.ps1            build Setup
    .\Build.ps1 -Run       build, then start Setup (installs or updates this development version)
    .\Build.ps1 -Repair    build, then open Repair in the new Setup
    .\Build.ps1 -Ide       build the editor only and start it from the build folder (fast, nothing is installed)

Build.cmd does the same and can be opened with a double-click.
#>
param([switch]$Run, [switch]$Repair, [switch]$Ide)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

# Confidential files (secrets, licences, builds) are never committed: the hook in tools\git-hooks refuses them.
if ((git config core.hooksPath) -ne 'tools/git-hooks') { git config core.hooksPath tools/git-hooks }

$version = [regex]::Match((Get-Content Directory.Build.props -Raw), '<Version>([^<]+)</Version>').Groups[1].Value
Write-Host ".code 18 $version, development build" -ForegroundColor Cyan
& "$PSScriptRoot\tools\gen-translating.ps1"

if ($Ide) {
    dotnet build src\Code18.IDE\Code18.IDE.csproj -c Release -nologo -v q
    if ($LASTEXITCODE) { throw 'The build failed.' }
    Start-Process (Resolve-Path 'src\Code18.IDE\bin\Release\net8.0-windows\Code18.IDE.exe')
    return
}

dotnet publish src\Code18.Installer\Code18.Installer.csproj -c Release -nologo -v q
if ($LASTEXITCODE) { throw 'The build failed.' }

New-Item -ItemType Directory -Force builds | Out-Null
$setup = Join-Path $PSScriptRoot ("builds\Code18Setup-$version-dev-{0:yyyyMMdd-HHmm}.exe" -f (Get-Date))
Copy-Item dist\Code18Setup.exe $setup -Force
# Keep the five newest development builds.
Get-ChildItem builds -Filter 'Code18Setup-*-dev-*.exe' | Sort-Object LastWriteTime -Descending | Select-Object -Skip 5 | Remove-Item
Write-Host "Setup: $setup" -ForegroundColor Green

if ($Run) { Start-Process $setup }
elseif ($Repair) { Start-Process $setup -ArgumentList '/repair' }
