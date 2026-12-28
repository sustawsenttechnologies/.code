# Zig

Zig is a general-purpose systems language and toolchain. Its compiler builds Zig code and can also compile C and C++ for any target, so .code 18 LTS uses it as a third choice for C and C++ projects.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Zig**. .code 18 LTS downloads the latest stable release for Windows x64 from ziglang.org (about 95 MB) and extracts it into the folder above.

## Create a project

[Create a Zig executable](code18:new/zig-console). The template contains a single `main.zig` that prints a greeting with `std.debug.print`.

Zig is still before version 1.0, and the standard library changes between releases. The template uses only functions that have stayed the same for several releases.

## Build and run

Press <kbd>F5</kbd>.

* **Without `build.zig`**, .code 18 LTS compiles `main.zig` (or `src\main.zig`, or the file you have open):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **With `build.zig`**, .code 18 LTS runs `zig build -Doptimize=ReleaseSmall` and packs the executable that the build script installs. The build script must call `b.installArtifact(exe)`.

The Debug configuration uses `-O Debug`, which keeps safety checks and debug information.

## Use Zig to build C and C++

When neither MSVC nor Clang is installed, C and C++ projects are compiled with `zig cc` and `zig c++` for the `x86_64-windows-gnu` target. See [MSVC Build Tools](code18:topic/msvc) for the options that apply to all C and C++ builds.

## Run on other computers

Zig programs are native executables. The other computer needs only the Redistributable.

## Troubleshooting

**zig build did not install an executable.**
Add `b.installArtifact(exe);` to the `build` function in `build.zig`.

**Code from an older tutorial does not compile.**
Check the release notes for your Zig version ({{version}}). Names in the standard library, such as the I/O functions, change between releases.

## Learn more

* [Zig documentation](https://ziglang.org/documentation/master/)
* [Zig standard library](https://ziglang.org/documentation/master/std/)
* [Learn Zig](https://ziglang.org/learn/)
