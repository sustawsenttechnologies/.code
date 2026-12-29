# .code 18 Build Tools

.code 18 Build Tools 无需编辑器即可构建和运行 .code 18 项目。其中包含 `dotcode` 编译器，以及两个已准备好所有已安装语言的命令行。Build Tools 为所有用户安装在 `C:\Program Files\.code 18 Build Tools`。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装和更新

选择此页顶部的 **安装**，或在 **工具 > 语言和工具** 中勾选 **.code 18 Build Tools**。Setup 的 **语言和工具** 页面也提供它们。

发布更新的版本后，**语言和工具** 会在已安装版本旁边显示它。在命令行中：

```
dotcode buildtools status
dotcode buildtools update
```

可以同时安装多个版本：`dotcode buildtools use <版本>` 在它们之间切换。

## 开始菜单

开始菜单中的 **.code 18 Build Tools** 文件夹有两个快捷方式：

| 快捷方式 | 打开的内容 |
|---|---|
| **.code 18 Build Tools Command Prompt** | 所有已安装语言都在 `PATH` 中的命令提示符。 |
| **.code 18 Build Tools PowerShell** | 所有已安装语言都在 `PATH` 中的 PowerShell。 |

## 常用命令

| 命令 | 作用 |
|---|---|
| `help` | 列出所有命令。`help <命令>` 显示其选项和示例。 |
| `new <模板> <名称>` | 从模板创建项目。 |
| `build` | 构建当前文件夹中的项目。`build --code` 还会将其打包为 `.code` 文件。 |
| `build --all` | 构建文件夹及其子文件夹中的所有项目，可同时构建多个。`--changed` 会跳过没有变化的项目。 |
| `run <程序>` | 在此窗口中运行 `.code` 或 `.code18` 程序。 |
| `watch --run` | 每当文件更改时重新构建并运行项目。 |
| `doctor` | 检查 Build Tools、每种语言、`PATH` 和 Windows 设置，并说明需要修复的内容。 |
| `versions` | 显示所有已安装语言及其版本。 |
| `toolchains update` | 更新由 .code 18 安装的语言。`--check` 只显示有哪些新版本。 |
| `config export` | 将已安装的语言保存到 `.dotcodeconfig`。`config install` 可用该文件配置另一台计算机。 |
| `binary <file>` | 显示 EXE 或 DLL 的内容以及缺少哪些 DLL。 |

## 删除 Build Tools

在 Windows 设置的 **应用和功能** 中删除 **.code 18 Build Tools**，或输入 `dotcode buildtools uninstall`。.code 18 安装的语言会保留。

如果开始菜单中缺少 Build Tools 的快捷方式，请在 .code 18 Setup 中运行 **修复**。
