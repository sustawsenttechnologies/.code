# Writes the language table of TRANSLATING.md (between the languages:start and languages:end markers)
# from languages\*.json: progress of each language against en-US, and links to the file and to the GitHub editor.
param([string]$Root = (Split-Path $PSScriptRoot -Parent))

$ErrorActionPreference = 'Stop'
$props = Get-Content (Join-Path $Root 'Directory.Build.props') -Raw
$repo = [regex]::Matches($props, '<UpdateRepository[^>]*>([^<$]+)</UpdateRepository>') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Last 1
if (-not $repo) { $repo = 'sustawsenttechnologies/.code' }

function Read-Pack([string]$code) {
    $file = Join-Path $Root "languages\$code.json"
    if (-not (Test-Path $file)) { return $null }
    return Get-Content $file -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
}

$english = (Read-Pack 'en-US').strings.Keys
# Plural forms differ between languages (.one/.other, .few/.many): a group counts once.
$keys = $english | ForEach-Object { $_ -replace '\.(zero|one|two|few|many|other)$', '.#plural' } | Sort-Object -Unique

$rows = foreach ($file in Get-ChildItem (Join-Path $Root 'languages') -Filter *.json | Sort-Object Name) {
    $code = $file.BaseName
    $pack = Read-Pack $code
    $names = @($pack.strings.Keys)
    $base = $pack.meta.base
    if ($base) { $names += (Read-Pack $base).strings.Keys }
    $have = $names | ForEach-Object { $_ -replace '\.(zero|one|two|few|many|other)$', '.#plural' } | Sort-Object -Unique
    $done = @($keys | Where-Object { $have -contains $_ }).Count
    $percent = [math]::Floor(100 * $done / [math]::Max(1, $keys.Count))
    $note = if ($base) { "variant of $base" } elseif ($code -eq 'en-US') { 'source' } else { '' }
    [pscustomobject]@{
        Name = $pack.meta.name; English = $pack.meta.englishName; Code = $code
        Percent = $percent; Missing = $keys.Count - $done; Note = $note
    }
}

$lines = @(
    '| Language | In English | Code | Progress | |',
    '|---|---|---|---|---|'
)
foreach ($r in $rows) {
    $english = if ($r.Note -like 'variant*') { "$($r.English), $($r.Note)" } elseif ($r.Note) { "$($r.English) ($($r.Note))" } else { $r.English }
    $progress = if ($r.Missing -gt 0 -and -not $r.Note) { "$($r.Percent)%, $($r.Missing) missing" } else { "$($r.Percent)%" }
    $edit = "[Edit](https://github.com/$repo/edit/main/languages/$($r.Code).json)"
    $lines += "| $($r.Name) | $english | ``$($r.Code)`` | $progress | [File](languages/$($r.Code).json) · $edit |"
}
$path = Join-Path $Root 'TRANSLATING.md'
$text = Get-Content $path -Raw -Encoding utf8
$table = ($lines -join "`n")
$new = [regex]::Replace($text, '(?s)(<!-- languages:start -->).*?(<!-- languages:end -->)', { param($m) $m.Groups[1].Value + "`n" + $table + "`n" + $m.Groups[2].Value })
if ($new -ne $text) {
    [IO.File]::WriteAllText($path, $new, [Text.UTF8Encoding]::new($false))
    Write-Host 'TRANSLATING.md: language table updated'
}

# The links of README.md to the newest LTS release follow the version. A search (releases?q=LTS) is no use for them: it also
# finds regular releases whose notes mention LTS.
$version = [regex]::Match($props, '<Version>([\d.]+)</Version>').Groups[1].Value
$path = Join-Path $Root 'README.md'
$text = [IO.File]::ReadAllText($path)
$new = [regex]::Replace($text, 'releases/tag/lts-\d+(\.\d+)+', "releases/tag/lts-$version")
if ($version -and $new -ne $text) {
    [IO.File]::WriteAllText($path, $new, [Text.UTF8Encoding]::new($false))
    Write-Host "README.md: links to LTS $version"
}
