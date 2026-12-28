<#
.SYNOPSIS
  Helper of Build.cmd: closes .code 18 LTS before a build, puts the new build on this computer and starts it.

.DESCRIPTION
  -Detect           prints the installed .code 18 LTS ("<version> in <folder>") and exits 0; exit code 1 when the editor
                    is not installed on this computer (a folder kept by an uninstall does not count).
  -Close            asks every running .code 18 LTS editor and Setup to close (the editor asks to save open files) and
                    waits for them; exit code 1 when one is still open.
  -Install <setup>  installs the Setup just built over the installed .code 18 LTS (same folder, same scope): the editor and
                    Setup only, no languages or tools. When there is none yet it is installed. Setup runs
                    quietly; Windows asks once for administrator rights.
  -Start            starts the installed editor.
  -Extensions <dir> makes the extension list Build.cmd wrote the first source "dev" of the Extensions window, so
                    extensions that are not published yet can be installed there.
  -Dotcode <exe>    the dotcode to use for -Extensions (the one just built).
#>
param(
    [switch]$Detect,
    [switch]$Close,
    [string]$Install,
    [switch]$Start,
    [string]$Extensions,
    [string]$Dotcode
)
$ErrorActionPreference = 'Stop'

# The installed editor: Setup's registry entry (for this user, then for all users) with the editor in its folder.
function Get-Installed {
    foreach ($root in 'HKCU', 'HKLM') {
        $key = Get-ItemProperty -Path "${root}:\Software\code18-lts\Setup" -ErrorAction SilentlyContinue
        if ($key -and $key.InstallDir -and -not $key.Uninstalling -and (Test-Path -LiteralPath (Join-Path $key.InstallDir 'IDE\Code18LTS.IDE.exe'))) {
            $exe = Join-Path $key.InstallDir 'IDE\Code18LTS.IDE.exe'
            $version = (Get-Item -LiteralPath $exe).VersionInfo.ProductVersion
            if ($version) { $version = ($version -split '[+ ]')[0] }
            return [pscustomobject]@{ Dir = $key.InstallDir; AllUsers = ($root -eq 'HKLM'); Version = $version }
        }
    }
    return $null
}

if ($Detect) {
    $installed = Get-Installed
    if (-not $installed) { 'not installed'; exit 1 }
    "$($installed.Version) in $($installed.Dir)"
    exit 0
}

if ($Close) {
    $names = 'Code18LTS.IDE', 'Code18LTSSetup'
    $running = @(Get-Process -Name $names -ErrorAction SilentlyContinue)
    if ($running.Count -eq 0) { 'nothing open'; exit 0 }
    foreach ($p in $running) { [void]$p.CloseMainWindow() }
    # The editor asks about unsaved files first: give the user time to answer.
    $deadline = (Get-Date).AddMinutes(2)
    while ((Get-Date) -lt $deadline -and @(Get-Process -Name $names -ErrorAction SilentlyContinue).Count -gt 0) {
        Start-Sleep -Milliseconds 300
    }
    $left = @(Get-Process -Name $names -ErrorAction SilentlyContinue)
    if ($left.Count -gt 0) { "still open: $(($left | ForEach-Object { $_.ProcessName }) -join ', ')"; exit 1 }
    "closed $($running.Count)"
    exit 0
}

if ($Install) {
    $installed = Get-Installed
    $setupArgs = @('/ide', '/quiet')
    if ($installed) {
        $setupArgs += '/dir', "`"$($installed.Dir)`""
        if ($installed.AllUsers) { $setupArgs += '/allusers' }
    }
    $desktop = [Environment]::GetFolderPath('Desktop')
    if ($installed -and -not (Get-ChildItem -LiteralPath $desktop -Filter '.code 18 LTS*.lnk' -ErrorAction SilentlyContinue)) {
        $setupArgs += '/nodesktop'
    }
    $log = Join-Path $env:TEMP 'code18-lts-setup.log'
    Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    try {
        $p = Start-Process -FilePath $Install -ArgumentList $setupArgs -Wait -PassThru
    } catch {
        'Setup was not started (administrator rights were not given).'
        exit 1
    }
    if ($p.ExitCode -ne 0) {
        "Setup ended with code $($p.ExitCode)."
        if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 10 }
        exit 1
    }
    $now = Get-Installed
    "editor and Setup in $($now.Dir)"
    exit 0
}

if ($Extensions) {
    $out = & $Dotcode extension source add dev $Extensions --first --replace 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { ($out | Select-Object -Last 2) -join ' '; exit 1 }
    'Extensions window, source "dev"'
    exit 0
}

if ($Start) {
    $installed = Get-Installed
    if (-not $installed) { 'not installed'; exit 1 }
    $exe = Join-Path $installed.Dir 'IDE\Code18LTS.IDE.exe'
    if (-not (Test-Path -LiteralPath $exe)) { 'editor not found'; exit 1 }
    Start-Process -FilePath $exe
    exit 0
}
