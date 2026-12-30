# Changelog

Each release of .code 18 is listed here. The section of a version is published with its GitHub release and shown by Setup under "What's new".

## 18.1.25

This release is a security update. The whole of .code 18 was reviewed for security, which led to the fixes below. No misuse of these problems is known. Installing this version is recommended for everyone.

### Security

- Setup and updates are better protected against files that other programs put in their place, also in an installation for all users.
- An update, and every language Setup or `dotcode` downloads, is installed only after its checksum or the signature of its publisher was checked.
- `.code` and `.code18` files that are damaged or were manipulated are handled safely.
- The code editor, Terminal and Instructions are closed off from the internet and from other pages.
- The editor asks before Git works in a repository whose own settings or hooks start other programs. Cloned repositories normally have none.
- DOMPurify, a component of the code editor, was updated from 3.1.7 to 3.5.2 because of known vulnerabilities.
- `dotcode serve` keeps `.git` and `.env` files to itself and does not let other websites use its files.
- `dotcode` shows texts from files of others without control characters, and never starts a program from the current folder by its name alone.

## 18.1.24

This release lets both editions, .code 18 and .code 18 LTS, live on one computer at the same time.

### Setup

- .code 18 and .code 18 LTS can be installed side by side. Each has its own folder, settings, extensions, shortcuts and entry in the installed apps.
- Updates never mix: each edition finds, downloads and installs only its own releases. The two remain separate products, and neither is turned into the other.
- Both editions are in "Open with" and in the right-click menu of Explorer. The one installed first stays the default program for `.code`, `.code18` and `.txt18` files. When it is uninstalled, the other one takes over.
- Uninstalling one edition leaves the other complete, with its languages. Swift, which is installed once for both, is removed together with the last edition that uses it.
- .code 18 Build Tools are shared. They use the languages of .code 18, and the ones of LTS when only LTS is installed.

### .code 18 Build Tools

- `dotcode build --all` builds every project of a folder, several at the same time. `--changed` leaves out projects that have not changed since the last build, and `--dry-run` only lists them. Projects that share files are built one after another.
- `dotcode toolchains update` updates the languages installed by .code 18; `--check` only reports. Packages of `pip`, `php.ini` and what `rustup` and `cargo` installed are kept, and a language that is in use is left alone.
- `dotcode config export` saves the installed languages, or the ones a project needs, to `.dotcodeconfig`. `dotcode config install` sets up another computer or a build server from it, and `dotcode config check` shows what is missing.
- `dotcode toolchains download` collects languages in a folder, and `dotcode toolchains install --from` installs them on a computer without the internet.
- `dotcode binary` shows what is inside an EXE or DLL: processor, protection, imports, exports, and the DLLs that are missing. The MSVC tools are not needed.
- `dotcode error` explains error codes of Windows and the exit codes of crashed programs.
- `dotcode exec` and `dotcode shell` have `--arch x64`, `x86` and `arm64` for the MSVC C++ tools.
- `dotcode versions` and `dotcode toolchains list` have `--json` for scripts.
- Installing a language again replaces it in one step. An installation that fails no longer leaves half of it behind.

## 18.1.23

This release fixes uninstalling .code 18, clears the computer of the retired `dotcode package` command and brings everyone the extensions for the editor, which 18.1.22 got after it was first published.

### Setup

- Uninstall no longer stops halfway. When another program protected the registry key of a file type (Unity does it for `.unity`) or held a folder for a moment, Setup gave up: the shortcuts and languages were gone, but .code 18 still counted as installed and a new Setup offered only Repair. Every step now goes on by itself, folders in use are deleted as soon as they are free, and the reasons are in `%TEMP%\code18-setup.log`.
- What an interrupted uninstall left behind is not taken for an installed .code 18 any more: Setup offers a normal installation.
- Repair uses the files of the Setup it runs from when that is the installed version. It works without a connection and never puts an older build back.

### Extensions

- Git, HTTP Client, Markdown Preview and extensions made by others, in Extensions > Manage Extensions (Ctrl+Shift+X). Each one shows what it needs before it is installed and runs isolated from the editor.
- New extensions appear in every .code 18 that has extensions, without an update of .code 18. Each version of an extension names the oldest .code 18 it works with: an older .code 18 gets the last version made for it and is not shown extensions it does not support.
- An entry of the list that this .code 18 cannot read no longer hides the others.

### Editor

- Open File shows all files from the start, so `.txt`, `.md` and everything else is there without changing the file type. Quick Launch lists every file of the project too.
- Every file opens, whatever its extension. A type .code 18 does not know opens as plain text. A file that is not text, or is larger than 20 MB, is shown as read-only text, so saving cannot damage it.
- Files keep their encoding and line ends when they are saved. Text files in an older Windows encoding show their letters correctly.
- Files that another program is writing to, such as logs, open too.

### dotcode package is gone

- The `package` command of dotcode, which the first builds of 18.1.22 had, disappears from the whole computer by itself. Installing, updating and repairing .code 18 also clears .code 18 Build Tools of it, without a choice: Build Tools that still have the command are updated in the same go, and older versions kept next to the new one that have it are deleted, also while one of them is running.
- The programs it installed go with their commands, shortcuts and PATH entries, for every user of the computer. dotcode and the editor also remove what they find for the user who starts them, so Build Tools without the editor are cleaned too.
- When there is no connection to download the new Build Tools, Repair says so and the next installation, update or repair tries again.

## 18.1.22

This release adds a terminal in the editor, .code 18 Build Tools with the dotcode command line of more than 35 commands, extensions for the editor with Git, an HTTP client and a Markdown preview, Local History for every saved file and Swift as a new language. Uninstall can keep the installed languages and tools for the next installation.

### Terminal and .code 18 Build Tools

- Terminal in the editor (View > Terminal, Ctrl+`): real PowerShell, Command Prompt and Git Bash sessions in Windows pseudo consoles, shown with colours, links and full-screen programs. Several sessions run side by side as tabs with a close button, as the document tabs (Ctrl+Shift+` opens another); the panel follows the light or dark editor theme. Each starts in the project folder with every installed language and the MSVC C++ tools ready on PATH; dotcode is there only when .code 18 Build Tools are installed. "Open terminal here" in the project tree now opens it in the editor. The terminal has its own icon (a dark shell window), apart from the blue Output window.
- New: .code 18 Build Tools, for building .code 18 projects without the editor (build servers, CI, scripts). They hold the dotcode compiler, which needs no .NET on the computer, and a command line where every installed language is ready, the MSVC C++ tools included. Setup > Languages and tools offers them first, under .code 18, and installs them for all users into Program Files, like MSVC Build Tools. They put dotcode on the system PATH, so it works in every PowerShell, Command Prompt and Windows Terminal window, and nowhere before they are installed; the editor does not bring its own copy. The Start menu gets a Command Prompt and a PowerShell for them, and Windows' installed apps an entry that removes them with their PATH entry (dotcode buildtools uninstall). Scripts prepare their own window with `call "%ProgramFiles%\.code 18 Build Tools\dotcodevars.cmd"`. The package is published to GitHub Packages (ghcr.io/sustawsenttechnologies/code18-buildtools), apart from the releases, so it is downloaded only when it is selected. Repair checks their files, entries, shortcuts and PATH entry. Instructions show their logo also before they are installed.
- The command line is called `dotcode`; `.code` is the same command. Both run the newest .code version installed on the computer, while `dotcode18` and `.code18` always run version 18, so a project can stay on 18 when a later version is installed next to it. All four come with .code 18 Build Tools and work in PowerShell, Command Prompt, Windows Terminal and Git Bash. New commands: `dotcode --version`, `dotcode env` (the variables of the Build Tools command line) and `dotcode buildtools uninstall`.
- `dotcode help` lists the commands in groups, and `dotcode help <command>` shows the options and examples of each one. A mistyped command gets a suggestion, and every command checks its options.
- Projects: `new` creates a project from any template of the editor, `init` adds a `.gitignore` and an `.editorconfig` for its language, `rebuild` and `clean` remove what a build left behind, `detect` shows how a project is recognised and which languages it needs, and `build --native` runs only the language's own build.
- `watch` builds again on every change of a project, and with `--run` starts the new program each time.
- `test`, `fmt` and `lint` run the test runner, formatter and analyser of the project's language: dotnet, cargo, go, zig, swift, dart, deno, bun, npm, Maven and Gradle, pytest, ruff, clang-format, PHP and Ruby.
- Programs: `inspect` describes a .code or .code18 program and what takes its space, `unpack` writes out its files, `verify` checks every section and `diff` compares two builds.
- Source code: `stats` counts lines of code, comments and blank lines for over 50 languages, `tree` draws the folder tree without build output, `todo` lists `TODO` and `FIXME` notes, `deps` lists the dependencies of every project file and `encoding` shows and converts text encodings and line endings.
- Environment: `doctor` checks Build Tools, every language, PATH and Windows settings, `versions` lists the installed languages, `which` and `path` show what a command runs, `exec` runs any tool with every language ready (`--msvc` adds the C++ tools) and `shell` opens such a command line in the same window.
- Releases: `pack` makes a zip that is the same byte for byte for the same sources, `checksum` writes and checks SHA-256 lists, `version` shows or changes the version in every manifest at once and `changelog` prints the notes of one version.
- `dotcode buildtools update --from <zip>` installs a Build Tools package that is not published; Build.cmd uses it to bring installed Build Tools to the new build.
- Removed: the `package` command of dotcode and its community list, which the first builds of 18.1.22 had. Setup deletes the programs it installed (`%LOCALAPPDATA%\code18\Packages`) and their PATH entry when it installs, updates or repairs .code 18. Tools such as ripgrep or fd can be installed with winget.
- `dotcode build` builds the project in the current folder when no folder is given, as `rebuild`, `clean` and `watch` already did.
- Build Tools update: `dotcode buildtools update` downloads the newest version from GitHub Packages (SHA-256 checked) and installs it with one administrator prompt, or in place in an administrator command line (CI); `--check` only reports. Every version gets its own folder and an update switches to the new one, so open windows keep working with their version and new windows get the new one; nothing has to be closed. A package published again under the same version is found as an update too. `dotcode buildtools versions` lists the installed versions, `use <version>` switches back and `status` shows the version in use.
- Long steps show a spinner, and downloads and toolchain installs show a progress bar. Output sent to a file or a pipe stays plain text.
- Tools: `serve` serves a folder on localhost, `bench` times a command over many runs, `history` reads and restores the versions Local History kept, and `completion powershell` completes commands and options with Tab.

### Extensions

- Extensions for the editor. Extensions > Manage Extensions (Ctrl+Shift+X) lists them with their logos, a search box and filters for installed ones, updates and categories. Install, update, turn off and remove take effect at once, without restarting .code 18. An extension can add commands to the menus and right-click menus with shortcuts, a panel that docks like the others, texts in the status bar, colour themes, snippets, languages and a formatter that runs on save.
- Three extensions of .code 18: Git (changes, staging, commits, branches, pull, push, history and side-by-side comparison, with the branch in the status bar), HTTP Client (requests from a panel or from `.http` files, with saved requests and variables) and Markdown Preview (the page as it will look, updated while you type). They speak 13 languages.
- Each extension runs in an isolated page and has no access to files, programs or the internet of its own. What it needs (the open file, the project, addresses on the internet, named programs) is shown before it is installed, and an update that wants more asks again. An extension that hangs or fails does not stop the editor or the other extensions.
- Extensions come from the list on GitHub, checked by their SHA-256, or from a `.code18ext` file. Anyone can add one with a pull request: `extensions/README.md` describes the format and the API, and `dotcode extension new`, `validate` and `pack` make a working example and the file to install.
- Instructions has a page about extensions in 13 languages, and Repair in Setup checks installed extensions, writes a damaged list again and removes leftovers.

### Local History

- Local History: every time a file is saved, .code 18 keeps its version on this computer. File > Local History (Ctrl+Alt+H), the editor's right-click menu and the file menu in Solution Explorer open the versions of the file, grouped by day, with the lines added and removed in each one.
- The Local History window compares a version with the current text or with the version before it, side by side or in one column, in the editor's own engine with syntax colours. It can show only the changed parts, jumps between changes, copies a version and restores it with one click; the replaced text stays in the history and Ctrl+Z in the editor brings it back.
- Search in versions (Ctrl+F) shows only the versions whose text contains what you type, so a deleted function or setting is found in seconds. F7 and Shift+F7 jump between changes.
- Versions can get a name (F2 or the right-click menu); named versions are never removed by the clean-up. A version can also be saved as a separate file or deleted on its own.
- Restore Deleted Files, in the menu of a folder in Solution Explorer, lists the files deleted from that folder that Local History still keeps and brings them back, also when their folder was deleted too.
- The state of a file when it is opened and versions changed outside .code 18 are kept too, Save As takes the history along to the new name, and Auto Save merges its versions into one every few minutes. Saves are kept in the order they happened, two open copies of .code 18 do not get in each other's way, and the lines added and removed are counted once at save, so the window opens at once even with hundreds of versions.
- Settings > Local History turns it on or off, keeps versions for 7, 30 or 90 days or a year, limits the space (100 MB to 1 GB, oldest versions go first), shows the folder and how much it uses, and clears it.
- Setup's Repair also checks the Local History store and rebuilds a damaged list of versions from the version files, without deleting any version.

### Swift

- Swift: Tools > Languages and Tools installs the latest Swift from swift.org for your user account, with MSVC Build Tools first when they are missing. A Swift installed earlier is found and used, and when Swift is updated outside .code 18 the newer version is picked up.
- Two Swift templates in New Project: Console App (main.swift, built with swiftc) and Swift Package (Package.swift and Sources, built with the Swift Package Manager). F5 builds a package with swift build, or all .swift files in a folder with swiftc, starting in main.swift or the type marked `@main`.
- Swift programs take the Swift runtime libraries they use (swiftCore, Foundation and others) into the container, so they run on a computer without Swift with only the Redistributable.
- Swift compiler errors appear in the Error List with line and column, and a fatal error at run time (an index out of range, a failed unwrap, fatalError) is linked to the line that caused it.
- .swift files and Package.swift show the Swift logo in Explorer and Solution Explorer, open in .code 18 and are coloured in the editor; the .build and .swiftpm folders are hidden from Solution Explorer and left out of builds. Swift packages also build in folders whose path has letters such as ą or ń.
- Instructions has a Swift page, and Setup's Repair checks a Swift installed by .code 18.

### Editor

- Tool windows can always be brought back. After Hide, Floating or Dock as tabbed document, View showed nothing again once every window of a group was gone, and documents could no longer open. View now puts each window back in its own place in the fixed order (Output first, then Error List, Find Results and Terminal), not at the end. A floating window or a window docked as a document that is closed goes back to its bar by itself, with the same content (a running terminal keeps running), and Dock in its menu does the same. Auto Hide is gone. New: View > Reset window layout puts every tool window and document back where it is when .code 18 starts.
- Instructions are complete in 13 languages: every language and tool page is now also in German, Italian, Portuguese, Dutch, Turkish, Russian, Japanese, Chinese and Korean, with the menu names of each display language. Swedish, Norwegian and Danish still show the English pages.
- Aero Dark frames the code like Aero: a band in the glass of the selected tab runs around the editor, and the curved selected tab joins it.
- Settings > About no longer lists the programs included in the product.
- Instructions has a .code 18 Build Tools page in 13 languages: installation and updates, the Start menu shortcuts, the dotcode commands used most and removal.
- The Terminal panel no longer names .code 18 Build Tools in its first line (PowerShell, Command Prompt and Git Bash): it shows .code 18 and its version, the shell and the languages, also when Build Tools are not installed.

### Setup

- Setup > Update also finds pre-releases (the versions marked experimental in this changelog). They are shown with a Pre-Release mark and a notice that they are not yet stable, in every display language, and when a newer stable version exists too, one click switches to it.
- A toolchain can be selected together with what it needs: selecting Swift without MSVC Build Tools selects them too, and the card shows the install order (MSVC Build Tools first, then Swift). Clearing the requirement clears the toolchains that cannot install without it, and a requirement selected again to reinstall it is still installed first.
- Setup > Languages and tools shows the real state of what a toolchain needs. Swift, TypeScript and Kotlin no longer say they require MSVC Build Tools, Node.js or Java in warning colours when it is already on the computer, also when it was installed outside .code 18; the card says it is there.
- Setup > Languages and tools shows every toolchain found on the computer as installed, with its version, also MSVC Build Tools and others installed outside .code 18. Before, their cards looked not installed (an empty checkbox and "On this computer") right after installing them.
- When the Visual Studio Installer stops, Setup says why (Visual Studio is running, another installation is in progress, no connection, cancelled) instead of showing only its exit code, and a declined administrator prompt is reported as such.
- The first page of Setup notes in small print, in every language, that free code signing is provided by SignPath.io with a certificate by SignPath Foundation, and that SignPath only signs the files.
- Setup > Update also updates .code 18 Build Tools: with a new version of .code 18 they are brought to the same version, and when only a new Build Tools package was published, Update installs it on its own. Their card in Languages and tools shows an available update and can be selected to install it. Repair switches to an installed version when the one in use was deleted.
- Uninstall has a new option, **Keep the languages and tools**, under the option for Setup files. It shows how many languages and tools .code 18 installed and their size. They stay on the computer, and the next installation of .code 18 takes them over in any folder, so they are ready at once without new downloads. `/uninstall /keeplanguages` does the same without a window.
- Repair also takes over languages kept by an uninstall and forgets a note about kept languages that were deleted since.
- A new Setup shows its own texts in the chosen language also when an older installed copy has an older language file.

### Fixes

- Uninstall no longer stops halfway. When another program protected the registry key of a file type (Unity does it for `.unity`) or held a folder for a moment, Setup gave up: the shortcuts and languages were gone, but .code 18 still counted as installed and a new Setup offered only Repair. Every step now goes on by itself, folders in use are deleted as soon as they are free, the reasons are in `%TEMP%\code18-setup.log`, and what an interrupted uninstall leaves behind is not taken for an installed .code 18.
- Repair uses the files of the Setup it runs from when that is the installed version, instead of downloading the release: it works without a connection and never puts an older build back.
- Installed .code 18 Build Tools are always found: besides the registry (64-bit and 32-bit view), Setup, the editor and dotcode now also look at the entry in installed apps, DOTCODE_BUILDTOOLS, every PATH and the default folders, and take the newest version folder when the recorded one is gone. Setup no longer offers to install Build Tools that are already there.
- Setup, Languages and tools and dotcode buildtools update agree on whether Build Tools are up to date: the same version from another source (the package next to a development Setup or the one on GitHub Packages) counts as installed unless it was published after the installed one was installed, and an older version is never offered. Build Tools installed during Setup no longer show up again as not installed or as an update in Languages and tools. A newer build of the same version is shown as such, not as an update to the same number.
- Installing languages no longer fails when the GitHub API has reached its hourly limit (60 requests from one address): LLVM, Electron, Deno, Bun, Ruby, Java and Kotlin then read their release from the GitHub release pages, and a release read once is reused for 15 minutes.
- MSVC Build Tools install again on a computer that already has Visual Studio Build Tools: the Visual Studio Installer refused a second installation and stopped with code 1. Setup now updates the existing Build Tools, waits until the Visual Studio Installer has really finished, and adds the C++ tools only when they are missing, all with one administrator prompt.
- Java and Kotlin programs no longer start their output with "Picked up JAVA_TOOL_OPTIONS": the UTF-8 console settings are passed to the program's own Java command instead.
- A requirement installed outside .code 18 (a JDK in JAVA_HOME, Node.js in Program Files) is used when a new toolchain is checked after installation, so Kotlin and TypeScript no longer fail there.
- The .NET Desktop Runtime installs again: Microsoft ships it without dotnet.exe and the base .NET runtime, so Setup now downloads the .NET Runtime of the same release with it and puts both in one folder.

## 18.1.21 (experimental)

- Output, stdin and the section preview in the Container Inspector follow the editor theme: white with dark text for the light theme, dark only with the dark theme.
- .txt18 icon: ".txt18" in JetBrains Mono Bold inside the frame of the Markdown mark, in the Aero blue of .code 18, on the corner plate where other source files show their language logo.
- JetBrains Mono (SIL Open Font License 1.1) is built into .code 18 for the icon and listed with its license in THIRD-PARTY-NOTICES.txt and under Settings > Product information > Licenses.
- Explorer's New menu names the type with its extension: ".code 18 text document (.txt18)". New files keep the name without it, and earlier installations are updated the next time .code 18 starts or Setup repairs it.
- Setup has a new /autoclose switch: with /passive the result page closes by itself and Setup exits with the result code, so package managers can install .code 18 with a progress window and no clicks.
- winget: the package submitted to the winget catalog (`winget install Code18.Code18`) installs the .NET 8 Desktop Runtime first when it is missing, and tools\new-winget-manifest.ps1 writes the manifests of a published release with its SHA-256 checksum.
- Releases marked experimental in this changelog are published as GitHub pre-releases. Setup > Update only offers regular releases, so an experimental build is installed only when you download it yourself.

## 18.1.20

- .code 18 is completely free and open source: there are no more editions or product keys. Every feature is available to everyone without activation, Settings no longer has Activate or "Your license", and the product page says "License: MIT". Product keys entered in earlier versions are no longer needed.
- .code 18 now knows 1,456 developer file types, from C, Python, Rust and Markdown to niche languages such as Gleam, Odin, Mojo and Zig (the list GitHub uses, from GitHub Linguist). After installation it is offered in "Open with" for all of them and colours them in the editor where a grammar exists; it never takes over a file type that already has a default program.
- 338 more file types get a .code 18 file icon with their real logo, the same as .py: Markdown, JSON, YAML, XML, HTML, CSS, Sass, Shell, PowerShell, Lua, Swift, Scala, Haskell, Elixir, Julia, R, Docker, Terraform, Vue, Svelte, Astro, LaTeX, Jupyter, Arduino, Godot, Git and more (Devicon logos). Explorer shows the icon where no other program is the default; the project tree shows it always.
- Explorer has "Open in .code 18" with the .code 18 icon on those files, on folders and on the empty area of a folder. The command is translated into all 29 languages of .code 18, including the ones not translated yet, and follows the display language the next time .code 18 starts.
- Files opened from Explorer go to the .code 18 window that is already open instead of starting a new one; a folder opens in a window of its own.
- Repair checks and restores "Open with" and the Explorer commands, and .code 18 puts them back by itself when it starts and finds them missing; uninstalling removes them.
- The built-in translation editor was removed. Settings > Language > Help Translate now opens TRANSLATING.md on GitHub: every language with its progress, an edit link for each file (GitHub makes the pull request) and a form to ask for a new language.
- Setup never closes by itself: after installing, updating, repairing or uninstalling it stays on the result page until you close it.
- Setup shows Fix installation next to Update when .code 18 is installed; it opens the Repair page.
- Aero Dark is marked as a beta: a ribbon on its tile in Settings > Themes and "Beta" next to it in View > Window theme.
- The logos of these file types also appear in the editor: in Project Explorer, on the document tabs, in the list of open documents and in the Container Inspector.
- Aero Dark: file icons in the list of open documents (the arrow next to the tabs) are small again instead of full-size pictures, and black logos such as Markdown, Rust, JSON and Bash are drawn light so they stay visible on the dark panels. Switching the window theme updates the icons at once.
- Aero Dark: right-click menus (Project Explorer, document tabs, the panel menus with Float, Dock, Auto Hide and Hide, text boxes) are dark glass menus like the main menu instead of white menus with light text. Lists, drop-down lists, text boxes, check boxes and tool tips in the panels are dark too, with blue hover and selection.
- The menus of document tabs and panels (Close, Close All But This, Float, Dock as Tabbed Document, Auto Hide, New Horizontal Tab Group ...) and the tool tips of the panel buttons are in the display language.
- The right-click menu of the code editor is a .code 18 menu in the display language (Cut, Copy, Paste, Select All Occurrences, Toggle Line Comment, Go to Line, Command Palette), and it closes when you click anywhere else in the window.
- Cut, Copy and Paste in the Edit menu and in the editor's right-click menu work again: they use the Windows clipboard.
- A panel shown from the auto-hide bar (for example Output or Project Explorer) is no longer hidden behind the code editor.
- Aero Dark: the Instructions page and its instructions are dark, and dark logos (Rust, Electron and others) are drawn light on the start page and in Instructions.
- Aero Dark: document tabs have the curved shape of the Aero tabs, in dark-blue glass, with the open document in bright blue glass and bold. The panel tabs (Output, Error List, Find Results, Project Explorer, Container Inspector) show their icons as in Aero.
- The editor colours more file types by their language, for example Dockerfile, TOML, INI, GraphQL and Terraform files.
- README explains how to build .code 18 with Build.cmd and how to help translate it; THIRD-PARTY-NOTICES credits GitHub Linguist (MIT) and the new Devicon logos.
- Languages and tools: every toolchain is checked after installation and is recorded only when it starts; otherwise Setup names the problem (for example a missing Microsoft Visual C++ Redistributable) instead of showing it as installed.
- Rust no longer shows "error: rustup could not choose a version of cargo to run" instead of its version: the version is read with the toolchain's own settings, an error is never shown as a version, and a version recorded wrongly by an earlier build is corrected by itself.
- The start page describes .code 18 as writing, building and running projects in C#, C++, Rust, Go, Python, JavaScript and many other languages.
- Right-clicking the free part of the tab bar opens a menu with New File, Open File, Open Folder, Save All, Close All and Start Page, in Aero and Aero Dark; the tabs keep their own menu.
- New .txt18 file type, the .code 18 text format: UTF-8 text documents with their own icon (the .code 18 page with ".txt18" in the corner). After installation they open in .code 18 with a double-click, Explorer can create them from New > .code 18 text document, Windows Search finds them by their content and the preview pane shows them. In the editor long lines wrap, Open and Save As have a filter for them, and Project Explorer and the tabs show their icon. Explorer shows "Open in .code 18" on them as on the other developer files. Repair checks every part (type, icon file, New menu, search and preview handlers, "Open with") and restores what is missing, .code 18 puts it back by itself when it starts, and uninstalling removes it.
- New interface languages: Svenska, Norsk bokmål and Dansk. Menus, Setup and Settings are translated; other texts are shown in English for now, and Setup marks these languages as an incomplete translation.
- Setup has its own Start menu shortcut, .code 18 Setup, so Windows Search finds it; Repair restores it when it is missing.
- Build.cmd builds a development Setup into the builds folder without publishing it, with a menu and a step-by-step progress view; a Git hook refuses secrets, licences and build output in commits.
- New privacy policy (PRIVACY.txt): .code 18 sends nothing anywhere unless you ask for it, and the file lists every connection it can make (installing tools, checking for updates, links you click). It is installed next to the license, opens from a link in Setup next to the license terms and from Settings > Product information > Licenses, and Repair puts it back when it is missing.
- README has a code signing policy (prepared for free code signing by SignPath Foundation), the privacy policy and a License section. LICENSE.txt explains that "Sustaw's Ent. Technologies" is the project name, not a company, and that .code 18 is maintained by a private individual.
- THIRD-PARTY-NOTICES.txt shows dashes correctly again instead of "â€”", also in Settings > Licenses.
- Security: only the signed-in Windows user can send files to an open .code 18 window, so another account on the same computer can no longer make it open files.
- README lists everything Setup changes on the computer (folders, shortcuts, file types, uninstall entry), and the new SECURITY.md explains how to report a vulnerability privately. Every release lists the SHA-256 checksum of Code18Setup.exe and includes it as Code18Setup.exe.sha256.

## 18.1.19

- Repair now checks every place .code 18 keeps files: the program folder, the Setup backup copy, file types, App Paths, the Start menu shortcut, the Apps & features entry, the HelloGlass sample in Documents, the settings file and the installed languages and tools. Missing items are put back; your own projects and settings are never overwritten.
- Setup keeps a backup copy of itself in %LOCALAPPDATA%\code18\Setup. If both copies are gone, .code 18 downloads Setup of its own version from GitHub, so Repair can always be opened.
- Updates and Repair no longer fail with error 403 when the GitHub API limit is reached; the release is then read from the release page instead.
- The result of Repair stays open and lists what was restored.
- The Installed version row shows the .code 18 Setup logo.
- All new Setup and editor texts are translated into every finished language.

## 18.1.18

- Repair page: the row "Check for updates" is now "Updates" with the information icon of the editor.

## 18.1.17

- The Repair page of Setup is a plain list (product, installed version, folder, updates, size on disk) with the icons of the editor menus, and the "Repair > Finish" step bar of Setup.

## 18.1.16

- Repair is opened only from Settings > Updates > Modify Installation; the Repair button is no longer on the Languages and tools page of Setup.
- The update state on the Repair page uses the line icons of the Settings tiles.
- Settings > Updates no longer has the "How updates work" box.
- README: the Help Translate screenshot was removed.

## 18.1.15

- Setup can repair .code 18: Settings > Updates > Modify Installation opens a chooser with "Add or remove programming languages and tools" and "Repair .code 18 (2018)".
- Repair shows the product, the installed version, whether a newer version exists (and how to update), and the size on disk by part. It downloads the release of the installed version from GitHub, compares every program file and writes back only the missing or changed ones. Projects, settings and installed tools are not touched.
- Minimizing a dialog (Settings, About ...) now minimizes the whole program instead of leaving a frozen window behind.

## 18.1.14

- Opening a .code / .code18 file always leads to code: a file built into a project's bin folder opens that project; a file without stored source (built before 18.1.12) is recovered into a project: Python modules with their functions put back in place, and the script files of other programs. Only compiled programs without source show a message and the Container Inspector.
- The Container Inspector shows the entry section right away instead of an empty preview.
- File > Open .code / .code18 File... lists only .code and .code18 files.
- Quick Launch (Ctrl+Q) is now a search with a result list: menu commands with their place in the menu and shortcut, files of the open project and recent projects. Arrow keys and Enter choose, and ":42" goes to line 42.

## 18.1.13

- Start page: a recent project opens with its main file in a tab next to the start page, and the list shows the project name above its path.
- The start page can be closed only while another tab is open; its close button appears then. When the last tab is closed, the start page returns.

## 18.1.12

- .code and .code18 files open in .code 18 again, without the Redistributable. Packing now stores the project's source code in the file, and opening it unpacks the source as a project that can be edited and built again. The Inspector still shows the container. Build > Include Source Code in .code Files (or dotcode build --no-source) turns this off.
- New file icons: .code (teal) and .code18 (blue) with the .code 18 mark, and a source-file icon for every language with its logo in the corner. Setup registers them; source types become the default only where no other program is set, otherwise .code 18 is offered in Open with.
- Find in Files (Ctrl+Shift+F) with a results pane, and a Task List for TODO, FIXME, HACK, BUG and NOTE comments.
- Edit: Lines (duplicate, move, delete, sort, remove trailing spaces), Outlining (collapse and expand all) and Select All Occurrences.
- View: word wrap (Alt+Z), minimap and zoom (Ctrl++, Ctrl+-, Ctrl+0), remembered between sessions. The editor keeps the current function header visible while scrolling.
- File: Auto Save, and Reopen Files at Start.
- Project Explorer: right-click menu with Open, Set as Startup File, Show in File Explorer, Open Terminal Here and Copy Path.

## 18.1.11

- Aero Dark: the drop-down menus (File, Edit, View and the others) are dark blue, with light text, dark separators and a blue glass highlight.
- README: themes, the Themes page in Settings, Help Translate and new screenshots.

## 18.1.10

- Aero Dark: the Settings menu title and the Build and Run label are light on the dark bars, selected files and list rows use a dark-blue highlight, and the scroll bars are dark.

## 18.1.9

- New window theme Aero Dark: the Liquid Glass of .code 18 in deep blue, for the docking panels, tabs, menu bar, toolbar, panels and the start page. The VS2013 window themes were removed; Aero and Aero Dark remain.
- Settings, Themes: larger previews, and the editor themes are shown with a short Python program in their real colors.
- Message boxes use the glossy icons of the editor and no longer show empty white bars at the right and bottom; the same applies to the other dialogs that size to their content.

## 18.1.8

- Help Translate: the percentage of a language now counts everything in that language, the interface and the Instructions pages, weighted by the length of the English text. Only languages at 100 % are marked as finished.

## 18.1.7

- Settings, message boxes and all dialogs use the window frame of the editor, with the same caption buttons and animations.
- Settings: new Themes page to choose the window theme and the editor theme directly; both are also still in the View menu.
- Help Translate: the language list shows the translated share of every language from 0 to 100 % and marks finished languages; the finished state also covers languages that are not installed.
## 18.1.6

- Release Notes and Help Translate use the same window frame as the editor: the caption buttons sit at the top edge, and opening, closing, minimizing and maximizing are animated the same way.
- Help Translate can be minimized and maximized, and stays open next to the editor.
- Release Notes: the selected version is marked in the list and follows the scrolling, the change texts are black, and the window closes with its X button.
- Help Translate: the language list shows how much of each language is translated, the language names and codes are aligned, and finished languages (interface and Instructions translated) can no longer be edited.

## 18.1.5

- The new .code 18 icon now appears in Windows search as well: Setup removes the old pictures that Windows search keeps in its own icon cache.
- On first start the window theme is Aero (Liquid Glass) and the editor theme is Light.
- Settings > Updates > Release Notes opens every release of .code 18 in its own window, without a browser.
- Settings > Language > Help Translate opens a built-in translation editor: pick a language, translate each text next to the English original, keep a draft on this computer and send it for review as a pull request on GitHub.
- The .code 18 Redistributable is removed. Setup no longer installs it, removes the copy from earlier versions and no longer registers .code and .code18 files.
- Run in Redistributable (Ctrl+F5) is removed from the IDE, and the Redistributable no longer appears in Settings.

## 18.1.4

- The new .code 18 icon now also appears in Windows 10 search: the shortcuts take their icon from the program and Setup restarts the search host so that it drops the cached old picture.

## 18.1.3

- Settings has new Language and Updates pages with tiles; Updates opens Setup like Help > Check for updates.
- 12 new interface languages: Spanish (Spain, Mexico), French (France, Switzerland), Italian, Portuguese (Brazil, Portugal), Dutch, Turkish, Japanese, Chinese (Simplified) and Korean.
- Instructions are translated into Spanish and French, and the overview page into seven more languages.
- The README lists available and planned languages and explains how to add one.

## 18.1.2

- Windows Search, the Start menu and the taskbar show the new .code 18 logo right after installing or updating: Setup refreshes the Windows icon cache.
- .code18 files use the new .code 18 mark in their file icon.

## 18.1.1

- Uninstall now asks what to remove: .code 18 itself, and optionally all .code 18 Setup files on the computer, including copies and older versions in Downloads, Desktop and Documents.
- The list of Setup files found is shown when you point at the option. Only files that really are .code 18 Setup are removed.

## 18.1.0

The first release of the 18.1 generation.

- New update experience in Setup: it searches the latest release on GitHub, shows the installed and the new version, the release date, the download size and what is new, then downloads, verifies and installs the update.
- Help > Check for updates in the IDE opens the updater directly. The Languages and tools page in Setup has a Check for updates link as well.
- Updates keep the installation folder, the display language and the desktop shortcut choice.
- If .code 18 is already up to date, Setup says so and names the release it compared against.

## 18.0.4

- Rust installs again: the downloaded rustup-init keeps its original file name.
- The IDE uses the new .code 18 logo everywhere.
- Removed the administrator note from the tool list; Setup always runs with administrator rights.

## 18.0.3

- New .code 18 logo for the IDE and Setup.

## 18.0.2

- First public release on GitHub.
