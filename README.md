# .code 18

A development environment for Windows 10/11 (C#, .NET 8, WPF) with a Visual Studio 2018 style interface. It builds projects with each language's own compiler into normal program files in `bin\<configuration>` (Python runs from its `.py` files). Optionally, the result is also packed into one `.code` or `.code18` file that runs with a double-click.

![IDE](assets/icons/ide.png) ![Runtime](assets/icons/runtime.png) ![.code18](assets/icons/code18.png)

## Languages and tools

C#, F#, Visual Basic (Console, Windows Forms, WPF), C, C++ (MSVC, Clang, Zig), Rust, Go, Zig, JavaScript, TypeScript, Electron, Deno, Bun, Python, PHP, Ruby, Java, Kotlin, Dart.

Setup downloads each toolchain from its publisher. None of them is bundled. Instructions for each one are built into the IDE (English and Polish).

## Interface languages

| Available | English (US), English (UK), Polski, Deutsch (Deutschland), Deutsch (Schweiz), Русский |
|---|---|
| Coming soon | Français (France, Suisse), Italiano (Italia, Svizzera), Español (España, México), Português (Brasil, Portugal), Nederlands, Svenska, Norsk bokmål, Dansk, Suomi, Čeština, Slovenčina, Magyar, Română, Lietuvių, Українська, Türkçe, 日本語, 中文（简体）, 한국어 |

A language pack is one file, `languages\<code>.json`. Missing texts are shown in English.

## Build

Requires the .NET 8 SDK.

```powershell
./build.ps1
```

The installer is written to `dist\Code18Setup.exe`. Add `-SelfContained` to bundle the .NET runtime.

For development, `dotnet build Code18.sln` is enough.

## Setup

Setup starts in English. Choose the full environment or the Redistributable, then the display language and language packs, install, and then choose the languages and tools (or runtimes) to download.

| Option | Effect |
|---|---|
| `/redist`, `/ide` | install without asking which edition |
| `/quiet`, `/passive` | no UI, or progress only |
| `/dir <path>` | installation folder |
| `/nodesktop` | no desktop shortcut |
| `/modify`, `/langpage` | change tools or display languages |
| `/uninstall` | remove |

## Projects

| Project | Contents |
|---|---|
| `Code18.IDE` | editor (Monaco in WebView2), docking, templates, Instructions |
| `Code18.Runtime` | Redistributable window |
| `Code18.Installer` | Setup |
| `Code18.Cli` | `c18c build / run / info / toolchains` |
| `Code18.Compiler` | project builders and the Python compiler |
| `Code18.Toolchains` | toolchain catalog, detection, installation |
| `Code18.Format`, `Code18.Runtime.Core` | container format and execution |
| `Code18.Branding` | theme, icons, logos, localization |

## Container format

Little-endian, magic `C18\x1A`: a 64-byte header, a jump table of 32-byte section entries, a UTF-8 name pool and 8-byte aligned section data (raw or zlib, CRC32 per section). A `$manifest` section names the runtime and entry file. `.code` favours size; `.code18` favours start-up speed.

## License

MIT (`LICENSE.txt`). Replace ".code 18 Authors" with the rights holder in `LICENSE.txt` and `Directory.Build.props` before publishing. Dependency licences are in `THIRD-PARTY-NOTICES.txt`. The WebView2 SDK uses Microsoft's BSD-style licence. Language logos are trademarks of their owners.
