# Kotlin

Kotlin 是 JetBrains 推出的简洁的静态类型语言，运行在 Java 虚拟机上，并可与 Java 代码互操作。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Kotlin**。.code 18 LTS 会从 GitHub 上的官方版本下载 Kotlin 命令行编译器（约 92 MB），并使用发布的 SHA-256 校验和进行验证。编译器运行在 Java 上，因此会同时安装 [Java (Eclipse Temurin JDK)](code18:topic/java)。

## 创建项目

[创建 Kotlin 控制台应用](code18:new/kotlin-console)。模板包含 `Main.kt`，其中的 `main` 函数使用 `readlnOrNull()` 读取一行并输出回复。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会将项目文件夹中的每个 `.kt` 文件编译为一个包含 Kotlin 运行时的 jar：

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

编译器错误会连同文件和行显示在 **错误列表** 中。运行时异常会链接到堆栈跟踪中的行。

Kotlin 编译器每次生成都会启动一个 Java 虚拟机，因此即使是小程序，生成也需要几秒钟。

> **注意** 不会运行 Gradle 生成。请使用 Kotlin 标准库和 Java 类库。

## 在其他计算机上运行

运行容器的计算机需要 **Java 运行时**。首次需要时，Redistributable 会提示安装 Eclipse Temurin JRE。

## 了解详细信息

* [Kotlin 文档](https://kotlinlang.org/docs/home.html)
* [Kotlin 之旅](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [命令行编译器](https://kotlinlang.org/docs/command-line.html)
* [标准库](https://kotlinlang.org/api/core/kotlin-stdlib/)
