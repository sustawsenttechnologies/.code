# Electron

Electron builds desktop applications with HTML, CSS and JavaScript. Each application runs a Node.js main process and one or more Chromium windows.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Electron**. .code 18 LTS downloads the latest stable Electron release for Windows x64 from GitHub (about 115 MB). Building a project also needs [Node.js](code18:topic/node) for `npm`, so select it as well.

Projects do not download their own copy of Electron. During builds, .code 18 LTS sets `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, and programs run with the Electron installed here.

## Create a project

[Create an Electron app](code18:new/electron-app). The template contains:

| File | Purpose |
|---|---|
| `package.json` | Name, version and `"main": "main.js"`. Lists `electron` in `devDependencies`. |
| `main.js` | Main process. Creates the window and quits when the last window closes. |
| `preload.js` | Passes the Electron, Chromium and Node.js version numbers to the page with `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | The page shown in the window. |

The window keeps the Electron defaults: context isolation is on and Node.js integration is off, and `index.html` sets a Content Security Policy. Keep these settings. The page should reach Node.js only through functions that `preload.js` exposes.

## Build and run

Press <kbd>F5</kbd>. A folder is built as an Electron project when `package.json` lists `electron` in `dependencies` or `devDependencies`. .code 18 LTS:

1. Runs `npm run build` if `package.json` has a `build` script.
2. Checks the syntax of every JavaScript file with `node --check`.
3. Copies the project into the container, without `node_modules`.
4. Installs production dependencies with `npm install --omit=dev`.

The application opens its own window. Messages written with `console.log` in the main process appear in the Output window. To see messages from the page, open the developer tools from the main process:

```js
window.webContents.openDevTools();
```

## Run on other computers

The container needs **Electron** on the computer that runs it. The Redistributable offers to install it the first time it is needed, and every Electron program on that computer shares the same copy. This keeps each program small: the template packs into a container of a few kilobytes.

## Troubleshooting

**The window is blank.**
Check the path in `window.loadFile(...)`. Paths are relative to the folder that contains `package.json`.

**require is not defined in the page.**
This is expected with context isolation. Move the Node.js code into `main.js` or `preload.js` and call it through `contextBridge`.

## Learn more

* [Electron documentation](https://www.electronjs.org/docs/latest/)
* [Process model](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Security checklist](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron API](https://www.electronjs.org/docs/latest/api/app)
