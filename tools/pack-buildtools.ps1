# Builds the .code 18 Build Tools package: code18-buildtools-<version>.zip
#
#   bin\dotcode.exe ...      the .code 18 compiler, self-contained (no .NET needed on the computer)
#   dotcodevars.cmd / .ps1    prepare a command line with every installed language
#   buildtools.json       product and version
#   LICENSE.txt ...       legal files
#
# Setup installs it into Program Files from GitHub Packages (ghcr.io/<owner>/code18-buildtools); the release
# workflow publishes it there. Build.cmd puts it next to the development build of Setup, which installs it from there.
#
#   tools\pack-buildtools.ps1 [-OutDir <folder>]
param(
    [string] $OutDir = '',
    [string] $Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutDir) { $OutDir = Join-Path $root 'artifacts' }
$OutDir = [IO.Path]::GetFullPath((Join-Path $root $OutDir))

$version = ([xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version |
    Where-Object { $_ } | Select-Object -First 1
$stage = Join-Path $root 'artifacts\buildtools'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

dotnet publish (Join-Path $root 'src\Code18.Cli\Code18.Cli.csproj') -c $Configuration -r win-x64 --self-contained true `
    -p:PublishReadyToRun=true --nologo -v q -o (Join-Path $stage 'bin')
if ($LASTEXITCODE -ne 0) { throw "dotnet publish of dotcode failed ($LASTEXITCODE)." }
Get-ChildItem -LiteralPath $stage -Recurse -Filter *.pdb | Remove-Item -Force

foreach ($file in 'buildtools\dotcodevars.cmd', 'buildtools\dotcodevars.ps1', 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt', 'PRIVACY.txt') {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination $stage
}
Remove-Item -LiteralPath (Join-Path $stage 'bin\LICENSE.txt'), (Join-Path $stage 'bin\THIRD-PARTY-NOTICES.txt'), (Join-Path $stage 'bin\PRIVACY.txt') -ErrorAction SilentlyContinue
[IO.File]::WriteAllText((Join-Path $stage 'buildtools.json'),
    "{`r`n  `"product`": `".code 18 Build Tools`",`r`n  `"version`": `"$version`"`r`n}`r`n")

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$zip = Join-Path $OutDir "code18-buildtools-$version.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$zip
