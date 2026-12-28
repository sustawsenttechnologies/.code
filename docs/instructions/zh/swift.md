# Swift

Swift 是 Apple 推出的通用语言，在 swift.org 上以开源方式开发。Windows 工具链包含编译器、Swift Package Manager 和 Foundation，可将程序编译为本机可执行文件。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Swift**。.code 18 LTS 会从 swift.org 下载最新版本（约 2 GB），并为你的用户帐户运行其安装程序，安装到 `%LocalAppData%\Programs\Swift`。安装后 Swift 约占用 5 GB。

Swift 使用 Microsoft 链接器链接程序，因此需要 **MSVC Build Tools** 和 Windows SDK。如果缺少它们，.code 18 LTS 会先安装。

已安装的 Swift（来自 swift.org、winget 或 Swift 安装程序）会被检测到并使用。

## 创建项目

有两个模板：

* [控制台应用](code18:new/swift-console)：单个 `main.swift`，使用 `swiftc` 编译。
* [Swift 包](code18:new/swift-package)：使用 Swift Package Manager 生成的包：

```
Package.swift
Sources\<名称>\main.swift
.gitignore
```

在 `Package.swift` 的 `dependencies` 中添加包。Swift Package Manager 会在下次生成时下载它们。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会：

1. 当文件夹包含 `Package.swift` 时运行 `swift build`，并使用其中指定的可执行产品。
2. 否则使用 `swiftc` 将文件夹中的所有 `.swift` 文件编译为一个程序。程序从 `main.swift` 或标记了 `@main` 的类型开始。
3. 将程序使用的 Swift 运行时库（`swiftCore.dll`、`Foundation.dll` 等）添加到容器中。

Release 生成经过优化（`-O`）。Debug 生成保留调试信息，因此崩溃时会指出文件和行。

编译器错误显示在 **错误列表** 中。运行时致命错误（例如索引超出范围）会链接到引发它的行。

## 在其他计算机上运行

容器包含 Swift 运行时，因此另一台计算机只需要 Redistributable。导入 Foundation 的程序会更大，因为 Foundation 自带 Unicode 数据。

## 了解详细信息

* [Swift 文档](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
