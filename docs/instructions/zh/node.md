# Node.js

Node.js 在浏览器之外运行 JavaScript。.code 18 LTS 用它检查和运行 JavaScript 程序、运行 `npm`，并将其作为 TypeScript 程序的运行时。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Node.js**。.code 18 LTS 会从 nodejs.org 下载适用于 Windows x64 的当前 LTS 版本（约 34 MB）并解压到上面显示的文件夹中。包含 `npm`。

`PATH` 中的 Node.js 安装会被检测到并使用。

## 创建项目

[创建 Node.js 应用](code18:new/node-console)。模板包含：

```
package.json
index.js
.gitignore
```

`index.js` 使用 `node:readline/promises` 询问名字并输出回复。

## 生成和运行

按 <kbd>F5</kbd>。对于包含 `package.json` 的文件夹，.code 18 LTS 会：

1. 如果 `package.json` 有 `build` 脚本，则运行 `npm install` 和 `npm run build`。
2. 使用 `node --check` 检查每个 `.js`、`.mjs` 和 `.cjs` 文件的语法。
3. 将项目文件复制到容器中。跳过 `node_modules`，保留 `dist`、`build` 和 `out` 文件夹。
4. 运行 `npm install --omit=dev`，只包含生产依赖项。

程序从 `package.json` 的 `main` 字段或 `index.js` 开始。

语法错误显示在 **错误列表** 中。未处理的运行时异常会链接到堆栈跟踪中的文件和行。

> **注意** 包含 `bunfig.toml` 或 `bun.lock` 的文件夹会作为 [Bun](code18:topic/bun) 项目生成，包含 `deno.json` 的文件夹会作为 [Deno](code18:topic/deno) 项目生成。

## 在其他计算机上运行

运行容器的计算机需要 **Node.js**。首次需要时，Redistributable 会提示安装。

## 疑难解答

**npm install 因网络错误而失败。**
npm 从 registry.npmjs.org 下载包。请检查网络连接和代理设置，然后重新生成。

**Cannot find module.**
请将包添加到 `package.json` 的 `dependencies`，而不是 `devDependencies`。开发依赖项不会包含在容器中。

## 了解详细信息

* [Node.js 文档](https://nodejs.org/docs/latest/api/)
* [学习 Node.js](https://nodejs.org/learn)
* [npm 文档](https://docs.npmjs.com)
* [JavaScript 参考 (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
