<#
.SYNOPSIS
  Downloads the official language/toolchain logos (devicon, MIT licence) and renders them to 128 px PNGs with
  headless Microsoft Edge, so WPF can show the real artwork without an SVG library.
  Output: assets\logos\svg\*.svg (sources) and assets\logos\*.png (embedded by Code18.Branding).
.NOTES
  The logos are trademarks of their respective owners and are used only to identify the toolchains that
  .code 18 downloads from their official sources. See THIRD-PARTY-NOTICES.txt.
#>
[CmdletBinding()]
param([string]$DeviconVersion = 'v2.16.0', [int]$Size = 128)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$outDir = Join-Path $root 'assets\logos'
$svgDir = Join-Path $outDir 'svg'
New-Item -ItemType Directory -Force $svgDir | Out-Null

# key = file name used by .code 18, value = devicon path
$logos = [ordered]@{
    python      = 'python/python-original.svg'
    nodejs      = 'nodejs/nodejs-original.svg'
    electron    = 'electron/electron-original.svg'
    typescript  = 'typescript/typescript-original.svg'
    javascript  = 'javascript/javascript-original.svg'
    dotnet      = 'dotnetcore/dotnetcore-original.svg'
    csharp      = 'csharp/csharp-original.svg'
    fsharp      = 'fsharp/fsharp-original.svg'
    vb          = 'visualbasic/visualbasic-original.svg'
    visualstudio= 'visualstudio/visualstudio-original.svg'
    cplusplus   = 'cplusplus/cplusplus-original.svg'
    c           = 'c/c-original.svg'
    llvm        = 'llvm/llvm-original.svg'
    rust        = 'rust/rust-original.svg'
    go          = 'go/go-original-wordmark.svg'
    zig         = 'zig/zig-original.svg'
    java        = 'java/java-original.svg'
    kotlin      = 'kotlin/kotlin-original.svg'
    php         = 'php/php-original.svg'
    ruby        = 'ruby/ruby-original.svg'
    dart        = 'dart/dart-original.svg'
    deno        = 'denojs/denojs-original.svg'
    bun         = 'bun/bun-original.svg'
    windows     = 'windows11/windows11-original.svg'
}

$edge = @(
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge is required to render the logos.' }

$work = Join-Path ([IO.Path]::GetTempPath()) ("c18logos_" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
try {
    foreach ($key in $logos.Keys) {
        $svg = Join-Path $svgDir "$key.svg"
        if (-not (Test-Path $svg)) {
            $url = "https://cdn.jsdelivr.net/gh/devicons/devicon@$DeviconVersion/icons/$($logos[$key])"
            Invoke-WebRequest $url -OutFile $svg -UseBasicParsing
        }
        Copy-Item $svg (Join-Path $work "$key.svg")
        $html = Join-Path $work "$key.html"
        Set-Content $html -Encoding utf8 -Value @"
<!DOCTYPE html><html><head><style>html,body{margin:0;padding:0;background:transparent;overflow:hidden}
img{display:block;width:${Size}px;height:${Size}px;object-fit:contain}</style></head>
<body><img src="$key.svg"></body></html>
"@
        $png = Join-Path $outDir "$key.png"
        $uri = 'file:///' + $html.Replace('\', '/')
        & $edge --headless=new --disable-gpu --hide-scrollbars --no-first-run --default-background-color=00000000 `
            "--user-data-dir=$work\profile" "--window-size=$Size,$Size" "--screenshot=$png" $uri 2>&1 | Out-Null
        if (-not (Test-Path $png)) { throw "Rendering $key failed." }
        Write-Host ("  {0,-13} {1,7:N0} B" -f $key, (Get-Item $png).Length)
    }
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host "Logos written to $outDir"
