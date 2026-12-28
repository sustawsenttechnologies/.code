# LLVM / Clang (MinGW)

llvm-mingw is a complete C and C++ toolchain for Windows based on Clang, LLD and the MinGW-w64 headers and libraries. It needs no Visual Studio components, so it is the quickest way to build C and C++ programs in .code 18 LTS.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **LLVM / Clang (MinGW)**. .code 18 LTS downloads the latest x86-64 release (about 175 MB) and extracts it into the folder above. Nothing is installed system-wide.

## Create a project

| Template | What you get |
|---|---|
| [Console App (C++)](code18:new/cpp-console) | `main.cpp` that reads a line and writes a reply |
| [Windows Desktop App (C++)](code18:new/cpp-win32) | `main.cpp` with `wWinMain`, a window class and a message loop |
| [Console App (C)](code18:new/c-console) | `main.c` |

## Build and run

Press <kbd>F5</kbd>. When [MSVC Build Tools](code18:topic/msvc) are not installed, .code 18 LTS compiles every `.c` and `.cpp` file in the project folder with Clang:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++ files are compiled as C++20 and C files as C17.
* `-static` links the C and C++ runtimes into the program, so it does not depend on MinGW DLLs.
* A program with `WinMain` or `wWinMain` is linked with `-mwindows`. `wWinMain` and `wmain` add `-municode`.
* The common Windows libraries (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) are linked automatically.
* The Debug configuration uses `-g` instead of `-O2`.

Warnings and errors appear in the Error List with file, line and column.

When MSVC is also installed, .code 18 LTS uses MSVC. Remove MSVC from **Tools > Languages and Tools** if you want Clang to build your projects.

## Run on other computers

The program is a native Windows executable with no extra DLLs. The other computer needs only the Redistributable.

## Troubleshooting

**undefined reference to a Windows function.**
Link the library with a pragma that Clang understands, or include the header that declares it. For example, `#pragma comment(lib, "winmm")` for `PlaySound`.

**fatal error: 'file.h' file not found.**
Keep your headers inside the project folder and include them with a relative path.

## Learn more

* [Clang documentation](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++ reference](https://en.cppreference.com)
