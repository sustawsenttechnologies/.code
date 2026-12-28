# MSVC Build Tools

MSVC is the Microsoft C and C++ compiler, linker and Windows SDK. .code 18 LTS uses it to build C and C++ programs, including Win32 desktop applications. Rust also uses the MSVC linker when it is installed, and [Swift](code18:topic/swift) needs it to link its programs.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **MSVC Build Tools**. .code 18 LTS starts the Visual Studio Installer with the **Desktop development with C++** workload and its recommended components.

* The download is about 2.6 GB, and about 7 GB of disk space is used.
* The Build Tools are installed for all users. Windows asks for administrator permission.
* The Build Tools are covered by the Visual Studio license terms. You accept them in the Visual Studio Installer.

If Visual Studio 2017 or later with the C++ workload is already installed, its compiler is detected and used.

> **Tip** If you only need to build small C or C++ programs, [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) is a much smaller download and builds the same templates.

## Create a project

| Template | What you get |
|---|---|
| [Console App (C++)](code18:new/cpp-console) | `main.cpp` that reads a line and writes a reply |
| [Windows Desktop App (C++)](code18:new/cpp-win32) | `main.cpp` with `wWinMain`, a window class and a message loop |
| [Console App (C)](code18:new/c-console) | `main.c` |

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS compiles every `.c` and `.cpp` file in the project folder and its subfolders into one program:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++ files are compiled as C++20 and C files as C17. Source files are read as UTF-8.
* The C runtime is linked statically (`/MT`), so the program does not need the Visual C++ Redistributable.
* A program with `WinMain` or `wWinMain` is linked as a Windows application (`/SUBSYSTEM:WINDOWS`). `wWinMain` and `wmain` also define `UNICODE` and `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` and `uuid` are linked automatically.
* The Debug configuration uses `/Od /Zi`.

Compiler errors such as `C2065` and linker errors such as `LNK2019` appear in the Error List.

When several C and C++ compilers are installed, .code 18 LTS uses MSVC first, then Clang, then Zig.

## Run on other computers

The program is a native Windows executable with the C runtime linked in. The other computer needs only the Redistributable.

## Troubleshooting

**LNK2019: unresolved external symbol.**
The function is declared but not defined in any source file, or it is in a library that is not linked. Add a `#pragma comment(lib, "name.lib")` line for other Windows libraries.

**C1083: Cannot open include file.**
Header files must be in the project folder or in the Windows SDK. Use a path relative to the source file in `#include "..."`.

**The program prints unreadable characters.**
Save source files as UTF-8 (the default in .code 18 LTS) and call `SetConsoleOutputCP(CP_UTF8)` before printing text outside ASCII.

## Learn more

* [C++ in Visual Studio](https://learn.microsoft.com/cpp/)
* [C language reference](https://learn.microsoft.com/cpp/c-language/)
* [Win32 desktop programming](https://learn.microsoft.com/windows/win32/)
* [Compiler options](https://learn.microsoft.com/cpp/build/reference/compiler-options)
