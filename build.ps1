<#
.SYNOPSIS
  Builds the complete .code 18 distribution: IDE, Redistributable runtime, c18c compiler CLI and the
  Office-style installer (dist\Code18Setup.exe, a single file with the whole payload embedded).

.PARAMETER SelfContained
  Bundle the .NET 8 runtime into every executable (no .NET install needed on the target, ~3x larger).
  Default: framework-dependent — the target needs the .NET 8 Desktop Runtime (Windows asks to download it).

.EXAMPLE
  ./build.ps1                    # framework-dependent release build
  ./build.ps1 -SelfContained     # standalone build
  dist\Code18Setup.exe /redist   # install only the Redistributable, immediately
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$RuntimeId = 'win-x64',
    [switch]$SelfContained,
    [switch]$RegenerateIcons
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$stage = Join-Path $artifacts 'stage'
$payloadZip = Join-Path $artifacts 'payload.zip'
$dist = Join-Path $root 'dist'
$sc = if ($SelfContained) { 'true' } else { 'false' }
$sw = [Diagnostics.Stopwatch]::StartNew()

function Step([string]$text) { Write-Host "`n==> $text" -ForegroundColor Cyan }
function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args -join ' ') failed with exit code $LASTEXITCODE" }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET 8 SDK not found (winget install Microsoft.DotNet.SDK.8).' }

# ------------------------------------------------------------------ prerequisites
Step 'Icons (.ico generated from vector artwork)'
$icons = Join-Path $root 'assets\icons'
if ($RegenerateIcons -or -not (Test-Path (Join-Path $icons 'vision.ico'))) {
    Invoke-Dotnet run --project (Join-Path $root 'tools\Code18.IconGen') -c Release -- $icons
} else { Write-Host '    assets\icons up to date (use -RegenerateIcons to rebuild)' }

Step 'Monaco editor (offline copy)'
if (-not (Test-Path (Join-Path $root 'src\Code18.IDE\wwwroot\monaco\vs\loader.js'))) {
    & (Join-Path $root 'tools\fetch-monaco.ps1')
} else { Write-Host '    wwwroot\monaco present' }

Step 'THIRD-PARTY-NOTICES.txt'
Invoke-Dotnet restore (Join-Path $root 'Code18.sln') --nologo -v q
& (Join-Path $root 'tools\gen-notices.ps1')

# ------------------------------------------------------------------ publish payload
Step "Publishing payload ($Configuration, $RuntimeId, self-contained: $sc)"
Remove-Item $stage, $payloadZip -Recurse -Force -ErrorAction SilentlyContinue
# Update source (Setup checks its latest release): the GitHub repository of this project.
if (-not $env:GITHUB_REPOSITORY -and (Get-Command git -ErrorAction SilentlyContinue)) {
    $origin = git -C $root remote get-url origin 2>$null
    if ($origin -match 'github\.com[:/]([^/]+/[^/]+?)(\.git)?/?$') { $env:GITHUB_REPOSITORY = $Matches[1] }
}
Write-Host "    update source: $(if ($env:GITHUB_REPOSITORY) { "github.com/$env:GITHUB_REPOSITORY" } else { 'none (no GitHub remote)' })"

$common = @('-c', $Configuration, '-r', $RuntimeId, '--self-contained', $sc, '-p:PublishReadyToRun=true', '--nologo', '-v', 'q')
Invoke-Dotnet publish (Join-Path $root 'src\Code18.IDE\Code18.IDE.csproj') @common -o (Join-Path $stage 'IDE')
Invoke-Dotnet publish (Join-Path $root 'src\Code18.Cli\Code18.Cli.csproj') @common -o (Join-Path $stage 'IDE')
Invoke-Dotnet publish (Join-Path $root 'src\Code18.Runtime\Code18.Runtime.csproj') @common -o (Join-Path $stage 'Runtime')
# Collate and .vision: installed only with a Professional licence (see InstallerEngine.SyncProApps).
Invoke-Dotnet publish (Join-Path $root 'src\Collate\Collate.csproj') @common -o (Join-Path $stage 'Collate')
Invoke-Dotnet publish (Join-Path $root 'src\Vision\Vision.csproj') @common -o (Join-Path $stage 'Vision')

# Debug symbols are not shipped.
Get-ChildItem $stage -Recurse -Filter *.pdb | Remove-Item -Force

if ($SelfContained) {
    # The bundled .NET runtime brings its own third-party notices.
    $dotnetDir = Split-Path (Get-Command dotnet).Source
    $dotnetNotices = Join-Path $dotnetDir 'ThirdPartyNotices.txt'
    if (Test-Path $dotnetNotices) {
        foreach ($d in 'IDE', 'Runtime') { Copy-Item $dotnetNotices (Join-Path $stage "$d\DOTNET-THIRD-PARTY-NOTICES.txt") }
    }
}

$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
@{ version = "$version"; selfContained = [bool]$SelfContained } | ConvertTo-Json | Set-Content (Join-Path $stage 'payload.json') -Encoding utf8

Step 'Packing payload.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $payloadZip, [IO.Compression.CompressionLevel]::SmallestSize, $false)
Write-Host ("    {0:N1} MB staged -> {1:N1} MB compressed" -f `
    ((Get-ChildItem $stage -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), ((Get-Item $payloadZip).Length / 1MB))

# ------------------------------------------------------------------ installer
Step 'Publishing Code18Setup.exe (single file, payload embedded)'
$setupOut = Join-Path $artifacts 'setup'
Remove-Item $setupOut -Recurse -Force -ErrorAction SilentlyContinue
$setupArgs = @('-c', $Configuration, '-r', $RuntimeId, '--self-contained', $sc, '--nologo', '-v', 'q',
    '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', "-p:Code18PayloadZip=$payloadZip", '-o', $setupOut)
if ($SelfContained) { $setupArgs += '-p:EnableCompressionInSingleFile=true' }
Invoke-Dotnet publish (Join-Path $root 'src\Code18.Installer\Code18.Installer.csproj') @setupArgs

# ------------------------------------------------------------------ dist
Step 'dist\'
Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $dist | Out-Null
Copy-Item (Join-Path $setupOut 'Code18Setup.exe') $dist
Copy-Item (Join-Path $root 'LICENSE.txt'), (Join-Path $root 'THIRD-PARTY-NOTICES.txt') $dist

Get-ChildItem $dist | ForEach-Object { Write-Host ("    {0,-32} {1,10:N1} KB" -f $_.Name, ($_.Length / 1KB)) }
Write-Host ("`nDone in {0:N1} s. Installer: {1}" -f $sw.Elapsed.TotalSeconds, (Join-Path $dist 'Code18Setup.exe')) -ForegroundColor Green
