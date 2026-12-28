# Bun

Bun 将 JavaScript 和 TypeScript 运行时、包管理器和打包工具集成在一个可执行文件中。它直接运行 TypeScript，启动迅速。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Bun**。.code 18 LTS 会从 GitHub 下载适用于 Windows x64 的最新版本（约 45 MB），并使用发布的 SHA-256 校验和进行验证。

## 创建项目

[创建 Bun 应用](code18:new/bun-app)。模板包含：

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` 将文件夹标记为 Bun 项目。没有它时，包含 `package.json` 的文件夹会作为 [Node.js](code18:topic/node) 项目生成。

## 生成和运行

按 <kbd>F5</kbd>。包含 `bunfig.toml`、`bun.lock` 或 `bun.lockb` 的文件夹会作为 Bun 项目生成。.code 18 LTS 会：

1. 运行 `bun build <entry> --target=bun`，报告语法错误和导入错误。生成的包会被丢弃。
2. 将项目文件复制到容器中。
3. 如果 `package.json` 中有生产依赖项，则使用 `bun install --production` 安装。

入口文件是当前打开的文件、`package.json` 中的 `module` 或 `main` 字段，或 `index.ts`。程序使用 `bun run <entry>` 运行。

## 在其他计算机上运行

运行容器的计算机需要 **Bun**。首次需要时，Redistributable 会提示安装。

## 了解详细信息

* [Bun 文档](https://bun.sh/docs)
* [Bun API](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
