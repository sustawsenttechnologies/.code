# Electron

Electron 使用 HTML、CSS 和 JavaScript 构建桌面应用程序。每个应用程序运行一个 Node.js 主进程和一个或多个 Chromium 窗口。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Electron**。.code 18 LTS 会从 GitHub 下载适用于 Windows x64 的最新稳定版 Electron（约 115 MB）。生成项目还需要用于 `npm` 的 [Node.js](code18:topic/node)，请一并选择。

项目不会下载自己的 Electron 副本。生成期间 .code 18 LTS 会设置 `ELECTRON_SKIP_BINARY_DOWNLOAD=1`，程序使用此处安装的 Electron 运行。

## 创建项目

[创建 Electron 应用](code18:new/electron-app)。模板包含：

| 文件 | 用途 |
|---|---|
| `package.json` | 名称、版本和 `"main": "main.js"`。在 `devDependencies` 下列出 `electron`。 |
| `main.js` | 主进程。创建窗口，并在最后一个窗口关闭时退出。 |
| `preload.js` | 通过 `contextBridge` 将 Electron、Chromium 和 Node.js 的版本号传给页面。 |
| `index.html`、`styles.css`、`renderer.js` | 窗口中显示的页面。 |

窗口保留 Electron 的默认设置：上下文隔离已开启，Node.js 集成已关闭，`index.html` 设置了 Content Security Policy。请保留这些设置。页面只应通过 `preload.js` 公开的函数访问 Node.js。

## 生成和运行

按 <kbd>F5</kbd>。当 `package.json` 在 `dependencies` 或 `devDependencies` 中列出 `electron` 时，文件夹会作为 Electron 项目生成。.code 18 LTS 会：

1. 如果 `package.json` 有 `build` 脚本，则运行 `npm run build`。
2. 使用 `node --check` 检查每个 JavaScript 文件的语法。
3. 将项目复制到容器中，不包括 `node_modules`。
4. 使用 `npm install --omit=dev` 安装生产依赖项。

应用程序会打开自己的窗口。主进程中通过 `console.log` 写入的消息显示在 **输出** 窗口中。要查看页面中的消息，请从主进程打开开发者工具：

```js
window.webContents.openDevTools();
```

## 在其他计算机上运行

运行容器的计算机需要 **Electron**。首次需要时，Redistributable 会提示安装，该计算机上的所有 Electron 程序共享同一副本。因此每个程序都很小：模板生成的容器只有几 KB。

## 疑难解答

**窗口为空白。**
请检查 `window.loadFile(...)` 中的路径。路径相对于包含 `package.json` 的文件夹。

**页面中出现 require is not defined。**
这是上下文隔离下的预期行为。请将 Node.js 代码移到 `main.js` 或 `preload.js`，并通过 `contextBridge` 调用。

## 了解详细信息

* [Electron 文档](https://www.electronjs.org/docs/latest/)
* [进程模型](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [安全检查清单](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron API](https://www.electronjs.org/docs/latest/api/app)
