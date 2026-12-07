# Changelog

Each release of .code 18 is listed here. The section of a version is published with its GitHub release and shown by Setup under "What's new".

## 18.1.20

- .code 18 now knows 1,456 developer file types, from C, Python, Rust and Markdown to niche languages such as Gleam, Odin, Mojo and Zig (the list GitHub uses, from GitHub Linguist). After installation it is offered in "Open with" for all of them and colours them in the editor where a grammar exists; it never takes over a file type that already has a default program.
- Explorer has "Open in .code 18" with the .code 18 icon on those files, on folders and on the empty area of a folder. The command is translated into all 29 languages of .code 18, including the ones not translated yet, and follows the display language the next time .code 18 starts.
- Files opened from Explorer go to the .code 18 window that is already open instead of starting a new one; a folder opens in a window of its own.
- Repair checks and restores "Open with" and the Explorer commands; uninstalling removes them.
- The built-in translation editor was removed. Settings > Language > Help Translate now opens TRANSLATING.md on GitHub: every language with its progress, an edit link for each file (GitHub makes the pull request) and a form to ask for a new language.
- Setup shows Fix installation next to Update when .code 18 is installed; it opens the Repair page.
- Aero Dark is marked as a beta: a ribbon on its tile in Settings > Themes and "Beta" next to it in View > Window theme.
- Build.cmd builds a development Setup into the builds folder without publishing it, with a menu and a step-by-step progress view; a Git hook refuses secrets, licences and build output in commits.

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
