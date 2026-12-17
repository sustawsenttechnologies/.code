<#
.SYNOPSIS
  Downloads xterm.js (MIT) and its addons from the official npm registry and places an offline copy in
  src\Code18.IDE\wwwroot\xterm for the Terminal panel of the editor.
#>
param([switch]$Force)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root "src\Code18.IDE\wwwroot\xterm"

$packages = @(
    @{ Name = "@xterm/xterm";           Version = "6.0.0";  Files = @("lib/xterm.js", "css/xterm.css") },
    @{ Name = "@xterm/addon-fit";       Version = "0.11.0"; Files = @("lib/addon-fit.js") },
    @{ Name = "@xterm/addon-web-links"; Version = "0.12.0"; Files = @("lib/addon-web-links.js") },
    @{ Name = "@xterm/addon-unicode11"; Version = "0.9.0";  Files = @("lib/addon-unicode11.js") }
)

if ((Test-Path (Join-Path $target "xterm.js")) -and -not $Force) {
    Write-Host "xterm.js already present in $target"
    return
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("code18-xterm-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $work | Out-Null
try {
    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    New-Item -ItemType Directory -Force $target | Out-Null
    $licenses = @()
    foreach ($p in $packages) {
        $short = $p.Name.Split('/')[1]
        $tgz = Join-Path $work "$short.tgz"
        $url = "https://registry.npmjs.org/$($p.Name)/-/$short-$($p.Version).tgz"
        Write-Host "Downloading $url"
        Invoke-WebRequest -Uri $url -OutFile $tgz -UseBasicParsing -UserAgent "code18-setup/18.1"
        $dir = Join-Path $work $short
        New-Item -ItemType Directory -Force $dir | Out-Null
        tar -xzf $tgz -C $dir
        if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)" }
        foreach ($f in $p.Files) { Copy-Item (Join-Path $dir "package\$f") $target }
        $licenses += "$($p.Name) $($p.Version)`r`n" + (Get-Content -Raw (Join-Path $dir "package\LICENSE"))
    }
    [IO.File]::WriteAllText((Join-Path $target "LICENSE.txt"), ($licenses -join "`r`n`r`n"))
    Write-Host "xterm.js installed to $target"
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
