# TypeScript

TypeScript 为 JavaScript 添加静态类型。.code 18 LTS 使用本机 TypeScript 编译器将 TypeScript 编译为 JavaScript，并用 Node.js 运行结果。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **TypeScript**。.code 18 LTS 会从 npm 下载编译器的本机 Windows 版本（约 12 MB），并安装用于运行程序的 [Node.js](code18:topic/node)。

## 创建项目

[创建 TypeScript 应用](code18:new/typescript-console)。模板包含：

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` 开启 `strict` 模式，目标为 ES2022，使用 Node.js 模块解析，并将 `rootDir` 设置为 `src`。

## 生成和运行

按 <kbd>F5</kbd>。

* **有 `tsconfig.json` 时**，.code 18 LTS 会运行 `tsc -p tsconfig.json`，并将 JavaScript 写入容器。程序从 `src\main.ts`、`src\index.ts`、`main.ts`、`index.ts` 或当前打开的文件开始。
* **没有 `tsconfig.json` 时**，当前打开的文件会使用 `--strict --target es2022 --module nodenext` 编译。

类型错误会连同代码（例如 `TS2322`）显示在 **错误列表** 中，并停止生成。

> **注意** 如果文件夹中还有 `package.json`，则会作为 [Node.js](code18:topic/node) 项目生成。请添加运行 `tsc` 的 `build` 脚本，并将 `main` 设置为编译后的文件。

## 在其他计算机上运行

容器包含 JavaScript，运行它的计算机需要 **Node.js**。首次需要时，Redistributable 会提示安装。

## 疑难解答

**Cannot find name 'process' or 'require'.**
在包含 `package.json` 的项目中安装 Node.js 类型定义（`npm install --save-dev @types/node`），或通过 `import` 使用 `node:` 模块。

**TS5110: Option 'module' must be set to 'NodeNext'.**
在 `tsconfig.json` 中将 `module` 和 `moduleResolution` 都设置为 `nodenext`。

## 了解详细信息

* [TypeScript 手册](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig 参考](https://www.typescriptlang.org/tsconfig/)
* [在 Node.js 中使用 TypeScript](https://nodejs.org/learn/typescript/introduction)
