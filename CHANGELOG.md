# Changelog

Each release of .code 18 is listed here. The section of a version is published with its GitHub release and shown by Setup under "What's new".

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

- .code and .code18 files open in .code 18 again, without the Redistributable. Packing now stores the project's source code in the file, and opening it unpacks the source as a project that can be edited and built again. The Inspector still shows the container. Build > Include Source Code in .code Files (or c18c build --no-source) turns this off.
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
