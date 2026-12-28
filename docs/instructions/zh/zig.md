# Zig

Zig 是一种通用的系统语言和工具链。它的编译器可以生成 Zig 代码，也能为任意目标编译 C 和 C++，因此 .code 18 LTS 将它作为 C 和 C++ 项目的第三选择。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Zig**。.code 18 LTS 会从 ziglang.org 下载适用于 Windows x64 的最新稳定版（约 95 MB）并解压到上面显示的文件夹中。

## 创建项目

[创建 Zig 可执行文件](code18:new/zig-console)。模板只包含一个 `main.zig` 文件，它使用 `std.debug.print` 输出问候语。

Zig 尚未达到 1.0 版本，标准库会随版本变化。模板只使用多个版本以来未变的函数。

## 生成和运行

按 <kbd>F5</kbd>。

* **没有 `build.zig` 时**，.code 18 LTS 会编译 `main.zig`（或 `src\main.zig`，或当前打开的文件）：

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **有 `build.zig` 时**，.code 18 LTS 会运行 `zig build -Doptimize=ReleaseSmall`，并打包生成脚本安装的可执行文件。生成脚本必须调用 `b.installArtifact(exe)`。

Debug 配置使用 `-O Debug`，保留安全检查和调试信息。

## 使用 Zig 生成 C 和 C++

未安装 MSVC 和 Clang 时，C 和 C++ 项目会使用 `zig cc` 和 `zig c++` 为 `x86_64-windows-gnu` 目标编译。适用于所有 C 和 C++ 生成的选项请参阅 [MSVC Build Tools](code18:topic/msvc)。

## 在其他计算机上运行

Zig 程序是本机可执行文件。另一台计算机只需要 Redistributable。

## 疑难解答

**zig build 没有安装可执行文件。**
在 `build.zig` 的 `build` 函数中添加 `b.installArtifact(exe);`。

**旧教程中的代码无法编译。**
请查看你的 Zig 版本（{{version}}）的发行说明。标准库中的名称（例如 I/O 函数）会随版本变化。

## 了解详细信息

* [Zig 文档](https://ziglang.org/documentation/master/)
* [Zig 标准库](https://ziglang.org/documentation/master/std/)
* [学习 Zig](https://ziglang.org/learn/)
