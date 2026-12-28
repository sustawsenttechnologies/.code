# Dart SDK

Dart 是 Google 推出的、针对客户端应用优化的语言，Flutter 也使用它。Dart SDK 可将命令行程序编译为独立的本机可执行文件。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Dart SDK**。.code 18 LTS 会下载适用于 Windows x64 的最新稳定版 SDK（约 215 MB）并解压到上面显示的文件夹中。

`PATH` 中的 `dart.exe` 会被检测到并使用。

## 创建项目

[创建 Dart 控制台应用](code18:new/dart-console)。模板包含：

```
pubspec.yaml
bin\main.dart
.gitignore
```

在 `pubspec.yaml` 的 `dependencies` 下添加来自 pub.dev 的包。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会：

1. 当文件夹包含 `pubspec.yaml` 时运行 `dart pub get`。
2. 使用 `dart compile exe` 将入口文件编译为本机可执行文件。

如果当前打开的文件包含 `main` 函数，则它为入口文件；否则为 `bin\<name>.dart`、`bin\main.dart` 或 `main.dart`，其中 `<name>` 是 `pubspec.yaml` 中的 `name` 字段。

编译器错误显示在 **错误列表** 中。未处理的运行时异常会链接到堆栈跟踪中的行。

## 在其他计算机上运行

程序是包含 Dart 运行时的本机可执行文件。另一台计算机只需要 Redistributable。

## 了解详细信息

* [Dart 文档](https://dart.dev/guides)
* [语言概览](https://dart.dev/language)
* [命令行应用](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
