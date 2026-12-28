# Packs the extensions of .code 18 (extensions\official\<id>) and writes the list the Extensions window shows.
#
#   tools\pack-extensions.ps1
#       extensions\files\<id>-<version>.code18ext, extensions\logos and extensions\index.json: what the repository
#       publishes. A package is the same byte for byte for the same files; raise the version in extension.json for
#       every published change.
#   tools\pack-extensions.ps1 -Source builds\extensions-lts
#       the same list in a folder of its own, for testing before anything is published (Build.cmd makes it the source
#       "dev" of the installed editor)
#   -Dotcode <dotcode.exe>   the dotcode to use (default: the one Build.cmd builds in artifacts\dotcode)
param(
    [string] $Source = '',
    [string] $Dotcode = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
function Full([string] $path) { if ([IO.Path]::IsPathRooted($path)) { [IO.Path]::GetFullPath($path) } else { [IO.Path]::GetFullPath((Join-Path $root $path)) } }
$exe = if ($Dotcode) { Full $Dotcode } else { Join-Path $root 'artifacts\dotcode\dotcode.exe' }
if (-not (Test-Path -LiteralPath $exe)) { throw "dotcode was not found ($exe): run Build.cmd first or give -Dotcode." }

$folder = Join-Path $root 'extensions'
$name = 'community'
if ($Source) {
    $folder = Full $Source
    $name = 'dev'
    if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
}
New-Item -ItemType Directory -Force -Path (Join-Path $folder 'files') | Out-Null
foreach ($extension in Get-ChildItem -LiteralPath (Join-Path $root 'extensions\official') -Directory | Sort-Object Name) {
    & $exe extension pack $extension.FullName -o (Join-Path $folder 'files')
    if ($LASTEXITCODE -ne 0) { throw "Packing $($extension.Name) failed." }
}
& $exe extension index $folder --name $name
if ($LASTEXITCODE -ne 0) { throw 'Writing the extension list failed.' }
