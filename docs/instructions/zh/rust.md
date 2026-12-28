# Rust

Rust 是一种系统编程语言，无需垃圾回收器即可生成快速的本机代码。.code 18 LTS 使用 rustup 安装稳定版工具链，并使用 Cargo 生成项目。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Rust**。.code 18 LTS 会运行官方的 `rustup-init.exe`，将稳定版工具链安装到上面显示的文件夹中（下载约 260 MB）。`PATH` 和用户配置文件不会被更改。

* 安装了 [MSVC Build Tools](code18:topic/msvc) 时，Rust 使用 `x86_64-pc-windows-msvc` 工具链和 Microsoft 链接器。
* 否则使用独立的 `x86_64-pc-windows-gnu` 工具链，它不需要其他任何组件。

`%USERPROFILE%\.cargo` 中的 Rust 安装会被检测到并使用。

## 创建项目

[创建 Rust 程序](code18:new/rust-console)。模板包含：

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` 使用 2024 版本。在 `[dependencies]` 下添加依赖项：

```toml
[dependencies]
rand = "0.9"
```

Cargo 会在下次生成时从 crates.io 下载它们。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会运行：

```
cargo build --release --message-format=short
```

并将 `target\release\<name>.exe` 连同其旁边的 DLL 复制到 `bin\Release`（选择该输出格式时打包为 `<name>.code18`）。程序名称取自 `Cargo.toml` 中的 `[[bin]] name` 或 `[package] name`。

编译器错误会连同代码（例如 `E0308`）显示在 **错误列表** 中。Debug 配置会运行不带 `--release` 的 `cargo build`。

没有 `Cargo.toml` 的单个 `.rs` 文件会直接用 `rustc` 编译。

### Windows 应用程序

要生成没有控制台窗口的程序（例如使用 GUI crate），请在 `src\main.rs` 顶部添加以下行：

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS 会检测到这一点，并将程序作为窗口应用程序运行。

## 在其他计算机上运行

Rust 程序是本机可执行文件。另一台计算机只需要 Redistributable。

## 疑难解答

**error: linker `link.exe` not found.**
选择了 MSVC 工具链，但 Build Tools 已被删除。请通过 **工具 > 语言和工具** 重新安装 Rust 以切换到 GNU 工具链，或安装 MSVC Build Tools。

**首次生成很慢。**
Cargo 只会编译每个依赖项一次。之后的生成会重用 `target` 文件夹中的结果。

**程序发生了 panic。**
**错误列表** 会显示 panic 消息中的文件和行。双击即可转到代码。查找原因时，请使用 Debug 配置生成，以保留溢出检查和调试断言。

## 了解详细信息

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [标准库](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
