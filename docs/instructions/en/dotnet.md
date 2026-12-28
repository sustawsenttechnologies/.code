# .NET SDK

The .NET SDK builds C#, F# and Visual Basic projects: console apps, Windows Forms apps and WPF apps. .code 18 LTS runs `dotnet publish` and packs the published application into a container.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **.NET SDK**. .code 18 LTS installs the current long-term support release (about 290 MB to download, 850 MB on disk). It does not change the system-wide .NET installation.

A .NET SDK that is already installed in `C:\Program Files\dotnet`, for example with Visual Studio, is detected and used.

## Create a project

| Template | What you get |
|---|---|
| [Console App (C#)](code18:new/csharp-console) | `Program.cs` that reads a line and writes a reply |
| [Windows Forms App (C#)](code18:new/csharp-winforms) | `MainForm.cs` with a text box and a button, created in code |
| [WPF App (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` with code-behind |
| [Console App (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows Forms App (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` with a text box and a button |

The templates target the newest .NET version installed on this computer.

You can also open any existing folder that contains a `.csproj`, `.fsproj` or `.vbproj` file.

## Build and run

Press <kbd>F5</kbd>. .code 18 LTS runs:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

into `bin\Release` (and packs it into `<Name>.code18` when that output is selected). Errors from the C#, F# or Visual Basic compiler appear in the Error List with their code, for example `CS0103`.

* **Console apps** (`<OutputType>Exe</OutputType>`) run in the Output window. Text you type in the input line goes to `Console.ReadLine`.
* **Windows Forms and WPF apps** (`<OutputType>WinExe</OutputType>`) open their own window. Anything they write with `Console.WriteLine` or `Debug.WriteLine` still appears in the Output window.

Packages listed in the project file (`<PackageReference>`) are restored from NuGet during the first build and are included in the container.

> **Note** Class libraries (`<OutputType>Library</OutputType>`) cannot be packed on their own. Reference the library from an application project and build the application.

If the folder contains more than one project file, .code 18 LTS builds the first one in alphabetical order. Solution files (`.sln`) are not used.

## Run on other computers

The container is framework-dependent: it needs the **.NET Desktop Runtime** on the computer that runs it. The Redistributable offers to install the runtime the first time it is needed. Because the build sets `RollForward=LatestMajor`, a program built for .NET 8 also runs on a newer runtime.

## Troubleshooting

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
The project targets a newer .NET version than the installed SDK. Install the newer SDK, or change `<TargetFramework>` in the project file to a version you have, for example `net8.0-windows`.

**The Windows Forms designer is missing.**
.code 18 LTS edits forms as code. Create and arrange controls in the form's constructor, as the template does.

**A WPF or Windows Forms app does not start and nothing is shown.**
Look at the Output window. An exception thrown before the first window opens is printed there, and the Error List links to the line when the stack trace has one.

## Learn more

* [.NET documentation](https://learn.microsoft.com/dotnet/)
* [C# guide](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F# guide](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic guide](https://learn.microsoft.com/dotnet/visual-basic/)
