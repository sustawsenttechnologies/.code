<p align="center">
  <img src="assets/icons/ide.png" width="96" alt=".code 18" />
</p>

<h1 align="center">.code 18</h1>

<p align="center">
  A complete development environment for Windows.<br />
  Write, build, run and package applications in 16 languages from one IDE.
</p>

<p align="center">
  <a href="https://github.com/sustawsenttechnologies/.code/releases/latest"><img src="https://img.shields.io/github/v/release/sustawsenttechnologies/.code?label=release" alt="Latest release" /></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0a72c2" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET-8-512bd4" alt=".NET 8" />
</p>

<p align="center">
  <img src="assets/screenshots/run.gif" width="720" alt="Building and running a project in .code 18" /><br />
  <sub>Open a project, press F5: .code 18 builds it with the language's own toolchain and runs it.</sub>
</p>

---

## Overview

.code 18 brings the tools of a modern development workflow into a single, consistent environment. Projects are built
with each language's own compiler and produce ordinary program files, so what you build in .code 18 runs anywhere the
language normally runs. When a single file is more convenient, the same project can also be packed into a `.code` or
`.code18` program that starts with a double-click.

### Highlights

- **One IDE, 16 languages.** C#, F#, Visual Basic, C, C++, Rust, Go, Zig, JavaScript, TypeScript, Python, Java,
  Kotlin, PHP, Ruby and Dart, plus Electron, Deno and Bun.
- **Native builds.** Every project is compiled by its official toolchain into `bin\<configuration>`; nothing is
  emulated or reinterpreted.
- **Professional editor.** Monaco, the editor behind Visual Studio Code, with syntax highlighting, code completion
  and a dockable window layout.
- **Managed toolchains.** Setup downloads compilers and runtimes directly from their publishers, keeps them in one
  place and detects toolchains that are already installed.
- **Project templates.** Ready-to-run templates for console, desktop (Windows Forms, WPF) and web projects.
- **Built-in documentation.** Step-by-step instructions for each language and tool, available inside the IDE.
- **Single-file programs.** Optional `.code` (smallest size) and `.code18` (fastest start-up) packages, run by the
  .code 18 Redistributable.
- **Always up to date.** Setup checks for new releases and installs them in place.
- **Localized.** English, Polish, German and Russian, with regional variants; more languages are on the way.

## Screenshots

<table>
  <tr>
    <td><img src="assets/screenshots/start.png" width="400" alt="Start page" /></td>
    <td><img src="assets/screenshots/editor.png" width="400" alt="Editor and Project Explorer" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Start page with project templates</sub></td>
    <td align="center"><sub>Editor, Project Explorer and output</sub></td>
  </tr>
  <tr>
    <td><img src="assets/screenshots/tools.png" width="400" alt="Languages and tools in Setup" /></td>
    <td><img src="assets/screenshots/update.png" width="400" alt="Update available in Setup" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Compilers and SDKs, installed from their publishers</sub></td>
    <td align="center"><sub>Updates with release notes, straight from GitHub</sub></td>
  </tr>
</table>

## Getting started

There are two ways to get .code 18. Choose the one that fits you.

| | Installer | Build from source |
|---|---|---|
| **For** | Everyone who wants to start working right away | Developers who want to study, change or contribute to .code 18 |
| **You need** | Windows 10 or 11 (x64) | Windows, the .NET 8 SDK and Git |
| **Updates** | Built in: Setup installs new releases for you | Pull the latest source and build again |

### Option 1: Installer (recommended)

1. Download **`Code18Setup.exe`** from the [latest release](https://github.com/sustawsenttechnologies/.code/releases/latest).
2. Run it and follow the steps: display language, installation, then the languages and tools you want to use.

That is all: the installer contains the complete environment, nothing has to be built.
If the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) is missing, Windows offers to install it.

To update, open **.code 18 Setup** and choose **Update**. Setup finds the newest release, downloads it and installs it.

<details>
<summary>Command-line options for administrators</summary>

| Option | Description |
|---|---|
| `/passive` | Install with a progress window only |
| `/quiet` | Install without any user interface (log: `%TEMP%\code18-setup.log`) |
| `/dir <path>` | Installation folder |
| `/allusers` | Install for all users of the computer |
| `/nodesktop` | Do not create a desktop shortcut |
| `/modify`, `/langpage` | Change installed tools or display languages |
| `/uninstall` | Remove .code 18 |

</details>

### Option 2: Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and Git.

```powershell
git clone https://github.com/sustawsenttechnologies/.code.git
cd .code
dotnet build Code18.sln
```

To create your own installer, publish the Setup project. It builds the IDE, the compiler CLI and the Redistributable,
embeds them and writes `dist\Code18Setup.exe`:

```powershell
dotnet publish src/Code18.Installer -c Release
```

In Visual Studio, open `Code18.sln`, right-click **Code18.Installer** and choose **Publish**.
## Repository layout

| Path | Contents |
|---|---|
| `src/Code18.IDE` | The development environment: editor, docking, projects, templates, documentation |
| `src/Code18.Compiler` | Project builders for every supported language |
| `src/Code18.Toolchains` | Toolchain catalog, detection and installation |
| `src/Code18.Runtime`, `src/Code18.Runtime.Core` | The Redistributable and program execution |
| `src/Code18.Format` | The `.code` / `.code18` container format |
| `src/Code18.Installer` | Setup, updates and the Redistributable installer |
| `src/Code18.Cli` | `c18c`, the command-line compiler (`build`, `run`, `info`, `toolchains`) |
| `src/Code18.Branding` | Theme, icons, logos and localization |
| `languages` | Interface language packs |
| `docs` | Language and tool instructions shown in the IDE |

## Releases

Releases are built and published automatically by GitHub Actions when the version in `Directory.Build.props`
changes. Every release is tagged `v<version>` and contains `Code18Setup.exe`.

## Language packs

Each interface language is a single file, `languages/<code>.json`. Texts that are not translated yet are shown in
English, so a pack can be added and completed step by step.

### Interface languages

Available now (18):

| Language | Code | Language | Code |
|---|---|---|---|
| English (United States) | `en-US` | Italiano | `it-IT` |
| English (United Kingdom) | `en-GB` | Español (España) | `es-ES` |
| Polski | `pl-PL` | Español (México) | `es-MX` |
| Deutsch (Deutschland) | `de-DE` | Português (Brasil) | `pt-BR` |
| Deutsch (Schweiz) | `de-CH` | Português (Portugal) | `pt-PT` |
| Français (France) | `fr-FR` | Nederlands | `nl-NL` |
| Français (Suisse) | `fr-CH` | Русский | `ru-RU` |
| Türkçe | `tr-TR` | 日本語 | `ja-JP` |
| 简体中文 | `zh-CN` | 한국어 | `ko-KR` |

Planned (11): Italiano (Svizzera) `it-CH`, Svenska `sv-SE`, Norsk bokmål `nb-NO`, Dansk `da-DK`, Suomi `fi-FI`,
Čeština `cs-CZ`, Slovenčina `sk-SK`, Magyar `hu-HU`, Română `ro-RO`, Lietuvių `lt-LT`, Українська `uk-UA`.

Regional variants (`en-GB`, `de-CH`, `fr-CH`, `es-MX`, `pt-PT`) are small overlay packs: they name a `base` pack and a
`replace` list of word substitutions, and only override the strings that differ.

### Instructions in other languages

The built-in Instructions pages are in `docs/instructions/<language>`. The complete set is available in English,
Spanish and French. For Italian, Portuguese, Dutch, Turkish, Japanese, Chinese and Korean the overview page is
translated; the other pages are shown in English until they are translated. Regional variants use the folder of their
base language.

### Adding or translating a language

1. Copy `languages/en-US.json` to `languages/<code>.json` and set `meta.code`, `meta.name` and `meta.englishName`.
2. Translate the values in `strings`. Keep placeholders such as `{0}` and the plural forms (`.one`, `.other`) intact.
3. For a regional variant, set `meta.base` to the parent pack and list only the differences.
4. Optionally translate `docs/instructions/en/*.md` into `docs/instructions/<two-letter code>`. Keep `{{placeholders}}`,
   `code18:` links and code blocks unchanged.
5. Add the code to the list in `src/Code18.Branding/Loc.cs` and open a pull request.

### Settings: Language and Updates

Settings has two pages next to the product page. **Language** shows the current language, every available and planned
language, and tiles that open Setup on the language page or the translation folder on GitHub. **Updates** shows the
installed version and tiles that check for updates, open the release notes or modify the installation. Updating always
runs through Setup, the same as Help > Check for updates.

### System requirements

Windows 10 or later, 64-bit. The program itself needs no network access; the internet is used only by Setup when you
install languages and tools or check for updates.

---

<sub>Language names and logos are trademarks of their respective owners.</sub>
