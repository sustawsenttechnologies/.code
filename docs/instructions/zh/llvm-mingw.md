# LLVM / Clang (MinGW)

llvm-mingw 是适用于 Windows 的完整 C 和 C++ 工具链，基于 Clang、LLD 以及 MinGW-w64 的头文件和库。它不需要 Visual Studio 组件，因此是在 .code 18 LTS 中生成 C 和 C++ 程序的最快方式。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **LLVM / Clang (MinGW)**。.code 18 LTS 会下载最新的 x86-64 版本（约 175 MB）并解压到上面显示的文件夹中。不会在系统范围内安装任何内容。

## 创建项目

| 模板 | 内容 |
|---|---|
| [控制台应用 (C++)](code18:new/cpp-console) | 读取一行并输出回复的 `main.cpp` |
| [Windows 桌面应用 (C++)](code18:new/cpp-win32) | 包含 `wWinMain`、窗口类和消息循环的 `main.cpp` |
| [控制台应用 (C)](code18:new/c-console) | `main.c` |

## 生成和运行

按 <kbd>F5</kbd>。未安装 [MSVC Build Tools](code18:topic/msvc) 时，.code 18 LTS 会用 Clang 编译项目文件夹中的所有 `.c` 和 `.cpp` 文件：

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++ 文件按 C++20 编译，C 文件按 C17 编译。
* `-static` 会将 C 和 C++ 运行时包含在程序中，因此不依赖 MinGW DLL。
* 包含 `WinMain` 或 `wWinMain` 的程序使用 `-mwindows` 链接。`wWinMain` 和 `wmain` 会添加 `-municode`。
* 常用 Windows 库（`user32`、`gdi32`、`comctl32`、`comdlg32`、`shell32`、`ole32`、`advapi32`、`uuid`）会自动链接。
* Debug 配置使用 `-g` 代替 `-O2`。

警告和错误会连同文件、行和列显示在 **错误列表** 中。

如果同时安装了 MSVC，.code 18 LTS 会使用 MSVC。如果希望由 Clang 生成项目，请在 **工具 > 语言和工具** 中删除 MSVC。

## 在其他计算机上运行

程序是不需要额外 DLL 的本机 Windows 可执行文件。另一台计算机只需要 Redistributable。

## 疑难解答

**对 Windows 函数的 undefined reference。**
请使用 Clang 能识别的 pragma 链接库，或包含声明该函数的头文件。例如，`PlaySound` 需要 `#pragma comment(lib, "winmm")`。

**fatal error: 'file.h' file not found.**
将头文件保存在项目文件夹中，并使用相对路径包含它们。

## 了解详细信息

* [Clang 文档](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++ 参考](https://en.cppreference.com)
