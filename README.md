<p align="center">
  <img src="assets/icons/ide.png" width="96" alt=".code 18" />
</p>

<h1 align="center">.code 18 (2018)</h1>

<p align="center">
  A complete development environment for Windows.<br />
  Write, build, run and package applications in 17 languages from one IDE.
</p>

<p align="center">
  <a href="https://github.com/sustawsenttechnologies/.code/releases/latest"><img src="https://img.shields.io/github/v/release/sustawsenttechnologies/.code?label=release" alt="Latest release" /></a>
  <a href="https://github.com/sustawsenttechnologies/.code/releases/tag/lts-18.1.23.1"><img src="https://img.shields.io/github/v/release/sustawsenttechnologies/.code?filter=lts-*&label=LTS&color=1b3a60" alt="Latest LTS release" /></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0a72c2" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET-8-512bd4" alt=".NET 8" />
</p>

<p align="center">
  <img src="assets/screenshots/run.gif" width="720" alt="Building and running a project in .code 18" /><br />
  <sub>Open a project, press F5: .code 18 builds it with the language's own toolchain and runs it.</sub>
</p>

---

## Two editions

.code 18 comes in two editions. Both are free, open source and complete: the same editor, the same 17 languages and the same
compilers. They differ in how they are serviced.

<table>
  <tr>
    <th width="50%">.code 18</th>
    <th width="50%">.code 18 LTS (Long-Term Support)</th>
  </tr>
  <tr>
    <td align="center"><img src="assets/screenshots/start.png" width="400" alt="Start page of .code 18" /></td>
    <td align="center"><img src="assets/screenshots/lts-start.png" width="400" alt="Start page of .code 18 LTS" /></td>
  </tr>
  <tr>
    <td>For general use. New features arrive continuously, as soon as they are ready.</td>
    <td>For computers and environments where features and functionality must not change over time.</td>
  </tr>
  <tr>
    <td align="center"><a href="https://github.com/sustawsenttechnologies/.code/releases/latest"><img src="https://img.shields.io/badge/Download-.code%2018-0a72c2?style=for-the-badge" alt="Download .code 18" /></a></td>
    <td align="center"><a href="https://github.com/sustawsenttechnologies/.code/releases/tag/lts-18.1.23.1"><img src="https://img.shields.io/badge/Download-.code%2018%20LTS-1b3a60?style=for-the-badge" alt="Download .code 18 LTS" /></a></td>
  </tr>
</table>

| | .code 18 | .code 18 LTS |
|---|---|---|
| **New features** | In every release | Only in a new version of LTS, which is optional |
| **Security updates and fixes** | Yes, together with new features | Yes, without new features, until the end of support of each version |
| **Extensions** | Git, HTTP Client, Markdown Preview and every new one | The same three, and three that only LTS has |
| **Runs on** | .NET 8 | .NET 11 |
| **Setup** | `Code18Setup.exe` | `Code18LTSSetup.exe` |
| **Updates from** | Releases tagged `v<version>` | Releases tagged `lts-<version>` |
| **Source** | Branch `main` | Branch [`lts`](https://github.com/sustawsenttechnologies/.code/tree/lts) |
| **.code 18 Build Tools** (`dotcode`) | Shared by both editions | Shared by both editions |

### Only in LTS

| Extension | What it does |
|---|---|
| **Dependency Security** | Finds known vulnerabilities in the packages of a project, shows the version that fixes them, and writes a report and an SBOM |
| **Support Dates** | Shows until when the languages, runtimes and frameworks of a project get security fixes, and which version to move to |
| **Secret Scan** | Finds passwords, private keys and access tokens in the files of a project before they reach a repository |

<p align="center">
  <img src="assets/screenshots/lts-extensions.png" width="640" alt="Extensions window of .code 18 LTS with the extensions only LTS has" />
</p>

### Side by side

Both editions can be installed on one computer at the same time. They are separate products: each has its own Setup, folder,
settings, extensions and updates, and neither is turned into the other.

- **Updates never mix.** Each edition finds and installs only its own releases.
- **Files.** Both are in *Open with* and in the right-click menu of Explorer. The edition installed first stays the default
  program for `.code`, `.code18` and `.txt18` files; when it is uninstalled, the other one takes over.
- **Languages and tools.** Each edition installs its own. With *Keep the languages and tools* in the uninstaller, the next
  installation takes them over without downloading them again.
- **Shared.** Local History and .code 18 Build Tools, which use the languages of .code 18, or the ones of LTS when only LTS is
  installed.

Every version of LTS has its own end of support, listed in the
[support roadmap](https://github.com/sustawsenttechnologies/.code/tree/lts#lifecycle). More about LTS is in the
[README of its branch](https://github.com/sustawsenttechnologies/.code/tree/lts#readme).

## Overview

.code 18 brings the tools of a modern development workflow into a single, consistent environment. Projects are built
with each language's own compiler and produce ordinary program files, so what you build in .code 18 runs anywhere the
language normally runs. When a single file is more convenient, the same project can also be packed into a `.code` or
`.code18` program that starts with a double-click.

### Highlights

- **One IDE, 17 languages.** C#, F#, Visual Basic, C, C++, Rust, Go, Zig, Swift, JavaScript, TypeScript, Python,
  Java, Kotlin, PHP, Ruby and Dart, plus Electron, Deno and Bun.
- **Native builds.** Every project is compiled by its official toolchain into `bin\<configuration>`; nothing is
  emulated or reinterpreted.
- **Professional editor.** Monaco, the editor behind Visual Studio Code, with syntax highlighting, code completion
  and a dockable window layout.
- **Terminal in the editor.** View > Terminal (Ctrl+`) opens real PowerShell, Command Prompt and Git Bash sessions as
  tabs, in the project folder, with every installed language and the MSVC C++ tools ready on PATH. It follows the
  window theme (Aero, Aero Dark) and the editor theme.
- **Extensions.** Git, an HTTP client and a live Markdown preview, installed from Extensions > Manage Extensions
  (Ctrl+Shift+X), and anything others make: commands, panels, colour themes, snippets and languages. Each one runs
  isolated and asks for the access it needs. [`extensions/README.md`](extensions/README.md) shows how to write one.
- **.code 18 Build Tools.** An optional, separate package for building .code 18 projects without the editor (build
  servers, CI, scripts): the `dotcode` command line and a Command Prompt and PowerShell with every installed language.
  Installed only when you select it in Setup > Languages and tools.
- **Managed toolchains.** Setup downloads compilers and runtimes directly from their publishers, keeps them in one
  place and detects toolchains that are already installed.
- **Project templates.** Ready-to-run templates for console, desktop (Windows Forms, WPF) and web projects.
- **Built-in documentation.** Step-by-step instructions for each language and tool, available inside the IDE.
- **Single-file programs.** Optional `.code` (smallest size) and `.code18` (fastest start-up) packages, built in the
  editor or, with .code 18 Build Tools, with `dotcode build` and `dotcode run`.
- **.txt18 text documents.** The .code 18 text format: UTF-8 text with its own icon, opened by .code 18 with a
  double-click, created from New in Explorer, searchable by content and shown in the preview pane.
- **Window and editor themes.** Aero (Liquid Glass) and Aero Dark for the whole window, including menus, panels,
  tabs and scroll bars, plus light and dark editor themes. Everything switches live under Settings > Themes, with a
  preview of each theme.
- **Consistent dialogs.** Settings, New Project, message boxes and every other window share the editor's frame and
  follow the selected theme.
- **Always up to date.** Setup checks for new releases and installs them in place, and the IDE shows what changed
  after an update.
- **Localized.** 21 interface languages with regional variants (Swedish, Norwegian and Danish are still incomplete). English, Polish, Spanish and French are complete.
  The Instructions pages are complete in 13 languages: English, Polish, German, Spanish, French, Italian, Portuguese,
  Dutch, Turkish, Russian, Japanese, Chinese and Korean.
- **Help translate.** Translations are made on GitHub: [TRANSLATING.md](TRANSLATING.md) lists every language with its
  progress and an edit link for each file. Settings > Language > Help Translate opens it.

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
  <tr>
    <td><img src="assets/screenshots/aero-dark.png" width="400" alt="Aero Dark window theme with the dark editor" /></td>
    <td><img src="assets/screenshots/themes.png" width="400" alt="Themes page in Settings" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Aero Dark window theme with the dark editor</sub></td>
    <td align="center"><sub>Settings > Themes: window and editor themes with live previews</sub></td>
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

1. Download **`Code18Setup.exe`** from the [latest release](https://github.com/sustawsenttechnologies/.code/releases/latest), or `Code18LTSSetup.exe`
   from the newest [LTS release](https://github.com/sustawsenttechnologies/.code/releases/tag/lts-18.1.23.1). [Two editions](#two-editions) shows the difference.
2. Run it and follow the steps: display language, installation, then the languages and tools you want to use.

That is all: the installer contains the complete environment, nothing has to be built.
If the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) is missing, Windows offers to install it.

To update, open **.code 18 Setup** (in the Start menu, or search for it) and choose **Update**. Setup finds the newest release, downloads it and installs it.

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
| `/update` | Look for a newer release and install it |
| `/repair` | Check the installed files and put back what is missing or changed |
| `/uninstall` | Remove .code 18 |
| `/keeplanguages` | With `/uninstall`: keep the installed languages and tools for the next installation |

</details>

#### What Setup changes on your computer

Setup shows each step while it works, and **Uninstall** removes all of it again.

| Change | Where |
|---|---|
| Program files | `%LOCALAPPDATA%\Programs\code18` (or the folder you choose; `Program Files` with `/allusers`) |
| Languages and tools you select | The `Toolchains` folder of the installation; .NET and the Visual Studio Build Tools use their own Microsoft installers |
| Shortcuts | Start menu (*.code 18* and *.code 18 Setup*) and, unless you choose `/nodesktop`, the desktop |
| File types | `.code`, `.code18` and `.txt18` open in .code 18. For other developer files .code 18 is added to *Open with* and to the right-click menu (*Open in .code 18*); it becomes their default program only where no other program is set, and never replaces one |
| Uninstall entry | *Settings > Apps* (Windows) with Modify and Uninstall |
| .code 18 Build Tools, only when you select them | `Program Files\.code 18 Build Tools`, their `bin` folder on the system PATH, the system variable `DOTCODE_BUILDTOOLS`, a Start menu folder and their own uninstall entry. Removing them takes all of it away |

Setup installs no services, drivers, browser extensions or background tasks, and changes no security settings.

When you uninstall, **Keep the languages and tools** leaves everything Setup installed in Languages and tools on the
computer. The next installation of .code 18, in any folder, takes them over: they are ready at once and nothing is
downloaded again. Without that option, Uninstall removes them too.

### .code 18 Build Tools and the dotcode command

.code 18 Build Tools are not part of the editor and are never installed with it. Select them in Setup > Languages and
tools (first card, under *.code 18*); they install for all users with one administrator prompt. Setup downloads them
from GitHub Packages (`ghcr.io/sustawsenttechnologies/code18-buildtools`), not from the releases.

Once they are installed, the command works in every new PowerShell, Command Prompt, Windows Terminal and Git Bash
window, and in the terminal of the editor. Before that, none of these names exist on the computer.

| Command | Runs |
|---|---|
| `dotcode`, `.code` | The newest .code version installed on the computer |
| `dotcode18`, `.code18` | Exactly .code 18, also when a later version is installed next to it |

`dotcode help` lists every command and `dotcode help <command>` shows its options and examples.

| Group | Commands |
|---|---|
| Projects | `new`, `init`, `build`, `rebuild`, `clean`, `detect`, `watch`, `test`, `fmt`, `lint` |
| .code and .code18 programs | `run`, `info`, `inspect`, `unpack`, `verify`, `diff` |
| Source code | `stats`, `tree`, `todo`, `deps`, `encoding` |
| Languages and environment | `toolchains`, `config`, `versions`, `doctor`, `which`, `path`, `exec`, `shell`, `env`, `buildtools` |
| Extensions for the editor | `extension` (`new`, `validate`, `pack`, `list`, `source`, `index`) |
| Releases | `pack`, `checksum`, `version`, `changelog` |
| Tools | `binary`, `error`, `serve`, `bench`, `history`, `completion`, `help` |

```powershell
dotcode new rust "Hello World"          # a project from a template of the editor
dotcode build "Hello World"              # a .code18 program; --native for the language's own build
dotcode build . --all --changed          # every project of a folder, several at once, without the unchanged ones
dotcode watch . --run                    # build and start again on every change
dotcode test                             # the test runner of the project's language
dotcode inspect app.code18               # what is inside a program
dotcode doctor                           # check Build Tools, languages, PATH and Windows settings
dotcode toolchains update                # new versions of the installed languages; --check only reports
dotcode config export                    # the installed languages as a file, for the next computer
dotcode binary app.exe                   # processor, protection and missing DLLs of any EXE or DLL
dotcode error 0xC0000135                 # what an error code or the exit code of a crash means
dotcode exec --msvc cl /EHsc main.cpp    # any tool with every installed language ready; --arch x86 or arm64
dotcode version bump patch               # one version number in every manifest
dotcode completion powershell | Out-String | Invoke-Expression
```

The Start menu folder *.code 18 Build Tools* has a Command Prompt and a PowerShell with every installed language ready.

A script prepares its own window with `call "%ProgramFiles%\.code 18 Build Tools\dotcodevars.cmd"` (or
`dotcodevars.ps1`). To remove them, use *Settings > Apps* or `dotcode buildtools uninstall`.

**The same tools on every computer.** `dotcode config export --project .` writes the languages a project needs, with their
versions, to `.dotcodeconfig`. Keep the file with the project: `dotcode config install` installs and updates what is missing
on another computer or a build server, and `dotcode config check` only reports it.

**Without the internet.** `dotcode toolchains download go node -o D:\layout` collects languages in a folder on a computer that
has a connection. `dotcode toolchains install --from D:\layout` installs them on one that has none. Every package is checked
against its SHA-256. Rust and MSVC need the internet, because their own installers download the rest.

**Updates.** Setup > Update brings installed Build Tools to the new version together with the editor, and updates
them on their own when only a new Build Tools package was published. Without the editor (build servers, CI),
`dotcode buildtools update` does the same; `--check` only reports. Each version has its own folder
(`versions\<version>-<package hash>`): an update unpacks the new one next to the one in use and switches to it, so
open windows keep working with their version and new windows get the new one. The previous version stays:
`dotcode buildtools versions` lists them and `dotcode buildtools use <version>` switches back.

### Option 2: Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and Git.

```powershell
git clone https://github.com/sustawsenttechnologies/.code.git
cd .code
dotnet build Code18.sln
```

To create your own installer, publish the Setup project. It builds the IDE, embeds it and writes
`dist\Code18Setup.exe`. `tools\pack-buildtools.ps1` makes the .code 18 Build Tools package:

```powershell
dotnet publish src/Code18.Installer -c Release
```

In Visual Studio, open `Code18.sln`, right-click **Code18.Installer** and choose **Publish**.

`Build.cmd` does all of it from the current files in one go: it closes .code 18 (the editor asks about unsaved
files) and builds the editor and Setup and the .code 18 Build Tools package. When .code 18 is installed on the
computer, the new editor and Setup go over it in the same folder (no languages, tools or Build Tools) and the editor
starts again. When it is not, the new Setup opens and you go through it and choose what to install, as a user does. A
development Setup installs Build Tools from the package next to it when you select them. Only the newest build stays in
`builds`:

```powershell
.\Build.cmd          # build, then update the installed .code 18, or open the new Setup when there is none
.\Build.cmd setup    # build only, Setup is not opened: builds\Code18Setup-<version>-dev-<date>.exe and code18-buildtools-<version>.zip
```

## Repository layout

| Path | Contents |
|---|---|
| `src/Code18.IDE` | The development environment: editor, docking, projects, templates, documentation |
| `src/Code18.Compiler` | Project builders for every supported language |
| `src/Code18.Toolchains` | Toolchain catalog, detection and installation |
| `src/Code18.Runtime`, `src/Code18.Runtime.Core` | Program execution for `.code` / `.code18` packages |
| `src/Code18.Format` | The `.code` / `.code18` container format |
| `src/Code18.Installer` | Setup, updates and repair |
| `src/Code18.IDE/Extensions` | Running extensions: isolated pages, permissions and the API (`wwwroot/extension/api.js`) |
| `extensions` | The extension list, the extensions of .code 18 and how to write one |
| `src/Code18.IDE/Terminal` | The Terminal panel: shells in Windows pseudo consoles (ConPTY), drawn by xterm.js |
| `src/Code18.Cli` | `dotcode`, the command line of .code 18 Build Tools (`build`, `run`, `doctor`, `extension`, `buildtools update` and more) |
| `buildtools` | `dotcodevars.cmd` and `dotcodevars.ps1` of .code 18 Build Tools |
| `src/Code18.Branding` | Liquid Glass theme, icons, logos and localization |
| `src/Code18.IDE/Themes` | Aero and Aero Dark window themes |
| `languages` | Interface language packs |
| `docs` | Language and tool instructions shown in the IDE |
| `tools` | Build scripts, the Build Tools packer and language-table generators |

## Commit attribution

When `sustaw-s-ent[bot]` co-authors a change, add this trailer to the commit message, after a blank line:

```text
Co-authored-by: sustaw-s-ent[bot] <368602306+sustaw-s-ent[bot]@users.noreply.github.com>
```

GitHub reads co-authors from commit messages, not source files. See
[GitHub's co-author documentation](https://docs.github.com/en/pull-requests/committing-changes-to-your-project/creating-and-editing-commits/creating-a-commit-with-multiple-authors).

## Releases

Releases are built and published automatically by GitHub Actions when the version in `Directory.Build.props`
changes. Every release is tagged `v<version>` and contains `Code18Setup.exe`; the same run publishes the .code 18
Build Tools package of that version to GitHub Packages. Each release is built from the source
code in this repository at the tagged commit; nothing is added by hand.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by
[SignPath Foundation](https://signpath.org).

.code 18 is applying for free code signing for open source projects. Until signing is in place, releases are
published unsigned and Windows may show *Unknown publisher*.

**What is signed.** Only files built from the source code in this repository: `Code18Setup.exe` and the .code 18
programs and libraries it installs (`Code18.IDE.exe`, `Code18.Runtime.exe` and the `Code18.*.dll` libraries), and in
.code 18 Build Tools `dotcode.exe` (also as `.code.exe`, `dotcode18.exe` and `.code18.exe`).
Third-party libraries (AvalonDock, WPF UI, the WebView2 SDK and others listed in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)) are included as published by their authors and are never signed
with the .code 18 certificate. Every signed file carries the product name `.code 18` and the release version.

**How a release is signed.** GitHub Actions builds the release from the tagged commit ([release workflow](.github/workflows/release.yml)).
The build is sent to SignPath for signing, and each signing request is approved by hand before the release is
published.

**Team roles.** .code 18 is maintained by one person, who holds every role:

| Role | Members |
|---|---|
| Committers and reviewers | [Maintainer](https://github.com/sustawsenttechnologies) |
| Approvers | [Maintainer](https://github.com/sustawsenttechnologies) |

Changes from other people (pull requests) are reviewed by the maintainer before they are merged. Multi-factor
authentication is required for the maintainer's GitHub and SignPath accounts.

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the user
or the person installing or operating it.

.code 18 has no telemetry, no usage statistics, no crash reporting, no user accounts and no product keys. The
following connections are made only when you ask for them:

| When | Connects to | Purpose |
|---|---|---|
| You install or update languages and tools in Setup | The publisher of each tool (for example nodejs.org, python.org, go.dev, static.rust-lang.org) and `api.github.com` for tools published on GitHub | Find the current version and download it |
| You select or update .code 18 Build Tools in Setup, or run `dotcode buildtools update` | `ghcr.io` (GitHub Packages of this repository) | Find and download the package |
| You run `dotcode toolchains` with `resolve`, `install`, `update` or `download`, or `dotcode config install` | The publisher of each tool, as in Setup; an update of Python also contacts the package index `pip` uses | Find the current version and download it; put the packages of `pip` back |
| You open Extensions in .code 18 or install one | `raw.githubusercontent.com` (the extension list of this repository) and the download address of the extension you install | Read the list, show the logos and download the extension |
| You use an extension that has access to the internet | The addresses that extension was allowed when you installed it | What the extension does, for example sending your request in HTTP Client |
| You choose Update in Setup, Check for updates in .code 18, or open Repair | `github.com`, `api.github.com` and `raw.githubusercontent.com` (this repository) | Find a newer release, download it and show its release notes |
| You click a link in Instructions or Settings | The linked website, in your browser | Open the page |

These requests contain only what any download needs: the address of the file, your IP address and the program name
(`code18-setup`, `code18` or `dotcode`). Nothing about you, your computer or your projects is sent. The services involved have their own
privacy policies: [GitHub](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement),
[Microsoft](https://privacy.microsoft.com/privacystatement) (.NET, Visual Studio Build Tools and the Microsoft Edge
WebView2 runtime that shows the code editor) and the publishers of the tools you choose to install.

The code editor (Monaco) and the terminal (xterm.js) are included in every release. Only a build from source without the downloaded editor files
loads Monaco from [jsDelivr](https://www.jsdelivr.com/terms/privacy-policy-jsdelivr-net).

## License

.code 18 is free and open source software under the [MIT License](LICENSE.txt). Both [editions](#two-editions)
are free of charge and need no product key, including for commercial use. All of the source
code is in this repository. Third-party components keep their own
licenses; they are listed with their full license texts in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) and in
.code 18 under Settings > Product information > Licenses. To report a security problem, see [SECURITY.md](SECURITY.md).

**About the name.** *Sustaw's Ent. Technologies* is the name of this project and of its GitHub account. It is not a
company, partnership or any other legal entity. .code 18 is developed and maintained by one private individual. The
copyright holder named in the license is ".code 18 Authors", meaning everyone who has contributed to .code 18.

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
Polish, German, Spanish, French, Italian, Portuguese, Dutch, Turkish, Russian, Japanese, Chinese and Korean. Swedish,
Norwegian and Danish show the English pages until they are translated. Regional variants use the folder of their base
language.

### Adding or translating a language

1. Copy `languages/en-US.json` to `languages/<code>.json` and set `meta.code`, `meta.name` and `meta.englishName`.
2. Translate the values in `strings`. Keep placeholders such as `{0}` and the plural forms (`.one`, `.other`) intact.
3. For a regional variant, set `meta.base` to the parent pack and list only the differences.
4. Optionally translate `docs/instructions/en/*.md` into `docs/instructions/<two-letter code>`. Keep `{{placeholders}}`,
   `code18:` links and code blocks unchanged.
5. Add the code to the list in `src/Code18.Branding/Loc.cs` and open a pull request.

To translate in the browser, see [TRANSLATING.md](TRANSLATING.md): it lists every language with its progress and opens
each file in the GitHub editor, which makes the pull request for you.

### Settings: Language, Themes and Updates

Settings has three pages next to the product page. **Themes** chooses the window theme (Aero or Aero Dark) and the
editor theme (Aero Dark is a beta); each option shows a small preview, and the change applies at once without a restart. **Language** shows the current language, every available and planned
language, and tiles that open Setup on the language page or the translation guide on GitHub. **Updates** shows the
installed version and tiles that check for updates, open the release notes or modify the installation. Updating always
runs through Setup, the same as Help > Check for updates.

### System requirements

Windows 10 or later, 64-bit. The program itself needs no network access; the internet is used only by Setup when you
install languages and tools or check for updates.

---

<sub>Language names and logos are trademarks of their respective owners.</sub>
