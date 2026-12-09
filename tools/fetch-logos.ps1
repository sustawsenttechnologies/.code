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
    # File types (Explorer icons of developer files, see DevFileTypes)
    markdown    = 'markdown/markdown-original.svg'
    json        = 'json/json-original.svg'
    yaml        = 'yaml/yaml-original.svg'
    xml         = 'xml/xml-original.svg'
    html        = 'html5/html5-original.svg'
    css         = 'css3/css3-original.svg'
    sass        = 'sass/sass-original.svg'
    less        = 'less/less-plain-wordmark.svg'
    bash        = 'bash/bash-original.svg'
    powershell  = 'powershell/powershell-original.svg'
    lua         = 'lua/lua-original.svg'
    swift       = 'swift/swift-original.svg'
    scala       = 'scala/scala-original.svg'
    haskell     = 'haskell/haskell-original.svg'
    elixir      = 'elixir/elixir-original.svg'
    erlang      = 'erlang/erlang-original.svg'
    julia       = 'julia/julia-original.svg'
    r           = 'r/r-original.svg'
    perl        = 'perl/perl-original.svg'
    clojure     = 'clojure/clojure-original.svg'
    ocaml       = 'ocaml/ocaml-original.svg'
    nim         = 'nim/nim-original.svg'
    crystal     = 'crystal/crystal-original.svg'
    groovy      = 'groovy/groovy-original.svg'
    objectivec  = 'objectivec/objectivec-plain.svg'
    solidity    = 'solidity/solidity-original.svg'
    graphql     = 'graphql/graphql-plain.svg'
    docker      = 'docker/docker-original.svg'
    terraform   = 'terraform/terraform-original.svg'
    vue         = 'vuejs/vuejs-original.svg'
    svelte      = 'svelte/svelte-original.svg'
    astro       = 'astro/astro-original.svg'
    latex       = 'latex/latex-original.svg'
    fortran     = 'fortran/fortran-original.svg'
    haxe        = 'haxe/haxe-original.svg'
    coffeescript= 'coffeescript/coffeescript-original.svg'
    elm         = 'elm/elm-original.svg'
    purescript  = 'purescript/purescript-original.svg'
    prolog      = 'prolog/prolog-original.svg'
    gradle      = 'gradle/gradle-original.svg'
    cmake       = 'cmake/cmake-original.svg'
    nix         = 'nixos/nixos-original.svg'
    vim         = 'vim/vim-original.svg'
    jupyter     = 'jupyter/jupyter-original.svg'
    arduino     = 'arduino/arduino-original.svg'
    processing  = 'processing/processing-original.svg'
    godot       = 'godot/godot-original.svg'
    wasm        = 'wasm/wasm-original.svg'
    handlebars  = 'handlebars/handlebars-original.svg'
    git         = 'git/git-original.svg'
    react       = 'react/react-original.svg'
    matlab      = 'matlab/matlab-original.svg'
    ballerina   = 'ballerina/ballerina-original.svg'
    apl         = 'apl/apl-original.svg'
    qt          = 'qt/qt-original.svg'
    apache      = 'apache/apache-original.svg'
    nginx       = 'nginx/nginx-original.svg'
    azure       = 'azure/azure-original.svg'
    nuget       = 'nuget/nuget-original.svg'
    unity       = 'unity/unity-original.svg'
    unrealengine= 'unrealengine/unrealengine-original.svg'
    postgresql  = 'postgresql/postgresql-original.svg'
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
