# .code 18 Build Tools - PowerShell for building .code 18 projects.
#
# Sets up this session: dotcode and every installed language on PATH, with the variables each one needs, and the
# MSVC C++ tools when they are installed.
#
# From a script:   . "$env:ProgramFiles\.code 18 Build Tools\dotcodevars.ps1"
# Then:            dotcode build <project folder>

$c18 = Join-Path $PSScriptRoot 'bin\dotcode.exe'
if (-not (Test-Path -LiteralPath $c18)) {
    throw "$c18 is missing. Install .code 18 Build Tools again in .code 18 Setup."
}
$env:DOTCODE_BUILDTOOLS = $PSScriptRoot

function Import-C18Variables([string[]] $Lines) {
    foreach ($line in $Lines) {
        $i = $line.IndexOf('=')
        if ($i -gt 0) { Set-Item -LiteralPath "Env:$($line.Substring(0, $i))" -Value $line.Substring($i + 1) }
    }
}

$vcvars = & $c18 env --vcvars
if ($vcvars -and (Test-Path -LiteralPath $vcvars)) {
    Import-C18Variables (& $env:ComSpec /d /c "call `"$vcvars`" >nul 2>&1 && set")
}
Import-C18Variables (& $c18 env --cmd)

if ($args -contains '-Prompt') {
    $Host.UI.RawUI.WindowTitle = '.code 18 Build Tools'
    & $c18 env --banner
    $here = (Get-Location).Path.TrimEnd('\')
    if ($here -eq [Environment]::SystemDirectory -or $here -eq $PSScriptRoot.TrimEnd('\')) { Set-Location $HOME }
}
