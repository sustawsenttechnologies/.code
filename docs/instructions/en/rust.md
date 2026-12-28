# Rust

Rust is a systems programming language that compiles to fast native code without a garbage collector. .code 18 LTS installs the stable toolchain with rustup and builds projects with Cargo.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Rust**. .code 18 LTS runs the official `rustup-init.exe` and installs the stable toolchain into the folder above (about 260 MB to download). It does not change your `PATH` or your user profile.

* When [MSVC Build Tools](code18:topic/msvc) are installed, Rust uses the `x86_64-pc-windows-msvc` toolchain and the Microsoft linker.
* Otherwise it uses the self-contained `x86_64-pc-windows-gnu` toolchain, which needs nothing else.

A Rust installation in `%USERPROFILE%\.cargo` is detected and used.

## Create a project

[Create a Rust program](code18:new/rust-console). The template contains:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` uses the 2024 edition. Add dependencies under `[dependencies]`:

```toml
[dependencies]
rand = "0.9"
```

Cargo downloads them from crates.io the next time you build.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS runs:

```
cargo build --release --message-format=short
```

and copies `target\release\<name>.exe`, together with any DLLs next to it, to `bin\Release` (packed into `<name>.code18` when that output is selected). The program name comes from `[[bin]] name` or `[package] name` in `Cargo.toml`.

Compiler errors appear in the Error List with their code, for example `E0308`. The Debug configuration runs `cargo build` without `--release`.

A single `.rs` file without `Cargo.toml` is compiled directly with `rustc`.

### Windows applications

To build a program without a console window, for example with a GUI crate, add this line at the top of `src\main.rs`:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS detects it and runs the program as a window application.

## Run on other computers

Rust programs are native executables. The other computer needs only the Redistributable.

## Troubleshooting

**error: linker `link.exe` not found.**
The MSVC toolchain was selected but the Build Tools were removed. Reinstall Rust from **Tools > Languages and Tools** so that it switches to the GNU toolchain, or install MSVC Build Tools.

**The first build takes a long time.**
Cargo compiles every dependency once. Later builds reuse the results in the `target` folder.

**The program panicked.**
The Error List shows the file and line from the panic message. Double-click it to go to the code. Build with the Debug configuration to keep overflow checks and debug assertions turned on while you look for the cause.

## Learn more

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Standard library](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
