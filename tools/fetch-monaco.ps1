<#
.SYNOPSIS
  Downloads the Monaco Editor (MIT) from the official npm registry and places an offline copy in
  src\Code18.IDE\wwwroot\monaco so the IDE works without internet access.
  Without it the IDE falls back to the jsDelivr CDN at runtime.
#>
param(
    [string]$Version = "0.52.2",
    [switch]$Force
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root "src\Code18.IDE\wwwroot\monaco"

if ((Test-Path (Join-Path $target "vs\loader.js")) -and -not $Force) {
    Write-Host "Monaco $Version already present in $target"
    return
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("code18-monaco-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $work | Out-Null
try {
    $tgz = Join-Path $work "monaco.tgz"
    $url = "https://registry.npmjs.org/monaco-editor/-/monaco-editor-$Version.tgz"
    Write-Host "Downloading $url"
    Invoke-WebRequest -Uri $url -OutFile $tgz -UseBasicParsing
    tar -xzf $tgz -C $work
    if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)" }

    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item (Join-Path $work "package\min\vs") (Join-Path $target "vs") -Recurse
    Copy-Item (Join-Path $work "package\LICENSE") (Join-Path $target "LICENSE.txt")
    $notices = Join-Path $work "package\ThirdPartyNotices.txt"
    if (Test-Path $notices) { Copy-Item $notices (Join-Path $target "ThirdPartyNotices.txt") }
    Write-Host "Monaco $Version installed to $target"
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
