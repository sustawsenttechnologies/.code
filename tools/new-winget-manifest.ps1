# Writes the winget manifests of a published .code 18 release to builds\winget\<version>.
# Run it after GitHub Actions has published the release; it reads Code18Setup.exe.sha256 from that release.
# Submit the folder to https://github.com/microsoft/winget-pkgs (manifests\c\Code18\Code18\<version>),
# for example with: wingetcreate submit builds\winget\<version>
param([string]$Version)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $Version) {
    $Version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
$base = "https://github.com/sustawsenttechnologies/.code/releases/download/v$Version"
$headers = @{ 'User-Agent' = 'code18-setup/18.1' }
$content = (Invoke-WebRequest "$base/Code18Setup.exe.sha256" -Headers $headers -UseBasicParsing).Content
if ($content -is [byte[]]) { $content = [Text.Encoding]::ASCII.GetString($content) }
$sha = ($content.Trim() -split '\s+')[0]
if ($sha -notmatch '^[0-9A-Fa-f]{64}$') { throw "No SHA-256 found for v$Version." }
# ReleaseDate is the day GitHub published the release (UTC), not the day the manifests are written.
$release = Invoke-RestMethod "https://api.github.com/repos/sustawsenttechnologies/.code/releases/tags/v$Version" -Headers $headers
$date = ([datetime]$release.published_at).ToUniversalTime().ToString('yyyy-MM-dd')
$out = Join-Path $root "builds\winget\$Version"
New-Item -ItemType Directory -Force $out | Out-Null
foreach ($file in Get-ChildItem (Join-Path $PSScriptRoot 'winget') -Filter *.yaml) {
    $text = (Get-Content $file.FullName -Raw).Replace('{{VERSION}}', $Version).Replace('{{SHA256}}', $sha.ToUpperInvariant()).Replace('{{DATE}}', $date)
    $text = ($text -split "`n" | Where-Object { $_ -notmatch '^## ' }) -join "`n"
    [IO.File]::WriteAllText((Join-Path $out $file.Name), $text, [Text.UTF8Encoding]::new($false))
}
Write-Host "Winget manifests for $Version written to $out"
