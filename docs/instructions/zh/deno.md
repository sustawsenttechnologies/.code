# Deno

Deno 是内置类型检查、格式化和测试功能的 JavaScript 和 TypeScript 运行时。它直接运行 TypeScript，无需单独的编译步骤。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Deno**。.code 18 LTS 会从 GitHub 下载适用于 Windows x64 的最新版本（约 45 MB），并使用发布的 SHA-256 校验和进行验证。

## 创建项目

[创建 Deno 应用](code18:new/deno-app)。模板包含 `deno.json` 和 `main.ts`，后者使用 `prompt()` 询问名字并输出回复。

使用说明符从 JSR 或 npm 导入包，例如：

```ts
import { assertEquals } from "jsr:@std/assert";
```

## 生成和运行

按 <kbd>F5</kbd>。包含 `deno.json` 或 `deno.jsonc` 的文件夹会作为 Deno 项目生成。.code 18 LTS 会：

1. 对入口文件运行 `deno check`，报告类型错误。
2. 将项目文件复制到容器中。

入口文件是当前打开的文件，或 `main.ts`、`mod.ts`、`src\main.ts`、`main.js` 中第一个存在的文件。

类型错误会连同代码和位置显示在 **错误列表** 中。

> **重要** 程序使用 `deno run -A` 运行，会获得所有权限（文件、网络、环境和子进程）。请只运行来自可信来源的容器。

## 在其他计算机上运行

运行容器的计算机需要 **Deno**。首次需要时，Redistributable 会提示安装。远程导入会在首次运行时下载并缓存。

## 了解详细信息

* [Deno 文档](https://docs.deno.com)
* [Deno 标准库 (JSR)](https://jsr.io/@std)
* [权限](https://docs.deno.com/runtime/fundamentals/security/)
