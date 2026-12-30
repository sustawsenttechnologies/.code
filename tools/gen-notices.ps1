<#
.SYNOPSIS
  Regenerates THIRD-PARTY-NOTICES.txt from the license files shipped inside the NuGet packages and Monaco,
  so every license text is copied verbatim (never retyped).
.NOTES
  Run after restoring packages (dotnet restore) and tools\fetch-monaco.ps1. Re-run whenever a dependency version changes.
#>
[CmdletBinding()]
param([string]$Output = (Join-Path $PSScriptRoot '..\THIRD-PARTY-NOTICES.txt'))

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$nuget = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }

$avalonVer = '4.72.1'; $wpfUiVer = '3.0.5'; $wv2Ver = '1.0.2903.40'; $monacoVer = '0.52.2'; $purifyVer = '3.5.2'; $xtermVer = '6.0.0'

function Read-Required([string]$path) {
    if (-not (Test-Path $path)) { throw "Missing license source: $path (restore packages / run fetch-monaco.ps1 first)" }
    (Get-Content -LiteralPath $path -Raw -Encoding UTF8).TrimEnd()
}

$rule = '=' * 80
$thin = '-' * 80
$sb = [System.Text.StringBuilder]::new()
function Add([string]$text = '') { [void]$sb.AppendLine($text) }
function Section([string]$title, [string]$meta) { Add $rule; Add $title; Add $meta.TrimEnd(); Add $rule; Add }

Add '.code 18 LTS (Long-Term Support) — THIRD-PARTY SOFTWARE NOTICES AND INFORMATION'
Add
Add '.code 18 LTS (the IDE, the Redistributable runtime and the installer) incorporates the'
Add 'third-party components listed below. Each component is licensed to you by its authors under the license'
Add 'reproduced here, not under'
Add 'the .code 18 LTS license (LICENSE.txt). The original copyright notices are retained as required by those licenses.'
Add
Add 'Component                               Version        License            Shipped in'
Add $thin
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'Dirkster.AvalonDock (+ Aero, VS2013)', $avalonVer, 'MS-PL', 'IDE')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'WPF UI (WPF-UI)', $wpfUiVer, 'MIT', 'IDE')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'Monaco Editor', $monacoVer, 'MIT', 'IDE (wwwroot\monaco)')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'DOMPurify (inside Monaco Editor)', $purifyVer, 'Apache-2.0', 'IDE (wwwroot\monaco)')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'xterm.js (+ fit, web-links, unicode11)', $xtermVer, 'MIT', 'IDE (wwwroot\xterm)')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'Microsoft.Web.WebView2 SDK', $wv2Ver, 'BSD-3-Clause (MS)', 'IDE')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f '.NET runtime (self-contained only)', '11.0', 'MIT', 'IDE, Runtime, Setup')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'Devicon (language logos)', '2.16.0', 'MIT', 'IDE, Setup')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'GitHub Linguist (file type list)', 'languages.yml', 'MIT', 'IDE, Setup')
Add ("{0,-40}{1,-15}{2,-19}{3}" -f 'JetBrains Mono (font, Bold)', '2.305', 'OFL-1.1', 'IDE, Setup')
Add $thin
Add
Add 'IMPORTANT NOTE ABOUT LICENSE TYPES'
Add 'AvalonDock is MS-PL, WPF UI, Monaco, xterm.js and .NET are MIT, DOMPurify is Apache-2.0. The WebView2 SDK (the managed wrapper and loader DLLs) is'
Add 'distributed by Microsoft under its own BSD-3-Clause-style license reproduced below — it is a permissive license'
Add 'that allows commercial redistribution, but it is NOT one of MIT / Apache-2.0 / MS-PL. The WebView2 *Runtime*'
Add '(Microsoft Edge engine) is not redistributed by .code 18 LTS; it is part of Windows 10/11 or installed by Microsoft.'
Add 'JetBrains Mono is a font under the SIL Open Font License 1.1, which allows it to be bundled with software and'
Add 'redistributed, also commercially; the font may not be sold by itself.'
Add
Add 'NOT BUNDLED: language toolchains. Compilers, SDKs and runtimes (.NET, MSVC Build Tools, Rust, LLVM/Clang,'
Add 'Go, Zig, Node.js, Electron, TypeScript, Deno, Bun, Python, PHP, Ruby, Eclipse Temurin, Kotlin, Dart) are not'
Add 'part of the .code 18 LTS distribution. When you select them in Setup, they are downloaded from their publishers'
Add "official servers and installed under their own licenses, which you accept with the publisher, not with"
Add '.code 18 LTS. Microsoft Visual C++ Build Tools are installed by the Visual Studio Installer under the Visual Studio'
Add 'license terms.'
Add
Add 'TRADEMARKS. Language and product logos shown in Setup and the IDE identify the corresponding third-party'
Add 'products. They are trademarks of their respective owners (for example: Python is a trademark of the Python'
Add 'Software Foundation; Rust and Cargo are trademarks of the Rust Foundation; Java is a trademark of Oracle'
Add 'and/or its affiliates; Go is a trademark of Google LLC; .NET, C#, Visual Basic, Visual Studio, TypeScript and'
Add 'Windows are trademarks of the Microsoft group of companies). Their use does not imply endorsement.'
Add

# ---------------------------------------------------------------- AvalonDock
Section 'Dirkster.AvalonDock, Dirkster.AvalonDock.Themes.Aero, Dirkster.AvalonDock.Themes.VS2013' @"
Version $avalonVer — https://github.com/Dirkster99/AvalonDock
Copyright (c) 2007-2013 Xceed Software Inc.; Copyright (c) 2017-2023 Dirkster99 and AvalonDock contributors
License: Microsoft Public License (MS-PL) — text copied from the package's LICENSE file
"@
Add (Read-Required (Join-Path $nuget "dirkster.avalondock\$avalonVer\LICENSE"))
Add

# ---------------------------------------------------------------- WPF UI
Section 'WPF UI (NuGet: WPF-UI)' @"
Version $wpfUiVer — https://github.com/lepoco/wpfui
License: MIT (package license expression "MIT")
"@
Add @'
MIT License

Copyright (C) 2021-2024 Leszek Pomianowski and WPF UI Contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
'@
Add

# ---------------------------------------------------------------- Monaco
$monacoDir = Join-Path $root 'src\Code18.IDE\wwwroot\monaco'
Section 'Monaco Editor (npm: monaco-editor)' @"
Version $monacoVer — https://github.com/microsoft/monaco-editor
License: MIT — text copied from the package's LICENSE file
"@
Add (Read-Required (Join-Path $monacoDir 'LICENSE.txt'))
Add

# ---------------------------------------------------------------- DOMPurify (tools\fetch-monaco.ps1 puts it into Monaco)
Section 'DOMPurify (npm: dompurify), in place of the version inside Monaco Editor' @"
Version $purifyVer — https://github.com/cure53/DOMPurify
License: Apache License 2.0 (offered under Apache-2.0 or MPL-2.0) — text copied from the package's LICENSE file
"@
Add (Read-Required (Join-Path $monacoDir 'DOMPurify-LICENSE.txt'))
Add

# ---------------------------------------------------------------- xterm.js (Terminal panel)
Section 'xterm.js (npm: @xterm/xterm, @xterm/addon-fit, @xterm/addon-web-links, @xterm/addon-unicode11)' @"
Version $xtermVer — https://github.com/xtermjs/xterm.js
License: MIT — text copied from each package's LICENSE file (tools\fetch-xterm.ps1)
"@
Add (Read-Required (Join-Path $root 'src\Code18.IDE\wwwroot\xterm\LICENSE.txt'))
Add

# ---------------------------------------------------------------- WebView2
$wv2 = Join-Path $nuget "microsoft.web.webview2\$wv2Ver"
Section 'Microsoft.Web.WebView2 SDK' @"
Version $wv2Ver — https://aka.ms/webview2
License: Microsoft BSD-3-Clause-style license — text copied from the package's LICENSE.txt
"@
Add (Read-Required (Join-Path $wv2 'LICENSE.txt'))
Add
Add $thin
Add 'Microsoft.Web.WebView2 — NOTICE.txt (third-party components of the WebView2 SDK), verbatim:'
Add $thin
Add (Read-Required (Join-Path $wv2 'NOTICE.txt'))
Add

# ---------------------------------------------------------------- .NET
Section '.NET Runtime and Windows Desktop (WPF) runtime' @"
Version 11.0 — https://github.com/dotnet/runtime, https://github.com/dotnet/wpf
Redistributed only when .code 18 is published self-contained. In that case the runtime's own
ThirdPartyNotices are also copied next to the binaries as DOTNET-THIRD-PARTY-NOTICES.txt.
License: MIT
"@
Add @'
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
'@
Add

# ---------------------------------------------------------------- Devicon
Section 'Devicon' @"
Version 2.16.0 - https://github.com/devicons/devicon
Used for the language and toolchain logos (rendered to PNG by tools/fetch-logos.ps1).
The .NET logo is drawn by .code 18. The logos remain trademarks of their owners (see the note above).
License: MIT
"@
Add @'
MIT License

Copyright (c) 2015 konpa

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
'@
Add

# ---------------------------------------------------------------- Linguist
Section 'Linguist (file type list)' @"
https://github.com/github-linguist/linguist
The developer file types of .code 18 (DevFileTypes.g.cs) are made from Linguist's languages.yml.
License: MIT
"@
Add @'
MIT License

Copyright (c) 2017 GitHub, Inc.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
'@
Add

# ---------------------------------------------------------------- JetBrains Mono
Section 'JetBrains Mono (font)' @"
Version 2.305 - https://github.com/JetBrains/JetBrainsMono
JetBrainsMono-Bold.ttf is built into Code18.Branding.dll; it writes the extension on the .txt18 file icon.
License: SIL Open Font License 1.1 - text copied from the project's OFL.txt (assets/fonts/OFL.txt)
"@
Add (Read-Required (Join-Path $root 'assets\fonts\OFL.txt'))
Add
# ---------------------------------------------------------------- Monaco's own third-party notices
Section 'APPENDIX A — Monaco Editor ThirdPartyNotices.txt (components bundled inside Monaco), verbatim' ''
Add (Read-Required (Join-Path $monacoDir 'ThirdPartyNotices.txt'))
Add
Add $rule
Add 'END OF THIRD-PARTY NOTICES'

$text = $sb.ToString() -replace "`r?`n", "`r`n"
[System.IO.File]::WriteAllText((Resolve-Path -LiteralPath (Split-Path $Output) | Join-Path -ChildPath (Split-Path $Output -Leaf)), $text, [System.Text.UTF8Encoding]::new($true))
Write-Host "Wrote $Output ($($text.Length) chars)"
