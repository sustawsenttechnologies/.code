# Swift

Swift is a general-purpose language from Apple, developed as open source at swift.org. The Windows toolchain contains the compiler, the Swift Package Manager and Foundation, and compiles programs to native executables.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Swift**. .code 18 LTS downloads the latest release from swift.org (about 2 GB) and runs its installer for your user account, into `%LocalAppData%\Programs\Swift`. Installed, Swift takes about 5 GB.

Swift links programs with the Microsoft linker, so it needs **MSVC Build Tools** and the Windows SDK. .code 18 LTS installs them first when they are missing.

A Swift that is already installed (from swift.org, winget or the Swift installer) is detected and used.

## Create a project

There are two templates:

* [Console App](code18:new/swift-console): a single `main.swift`, compiled with `swiftc`.
* [Swift Package](code18:new/swift-package): a package built with the Swift Package Manager:

```
Package.swift
Sources\<Name>\main.swift
.gitignore
```

Add packages under `dependencies` in `Package.swift`. The Swift Package Manager downloads them on the next build.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS:

1. Runs `swift build` when the folder has `Package.swift`, and takes the executable product named in it.
2. Otherwise compiles all `.swift` files in the folder with `swiftc` into one program. The program starts in `main.swift`, or in the type marked `@main`.
3. Adds the Swift runtime libraries the program uses (`swiftCore.dll`, `Foundation.dll` and others) to the container.

Release builds are optimized (`-O`). Debug builds keep debug information, so a crash names the file and line.

Compiler errors appear in the Error List. A fatal error at run time, such as an index out of range, is linked to the line that caused it.

## Run on other computers

The container includes the Swift runtime, so the other computer needs only the Redistributable. Programs that import Foundation are larger, because Foundation brings its Unicode data.

## Learn more

* [Swift documentation](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
