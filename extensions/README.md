# Extensions for .code 18 LTS

The list behind **Extensions > Manage Extensions** in the .code 18 LTS editor (branch `lts`), its extensions and how to write
your own. The regular .code 18 reads the list of the branch `main` instead.

| Folder | Content |
|---|---|
| `index.json` | The list the editor reads; written by `dotcode extension index extensions` |
| `official` | Source of the extensions of .code 18: Git, HTTP Client, Markdown Preview, and only for LTS (`code18.lts-*`): Dependency Security, Support Dates, Secret Scan |
| `files`, `logos` | Their packages and logos (`tools/pack-extensions.ps1`) |
| `manifests` | One file per extension made by others |

## Writing an extension

```
dotcode extension new me.my-extension     a small working example
dotcode extension validate my-extension   every problem at once
dotcode extension pack my-extension       me.my-extension-1.0.0.code18ext
```

`dotcode` comes with .code 18 Build Tools. Install the file with **Extensions > Manage Extensions > Install from
file**; installing it again replaces it, without restarting the editor.

### extension.json

```json
{
  "id": "me.my-extension",
  "name": "My Extension",
  "version": "1.0.0",
  "publisher": "Me",
  "description": "What it does, in one sentence.",
  "category": "Tools",
  "tags": ["example"],
  "license": "MIT",
  "logo": "logo.png",
  "icon": "Info",
  "minVersion": "18.1.22",
  "main": "main.js",
  "startup": "project",
  "permissions": ["editor", "project.read"],
  "l10n": "l10n",
  "contributes": {
    "panel": { "title": "My Extension", "place": "side" },
    "commands": [{ "id": "go", "title": "%go%", "icon": "Run", "key": "Ctrl+Alt+J", "menu": ["editor", "explorer"], "when": ["python", ".md"] }],
    "themes": [{ "id": "night", "name": "Night", "base": "dark", "file": "night.json" }],
    "snippets": [{ "language": "python", "file": "python.json" }],
    "languages": [{ "id": "mylang", "name": "My Language", "extensions": [".my"], "file": "mylang.json" }]
  }
}
```

| Field | Meaning |
|---|---|
| `id` | `publisher.name` in lower-case letters, digits and `-`; it never changes |
| `minVersion` | The oldest .code 18 it works with. Older ones are offered the last version made for them, or do not list the extension |
| `category` | Source control, Security (only in LTS), Tools, Languages, Themes, Snippets, Formatting, Web, Documents or Other |
| `logo` | Your own PNG (128 x 128) for the Extensions window |
| `icon` | An icon of the editor for the menu and the panel tab: `NewFile`, `TextFile`, `CodeFile`, `Folder`, `OpenFolder`, `Save`, `SaveAll`, `Undo`, `Redo`, `Cut`, `Copy`, `Paste`, `Run`, `Build`, `Stop`, `Find`, `Output`, `Terminal`, `Error`, `Warning`, `Info`, `ErrorList`, `SolutionExplorer`, `Inspector`, `Settings`, `Help`, `Refresh`, `Close` |
| `startup` | `editor`: runs from the start; `project`: when a folder is open; left out: on first use |
| `l10n` | Folder with `en.json`, `pl.json` ...: `%key%` in this file and `code18.t('key')` use them; `name` and `description` are shown in the Extensions window |
| `place` | `side` (next to the project explorer) or `bottom` (next to Output) |
| `menu`, `when` | Right-click menus the command is also in, and the languages or file types it is shown for |
| `key` | A shortcut; the editor's own shortcuts cannot be replaced |

Themes are `{ "colors": { "editor.background": "#0b2239" }, "rules": [{ "token": "keyword", "foreground": "ffb454" }] }`
on top of the light or dark theme. Snippets have the format of Visual Studio Code. A language file has a Monarch
`grammar` and a `configuration` of the Monaco editor. An extension with only these needs no script and no permissions.

### Permissions

The page of an extension has an origin of its own, no network and no access to the computer. The API checks every call.
The user sees the permissions before installing; ask only for what you use.

| Permission | Allows |
|---|---|
| `editor` | Read and change the open file, react to changes and to saving |
| `project.read` | List and read files of the open project |
| `project.write` | Write files of the open project (never `.git`) |
| `network:api.example.com`, `network:*.example.com`, `network:*` | `code18.http.request` to these hosts |
| `run:git` | Run this program; it is looked for on PATH and in the installed languages, never in the project |
| `clipboard` | Copy text |
| `edition:lts` | Not a right but a mark: the extension is only for .code 18 LTS. The regular .code 18 refuses to install it, and the list shows it as *Only for LTS* |

### The API

`main.js` is a module; its page is the panel. Buttons, fields, lists and scroll bars get the look of .code 18 (Aero and
Aero Dark) by themselves: use plain HTML elements, `class="accent"` or `"tool"` on buttons, and `bar`, `tabs`, `group`,
`row`, `scroll`, `pad`, `empty`, `muted` for the rest. The colours are CSS variables such as `var(--text)`.

| Call | |
|---|---|
| `code18.commands.register(id, fn)` | Runs `fn({ path, isFolder })` for a command of `extension.json` |
| `code18.editor.getDocument()` | `{ path, relative, name, language, text, selection, line, column }` or `null` |
| `code18.editor.setText(text)`, `replaceSelection(text)` | One step for Undo |
| `code18.editor.open(path, line, column)`, `openText(text, language)` | A project file, or a new unsaved one |
| `code18.editor.showDiff({ key, title, left, right, language })` | A comparison in a tab |
| `code18.editor.onDidChange(fn)`, `onDidActivate(fn)`, `onDidSave(fn)` | Events |
| `code18.editor.onWillSave((doc) => text)` | A formatter; needs `startup` |
| `code18.project.root`, `files()`, `readText(path)`, `readBase64(path)`, `writeText(path, text)`, `onDidOpen(fn)`, `onDidChange(fn)` | The open folder; paths are relative to it |
| `code18.process.run(program, args, { input, timeout, cwd })` | `{ found, code, stdout, stderr }`; arguments are passed as they are, without a shell |
| `code18.http.request({ method, url, headers, body, timeout })` | `{ status, statusText, headers, body, binary, ms, size, url }` |
| `code18.storage.get(key, fallback)`, `set(key, value)` | Kept on this computer until the extension is removed; not for passwords |
| `code18.ui.message(text, kind)`, `confirm(text)`, `status(text)`, `statusBar(text, tooltip, command)`, `output(text)`, `openLink(url)` | Messages, the status bar, Output |
| `code18.panel.show()`, `onDidShow(fn)` | The panel |
| `code18.icon(name, size)`, `code18.t(key, ...values)`, `code18.theme`, `code18.onThemeChange(fn)`, `code18.language` | Icons of the editor, texts, theme, display language |

Every call returns a promise and fails with an error when a permission is missing. Errors appear in Output.

## Adding an extension to the list

1. Publish the `.code18ext` file at an https address that keeps it, for example in a GitHub release.
2. Add `manifests/<id>.json` and, when it has one, `logos/<id>.png`:

```json
{
  "id": "me.my-extension",
  "name": "My Extension",
  "publisher": "Me",
  "description": "What it does, in one sentence.",
  "category": "Tools",
  "tags": ["example"],
  "license": "MIT",
  "homepage": "https://github.com/me/my-extension",
  "logo": "logos/me.my-extension.png",
  "versions": [
    { "version": "1.0.0", "minVersion": "18.1.22", "url": "https://github.com/me/my-extension/releases/download/v1.0.0/me.my-extension-1.0.0.code18ext", "sha256": "...", "size": 12345 }
  ]
}
```

3. Run `dotcode extension index extensions` and open a pull request. `dotcode extension pack` prints the SHA-256.

Between its very large updates LTS gets no other new extensions than the ones made for it, so this list takes only extensions with
`edition:lts` and security fixes of the ones that are in it. Everything else belongs in the
[list of the regular .code 18](https://github.com/sustawsenttechnologies/.code/tree/main/extensions). An extension reaches every
.code 18 LTS as soon as it is in this list; no new release is needed. Keep `minVersion` at the oldest LTS version it works with.

A new version is a new entry in `versions` with its own file. Older entries and their files stay: an older .code 18 keeps
using the newest one it supports. Extensions that hide what they do, ask for access they do
not need or copy someone else's work are not added.
