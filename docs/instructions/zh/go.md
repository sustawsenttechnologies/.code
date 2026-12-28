# Go

Go 是 Google 推出的编译型语言，语法简洁、生成快速，并拥有丰富的标准库。Go 程序会编译为单个本机可执行文件。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Go**。.code 18 LTS 会从 go.dev 下载官方 Windows x64 压缩包（约 80 MB）并解压到上面显示的文件夹中。系统其余部分的 `GOROOT` 和 `PATH` 不会被更改。

位于 `C:\Program Files\Go` 或 `PATH` 中的 Go 安装会被检测到并使用。

## 创建项目

[创建 Go 模块](code18:new/go-console)。模板包含：

```
go.mod
main.go
.gitignore
```

`go.mod` 中的模块名称即为程序名称。使用 `import` 行和 `go.mod` 中的 `require` 行添加依赖项，或在项目文件夹的终端中运行 `go get`。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会以 `CGO_ENABLED=0` 运行：

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

输出到 `bin\Release`（选择该输出格式时打包为 `<name>.code18`）。

* `-trimpath` 会从程序中移除本地文件夹名称。
* `-ldflags="-s -w"` 在 Release 生成中省略符号表。Debug 配置会保留它。
* `go.mod` 中列出的模块会在首次生成时下载。

编译器错误会连同文件、行和列显示在 **错误列表** 中。运行时 panic 会显示失败调用所在的文件和行。

没有 `go.mod` 的单个 `.go` 文件使用 `go build <file>` 生成。

## 在其他计算机上运行

Go 程序是本机可执行文件。另一台计算机只需要 Redistributable。

## 疑难解答

**go: cannot find main module.**
请打开包含 `go.mod` 的文件夹，而不是其上级文件夹。

**使用 cgo 的包无法生成。**
cgo 已关闭，因此程序不需要 C 编译器或 C 运行时 DLL。请使用纯 Go 编写的包。

## 了解详细信息

* [A Tour of Go](https://go.dev/tour/)
* [Go 文档](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [标准库](https://pkg.go.dev/std)
