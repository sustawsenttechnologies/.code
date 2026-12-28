# MSVC Build Tools

MSVC 是 Microsoft 的 C 和 C++ 编译器，附带链接器和 Windows SDK。.code 18 LTS 用它生成 C 和 C++ 程序，包括 Win32 桌面应用程序。安装 MSVC 后，Rust 也会使用 MSVC 链接器，而 [Swift](code18:topic/swift) 需要它来链接程序。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **MSVC Build Tools**。.code 18 LTS 会启动 Visual Studio 安装程序，并安装 **使用 C++ 的桌面开发** 工作负载和推荐组件。

* 下载约 2.6 GB，占用磁盘约 7 GB。
* Build Tools 会为所有用户安装。Windows 会请求管理员权限。
* Build Tools 受 Visual Studio 许可条款约束，需在 Visual Studio 安装程序中接受。

如果已安装带 C++ 工作负载的 Visual Studio 2017 或更高版本，会检测并使用其编译器。

> **提示** 如果只需生成小型 C 或 C++ 程序，[LLVM / Clang (MinGW)](code18:topic/llvm-mingw) 的下载要小得多，并且可以生成相同的模板。

## 创建项目

| 模板 | 内容 |
|---|---|
| [控制台应用 (C++)](code18:new/cpp-console) | 读取一行并输出回复的 `main.cpp` |
| [Windows 桌面应用 (C++)](code18:new/cpp-win32) | 包含 `wWinMain`、窗口类和消息循环的 `main.cpp` |
| [控制台应用 (C)](code18:new/c-console) | `main.c` |

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会将项目文件夹及其子文件夹中的所有 `.c` 和 `.cpp` 文件编译为一个程序：

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++ 文件按 C++20 编译，C 文件按 C17 编译。源文件按 UTF-8 读取。
* C 运行时以静态方式链接（`/MT`），因此程序不需要 Visual C++ 可再发行组件。
* 包含 `WinMain` 或 `wWinMain` 的程序会链接为 Windows 应用程序（`/SUBSYSTEM:WINDOWS`）。`wWinMain` 和 `wmain` 还会定义 `UNICODE` 和 `_UNICODE`。
* `user32`、`gdi32`、`comctl32`、`comdlg32`、`shell32`、`ole32`、`advapi32` 和 `uuid` 会自动链接。
* Debug 配置使用 `/Od /Zi`。

`C2065` 等编译器错误和 `LNK2019` 等链接器错误会显示在 **错误列表** 中。

安装了多个 C 和 C++ 编译器时，.code 18 LTS 依次使用 MSVC、Clang、Zig。

## 在其他计算机上运行

程序是包含 C 运行时的本机 Windows 可执行文件。另一台计算机只需要 Redistributable。

## 疑难解答

**LNK2019: unresolved external symbol.**
函数已声明，但未在任何源文件中定义，或位于未链接的库中。对于其他 Windows 库，请添加 `#pragma comment(lib, "name.lib")` 行。

**C1083: Cannot open include file.**
头文件必须位于项目文件夹或 Windows SDK 中。在 `#include "..."` 中使用相对于源文件的路径。

**程序输出乱码。**
请将源文件保存为 UTF-8（.code 18 LTS 的默认设置），并在输出非 ASCII 文本前调用 `SetConsoleOutputCP(CP_UTF8)`。

## 了解详细信息

* [Visual Studio 中的 C++](https://learn.microsoft.com/cpp/)
* [C 语言参考](https://learn.microsoft.com/cpp/c-language/)
* [Win32 桌面编程](https://learn.microsoft.com/windows/win32/)
* [编译器选项](https://learn.microsoft.com/cpp/build/reference/compiler-options)
