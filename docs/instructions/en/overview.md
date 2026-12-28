# Getting started with .code 18 LTS

.code 18 LTS builds a project with the language's own compiler and writes normal program files to `bin\<configuration>` (Python runs from its `.py` files). With **.code18** or **.code** selected on the toolbar instead of **Native**, the result is also packed into one file that runs with a double-click on any computer that has the .code 18 Redistributable.

This page explains how a build works, what the two container formats are for, and where to find the instructions for each language.

## Create your first project

1. Select **File > New Project** (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>).
2. Choose a template. A template that shows **Needs ...** requires a language or tool that is not installed yet; select **Install now** to add it.
3. Enter a name and a location, then select **Create**.
4. Press <kbd>F5</kbd> to build and run.

The program runs in the **Output** window. Type into the input line at the bottom of the window to send text to the program.

[Create a C# console app](code18:new/csharp-console) · [Create a Rust program](code18:new/rust-console) · [Create a C++ program](code18:new/cpp-console)

## How a build works

When you build, .code 18 LTS looks at the files in the project folder and chooses a builder:

| Files in the folder | Builder | Compiler that runs |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` or `main.zig` | Zig | `zig build` or `zig build-exe` |
| `*.c`, `*.cpp` | C and C++ | MSVC `cl`, Clang or `zig cc` |
| `package.json` | Node.js or Electron | `node --check`, and `npm run build` when the project has a build script |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` or `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` and `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | .code 18 LTS Python compiler |
| `*.php`, `*.rb` | PHP, Ruby | syntax check with `php -l` or `ruby -wc` |

The compiler's errors and warnings appear in the **Error List**. Double-click an entry to go to the line.

The container is written to `bin\Release` or `bin\Debug` inside the project folder, depending on the configuration selected on the toolbar.

> **Note** If the status bar shows a language you did not expect, open the project folder itself rather than a parent folder. .code 18 LTS builds the folder that contains the project file.

## Choose a container format

Select the format on the toolbar, next to the configuration.

| Format | Use it for |
|---|---|
| `.code18` | Everyday builds. Python programs load each function the first time it is called, so large programs start sooner. Other programs are compressed for speed. |
| `.code` | Distribution. Compressed for the smallest file size. |

Both formats contain the same program and run the same way. The first time an application container runs, the Redistributable unpacks it once into a cache; later runs start straight from the cache.

## Debug and Release

| Configuration | What changes |
|---|---|
| Release | Compilers optimize the program. Debug information is left out. |
| Debug | Optimizations are turned off and debug information is kept, so error messages and stack traces point to the right lines. |

## Run programs on other computers

Send the `.code` or `.code18` file. On the other computer, install the .code 18 Redistributable and double-click the file.

Programs compiled to native code need nothing else. Other programs need their runtime. When a runtime is missing, the Redistributable names it and offers to install it.

| Language | What the other computer needs |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Nothing |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno or Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP or Ruby |

## Languages and tools

Each language has its own page in Instructions. Select a language in the list on the left, or open one of these:

* Windows desktop: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Native code: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript and web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Scripting: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java platform: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Cross-platform: [Dart](code18:topic/dart)

To add or remove languages, select **Tools > Languages and Tools**. [Open Languages and Tools](code18:tools)

Tools that .code 18 LTS downloads are stored in:

```
{{toolchains}}
```

Tools that were already installed on this computer are detected and used where they are. After you install a tool outside .code 18 LTS, select **Tools > Detect Installed Tools Again**.

## Keyboard shortcuts

| Shortcut | Command |
|---|---|
| <kbd>F5</kbd> | Build and Run |
| <kbd>F6</kbd> or <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | Build |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | Stop |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | New Project |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | Open Folder |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Instructions |
| <kbd>F1</kbd> | Editor Command Palette |
