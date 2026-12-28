# .NET SDK

.NET SDK 用于生成 C#、F# 和 Visual Basic 项目：控制台应用、Windows 窗体应用和 WPF 应用。.code 18 LTS 运行 `dotnet publish`，并将发布的应用程序打包到容器中。

| | |
|---|---|
| 版本 | {{version}} |
| 位置 | `{{path}}` |

## 安装

选择本页顶部的 **安装**，或打开 **工具 > 语言和工具** 并选择 **.NET SDK**。.code 18 LTS 会安装当前的长期支持版本（下载约 290 MB，占用磁盘 850 MB）。系统范围的 .NET 安装不会被更改。

已安装在 `C:\Program Files\dotnet` 中的 .NET SDK（例如随 Visual Studio 安装的）会被检测到并使用。

## 创建项目

| 模板 | 内容 |
|---|---|
| [控制台应用 (C#)](code18:new/csharp-console) | 读取一行并输出回复的 `Program.cs` |
| [Windows 窗体应用 (C#)](code18:new/csharp-winforms) | 包含在代码中创建的文本框和按钮的 `MainForm.cs` |
| [WPF 应用 (C#)](code18:new/csharp-wpf) | 带代码隐藏的 `MainWindow.xaml` |
| [控制台应用 (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows 窗体应用 (Visual Basic)](code18:new/vb-winforms) | 包含文本框和按钮的 `MainForm.vb` |

模板面向此计算机上安装的最新 .NET 版本。

也可以打开任何包含 `.csproj`、`.fsproj` 或 `.vbproj` 文件的现有文件夹。

## 生成和运行

按 <kbd>F5</kbd>。.code 18 LTS 会运行：

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

输出到 `bin\Release`（选择该输出格式时打包为 `<Name>.code18`）。C#、F# 或 Visual Basic 编译器错误会连同代码（例如 `CS0103`）显示在 **错误列表** 中。

* **控制台应用**（`<OutputType>Exe</OutputType>`）在 **输出** 窗口中运行。在输入行中键入的文本会传给 `Console.ReadLine`。
* **Windows 窗体应用和 WPF 应用**（`<OutputType>WinExe</OutputType>`）会打开自己的窗口。它们通过 `Console.WriteLine` 或 `Debug.WriteLine` 写入的内容仍会显示在 **输出** 窗口中。

项目文件中列出的包（`<PackageReference>`）会在首次生成时从 NuGet 还原，并包含在容器中。

> **注意** 类库（`<OutputType>Library</OutputType>`）不能单独打包为容器。请在应用程序项目中引用该库，然后生成应用程序。

如果文件夹包含多个项目文件，.code 18 LTS 会生成按字母顺序排列的第一个。不使用解决方案文件（`.sln`）。

## 在其他计算机上运行

容器依赖框架：运行它的计算机需要 **.NET 桌面运行时**。首次需要时，Redistributable 会提示安装。由于生成时设置了 `RollForward=LatestMajor`，为 .NET 8 生成的程序也能在更新的运行时上运行。

## 疑难解答

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
项目面向的 .NET 版本比已安装的 SDK 新。请安装最新的 SDK，或将项目文件中的 `<TargetFramework>` 改为已有的版本，例如 `net8.0-windows`。

**没有 Windows 窗体设计器。**
.code 18 LTS 以代码形式编辑窗体。请像模板那样，在窗体的构造函数中创建并放置控件。

**WPF 或 Windows 窗体应用未启动，也没有任何显示。**
请查看 **输出** 窗口。在第一个窗口打开之前引发的异常会显示在那里；如果堆栈跟踪包含行号，**错误列表** 会链接到该行。

## 了解详细信息

* [.NET 文档](https://learn.microsoft.com/dotnet/)
* [C# 指南](https://learn.microsoft.com/dotnet/csharp/)
* [Windows 窗体](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F# 指南](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic 指南](https://learn.microsoft.com/dotnet/visual-basic/)
