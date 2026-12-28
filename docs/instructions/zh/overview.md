# .code 18 LTS 入门

.code 18 LTS 使用语言自带的编译器生成项目,并将常规程序文件写入 `bin\<配置>` (Python 直接从其 `.py` 文件运行)。如果在工具栏中选择 **.code18** 或 **.code** 而不是 **本机**,结果还会打包成单个文件,在任何装有 .code 18 Redistributable 的计算机上双击即可运行。

## 创建第一个项目

1. 选择 **文件 > 新建项目** (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>)。
2. 选择模板。显示 **需要 ...** 的模板需要尚未安装的语言或工具;选择 **立即安装** 即可添加。
3. 输入名称和位置,然后选择 **创建**。
4. 按 <kbd>F5</kbd> 生成并运行。

程序在 **输出** 窗口中运行。在底部的输入行中键入内容,即可向程序发送文本。

[创建 C# 控制台应用](code18:new/csharp-console) · [创建 Rust 程序](code18:new/rust-console) · [创建 C++ 程序](code18:new/cpp-console)

## 生成的工作方式

生成时,.code 18 LTS 会检查项目文件夹中的文件并选择编译器:

| 文件夹中的文件 | .code 18 LTS 编译器 | 运行的工具 |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` 或 `main.zig` | Zig | `zig build` 或 `zig build-exe` |
| `*.c`, `*.cpp` | C 和 C++ | MSVC `cl`、Clang 或 `zig cc` |
| `package.json` | Node.js 或 Electron | `node --check`;如果项目有生成脚本,还会运行 `npm run build` |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` 或 `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` 和 `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | .code 18 LTS Python 编译器 |
| `*.php`, `*.rb` | PHP, Ruby | 使用 `php -l` 或 `ruby -wc` 检查语法 |

编译器的错误和警告显示在 **错误列表** 中。双击某一项即可转到对应行。

## 选择容器格式

| 格式 | 用途 |
|---|---|
| `.code18` | 日常生成。Python 程序在首次调用时才加载每个函数,因此大型程序启动更快。 |
| `.code` | 发布。经过压缩,文件最小。 |

两种格式包含相同的程序。Redistributable 在首次运行容器时将其解压到缓存一次;之后直接从缓存启动。

## Debug 与 Release

| 配置 | 变化 |
|---|---|
| Release | 编译器优化程序。不包含调试信息。 |
| Debug | 关闭优化并保留调试信息,使错误消息和堆栈跟踪指向正确的行。 |

## 在其他计算机上运行程序

发送 `.code` 或 `.code18` 文件。在另一台计算机上安装 .code 18 Redistributable,然后双击该文件。本机程序不需要其他任何组件;其余程序需要各自的运行时,缺少时 Redistributable 会提示安装。

| 语言 | 另一台计算机所需组件 |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | 无 |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno 或 Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python、PHP 或 Ruby |

## 语言和工具

每种语言在“说明”中都有一个页面:

* Windows 桌面: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* 本机代码: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript 和 Web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* 脚本: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java 平台: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* 跨平台: [Dart](code18:topic/dart)

若要添加或删除语言,请选择 **工具 > 语言和工具**。[打开语言和工具](code18:tools)

.code 18 LTS 下载的工具保存在:

```
{{toolchains}}
```

已安装的工具会被检测到,并在其所在位置使用。在 .code 18 LTS 之外安装工具后,请选择 **工具 > 重新检测已安装的工具**。

## 键盘快捷方式

| 快捷方式 | 命令 |
|---|---|
| <kbd>F5</kbd> | 生成并运行 |
| <kbd>F6</kbd> 或 <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | 生成 |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | 停止 |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | 新建项目 |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | 打开文件夹 |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | 说明 |
| <kbd>F1</kbd> | 编辑器命令面板 |
