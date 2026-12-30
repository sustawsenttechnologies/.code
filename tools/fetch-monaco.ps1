<#
.SYNOPSIS
  Downloads the Monaco Editor (MIT) from the official npm registry and places an offline copy in
  src\Code18.IDE\wwwroot\monaco so the IDE works without internet access.
  The DOMPurify inside Monaco (it cleans the HTML of hovers and suggestions, which can come from an opened project) is
  replaced by a newer one without known vulnerabilities; the editor itself stays the version it is.
  Both packages are checked against the integrity value of the npm registry written here.
#>
param(
    [string]$Version = "0.52.2",
    [string]$Integrity = "sha512-GEQWEZmfkOGLdd3XK8ryrfWz3AIP8YymVXiPHEdewrUq7mh0qrKrfHLNCXcbB6sTnMLnOZ3ztSiKcciFUkIJwQ==",
    [string]$PurifyVersion = "3.5.2",
    [string]$PurifyIntegrity = "sha512-RvrJuC66vrhoj+qX7KJCM8b4831WYkav0NakRZhnAT283CIBYTfl87wAkqO6r9OPKJDoaNcMexNQRIDW94azOg==",
    [switch]$Force
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root "src\Code18.IDE\wwwroot\monaco"

if ((Test-Path (Join-Path $target "vs\loader.js")) -and -not $Force) {
    Write-Host "Monaco $Version already present in $target"
    return
}

function Get-Package([string]$Name, [string]$Version, [string]$Integrity, [string]$Folder) {
    $tgz = Join-Path $Folder "$Name.tgz"
    $url = "https://registry.npmjs.org/$Name/-/$Name-$Version.tgz"
    Write-Host "Downloading $url"
    Invoke-WebRequest -Uri $url -OutFile $tgz -UseBasicParsing
    $sha = [Security.Cryptography.SHA512]::Create()
    $actual = "sha512-" + [Convert]::ToBase64String($sha.ComputeHash([IO.File]::ReadAllBytes($tgz)))
    if ($actual -cne $Integrity) { throw "$Name $Version is not the package this script expects ($actual)." }
    $to = Join-Path $Folder $Name
    New-Item -ItemType Directory -Force $to | Out-Null
    tar -xzf $tgz -C $to
    if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)" }
    return Join-Path $to "package"
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("code18-monaco-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $work | Out-Null
try {
    $monaco = Get-Package "monaco-editor" $Version $Integrity $work
    $purify = Get-Package "dompurify" $PurifyVersion $PurifyIntegrity $work

    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item (Join-Path $monaco "min\vs") (Join-Path $target "vs") -Recurse
    Copy-Item (Join-Path $monaco "LICENSE") (Join-Path $target "LICENSE.txt")
    $notices = Join-Path $monaco "ThirdPartyNotices.txt"
    if (Test-Path $notices) { Copy-Item $notices (Join-Path $target "ThirdPartyNotices.txt") }

    Copy-Item (Join-Path $purify "LICENSE") (Join-Path $target "DOMPurify-LICENSE.txt")
    # In the bundle DOMPurify is one closed piece: its licence comment, its code and the module that hands it out.
    $main = Join-Path $target "vs\editor\editor.main.js"
    $text = [IO.File]::ReadAllText($main)
    $piece = [regex]::Matches($text, '(?s)/\*! @license DOMPurify (?<v>[\d.]+) .{1,40000}?define\("vs/base/browser/dompurify/dompurify",function\(\)\{return \w+\}\)')
    if ($piece.Count -ne 1) { throw "Monaco ${Version}: DOMPurify was not found where it is expected." }
    $new = [IO.File]::ReadAllText((Join-Path $purify "dist\purify.min.js"))
    $parts = [regex]::Match($new, '(?s)^(?<licence>/\*! @license DOMPurify [^\n]*\*/)\s*\(function\(e,t\)\{.*?\}\)\(this,(?<factory>function\(\)\{.*\})\);\s*(//# sourceMappingURL=.*)?$')
    if (-not $parts.Success) { throw "DOMPurify ${PurifyVersion} is packed in a way this script does not know." }
    $module = $parts.Groups["licence"].Value + 'define("vs/base/browser/dompurify/dompurify",[],' + $parts.Groups["factory"].Value + ')'
    $text = $text.Substring(0, $piece[0].Index) + $module + $text.Substring($piece[0].Index + $piece[0].Length)
    [IO.File]::WriteAllText($main, $text, [Text.UTF8Encoding]::new($false))
    # An icon the editor does not use is left out, as in the copy of the repository.
    foreach ($file in $main, (Join-Path $target "vs\base\worker\workerMain.js")) {
        $text = [regex]::Replace([IO.File]::ReadAllText($file), '\w+:\(0,\w+\.register\)\("[\w-]+",60446\),', '')
        [IO.File]::WriteAllText($file, $text, [Text.UTF8Encoding]::new($false))
    }
    Write-Host "Monaco $Version with DOMPurify $PurifyVersion (instead of $($piece[0].Groups["v"].Value)) installed to $target"
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
