# Java

Java 是一种面向对象的语言，会编译为 Java 虚拟机的字节码。.code 18 LTS 安装 Eclipse Temurin，即 Eclipse Adoptium 项目的 OpenJDK 版本。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **Java (Eclipse Temurin JDK)**。.code 18 LTS 会从 adoptium.net 下载适用于 Windows x64 的最新长期支持版本 JDK（约 200 MB）并解压到上面显示的文件夹中。不会为系统其余部分设置 `JAVA_HOME`。

`PATH` 或 `JAVA_HOME` 中的 JDK 会被检测到并使用。

## 创建项目

| 模板 | 内容 |
|---|---|
| [控制台应用 (Java)](code18:new/java-console) | 使用 `Scanner` 读取一行并输出回复的 `Main.java` |
| [Swing 应用 (Java)](code18:new/java-swing) | 包含 `JFrame`、文本字段和按钮的 `Main.java` |

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会：

1. 使用 `javac -encoding UTF-8` 编译项目文件夹中的每个 `.java` 文件。
2. 查找带有 `main` 方法的类。如果有多个类包含该方法，则使用当前打开的文件。
3. 创建以该类为 `Main-Class` 的 `<Name>.jar`。`src\main\resources` 中的文件会添加到 jar 中。

编译器错误会连同文件和行显示在 **错误列表** 中。运行时异常会链接到堆栈跟踪中的行。

Debug 配置使用 `-g` 编译，在堆栈跟踪中保留局部变量名和行号。

使用 `javax.swing` 或 `java.awt` 的程序会作为窗口应用程序运行。

> **注意** 不会运行 Maven 和 Gradle 生成。JDK 之外的库不会添加到类路径：请只使用 Java 类库，或将库的源代码复制到项目中。

## 在其他计算机上运行

运行容器的计算机需要 **Java 运行时**。首次需要时，Redistributable 会提示安装 Eclipse Temurin JRE。

## 了解详细信息

* [学习 Java (dev.java)](https://dev.java/learn/)
* [Java SE API 文档](https://docs.oracle.com/en/java/javase/)
* [Swing 教程](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
