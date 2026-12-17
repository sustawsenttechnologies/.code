using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Code18.Toolchains;

namespace Code18.IDE.Services;

/// <summary>Values substituted into template files.</summary>
public sealed record TemplateValues(string Project, string Identifier, string Snake, string Kebab, string DotnetTfm, string ElectronRange);

/// <summary>A "New Project" template: a set of files and the toolchain the project needs.</summary>
public sealed class ProjectTemplate
{
    public required string Id { get; init; }
    /// <summary>Language shown as the first tag ("C#", "Rust", ...).</summary>
    public required string Language { get; init; }
    public required string Logo { get; init; }
    public required ToolchainGroup Group { get; init; }
    /// <summary>Toolchains that can build the project; the first is the one offered for installation.</summary>
    public required string[] Toolchains { get; init; }
    public required string[] Tags { get; init; }
    /// <summary>File opened in the editor after the project is created.</summary>
    public required string OpenFile { get; init; }
    public required Func<TemplateValues, IReadOnlyList<(string Path, string Text)>> Files { get; init; }

    public string NameKey => $"ide.tpl.{Id}.name";
    public string DescriptionKey => $"ide.tpl.{Id}.desc";
}

public static partial class ProjectTemplates
{
    /// <summary>Creates the project folder and its files; returns the file to open.</summary>
    public static string Create(ProjectTemplate template, string folder, string projectName)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
            throw new IOException(Code18.Branding.Loc.T("ide.newProject.notEmpty", folder));
        var values = ValuesFor(projectName);
        Directory.CreateDirectory(folder);
        foreach (var (path, text) in template.Files(values))
        {
            string full = Path.Combine(folder, Expand(path, values));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, Expand(text, values).ReplaceLineEndings(Path.GetExtension(full) is ".go" or ".sh" ? "\n" : "\r\n"),
                new UTF8Encoding(false));
        }
        return Path.Combine(folder, Expand(template.OpenFile, values));
    }

    /// <summary>"Hello World 2" -> project "Hello World 2", identifier "HelloWorld2", snake "hello_world_2", kebab "hello-world-2".</summary>
    public static TemplateValues ValuesFor(string projectName)
    {
        string[] words = Words().Matches(projectName).Select(m => m.Value).ToArray();
        if (words.Length == 0) words = ["app"];
        string identifier = string.Concat(words.Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
        if (char.IsDigit(identifier[0])) identifier = "App" + identifier;
        string snake = string.Join('_', words).ToLowerInvariant();
        if (char.IsDigit(snake[0])) snake = "app_" + snake;
        string kebab = snake.Replace('_', '-');
        return new TemplateValues(projectName.Trim(), identifier, snake, kebab, DotnetTfm(), ElectronRange());
    }

    /// <summary>Target framework of the installed .NET SDK (net8.0 for SDK 8.0.x), or the current LTS.</summary>
    private static string DotnetTfm()
    {
        string? version = ToolchainLocator.Find("dotnet")?.Version;
        return version is not null && int.TryParse(version.Split('.')[0], out int major) && major >= 6 ? $"net{major}.0" : "net10.0";
    }

    private static string ElectronRange()
    {
        string? version = ToolchainLocator.Find("electron")?.Version;
        return version is not null && int.TryParse(version.TrimStart('v').Split('.')[0], out int major) ? $"^{major}.0.0" : "latest";
    }

    private static string Expand(string text, TemplateValues v) => text
        .Replace("$PROJECT$", v.Project)
        .Replace("$ID$", v.Identifier)
        .Replace("$SNAKE$", v.Snake)
        .Replace("$KEBAB$", v.Kebab)
        .Replace("$TFM$", v.DotnetTfm)
        .Replace("$ELECTRON$", v.ElectronRange);

    [GeneratedRegex(@"[\p{L}\p{Nd}]+")]
    private static partial Regex Words();

    /// <summary>Characters that cannot appear in a project (folder) name.</summary>
    public static bool IsValidName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim() == name && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
        && name is not ("." or "..") && Words().IsMatch(name);

    // =================================================================== catalogue

    public static IReadOnlyList<ProjectTemplate> All { get; } =
    [
        // ------------------------------------------------------------- .NET
        new()
        {
            Id = "csharp-console", Language = "C#", Logo = "csharp", Group = ToolchainGroup.Desktop, Toolchains = ["dotnet"],
            Tags = ["Windows", "Console"], OpenFile = "Program.cs",
            Files = _ => [("$PROJECT$.csproj", CsProj("Exe", "")), ("Program.cs", CsConsole), (".gitignore", GitIgnore("obj/"))],
        },
        new()
        {
            Id = "csharp-winforms", Language = "C#", Logo = "csharp", Group = ToolchainGroup.Desktop, Toolchains = ["dotnet"],
            Tags = ["Windows", "Windows Forms", "Desktop"], OpenFile = "MainForm.cs",
            Files = _ => [("$PROJECT$.csproj", CsProj("WinExe", "-windows", "    <UseWindowsForms>true</UseWindowsForms>\n")),
                          ("Program.cs", CsWinFormsProgram), ("MainForm.cs", CsWinFormsForm), (".gitignore", GitIgnore("obj/"))],
        },
        new()
        {
            Id = "csharp-wpf", Language = "C#", Logo = "csharp", Group = ToolchainGroup.Desktop, Toolchains = ["dotnet"],
            Tags = ["Windows", "WPF", "Desktop"], OpenFile = "MainWindow.xaml",
            Files = _ => [("$PROJECT$.csproj", CsProj("WinExe", "-windows", "    <UseWPF>true</UseWPF>\n")),
                          ("App.xaml", WpfAppXaml), ("App.xaml.cs", WpfAppCode), ("MainWindow.xaml", WpfWindowXaml),
                          ("MainWindow.xaml.cs", WpfWindowCode), (".gitignore", GitIgnore("obj/"))],
        },
        new()
        {
            Id = "fsharp-console", Language = "F#", Logo = "fsharp", Group = ToolchainGroup.Desktop, Toolchains = ["dotnet"],
            Tags = ["Windows", "Console"], OpenFile = "Program.fs",
            Files = _ => [("$PROJECT$.fsproj", FsProj), ("Program.fs", FsConsole), (".gitignore", GitIgnore("obj/"))],
        },
        new()
        {
            Id = "vb-winforms", Language = "Visual Basic", Logo = "vb", Group = ToolchainGroup.Desktop, Toolchains = ["dotnet"],
            Tags = ["Windows", "Windows Forms", "Desktop"], OpenFile = "MainForm.vb",
            Files = _ => [("$PROJECT$.vbproj", VbProj), ("Program.vb", VbProgram), ("MainForm.vb", VbForm), (".gitignore", GitIgnore("obj/"))],
        },

        // ------------------------------------------------------------- native
        new()
        {
            Id = "cpp-console", Language = "C++", Logo = "cplusplus", Group = ToolchainGroup.Native, Toolchains = ["msvc", "llvm-mingw", "zig"],
            Tags = ["Windows", "Console"], OpenFile = "main.cpp",
            Files = _ => [("main.cpp", CppConsole), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "cpp-win32", Language = "C++", Logo = "cplusplus", Group = ToolchainGroup.Native, Toolchains = ["msvc", "llvm-mingw", "zig"],
            Tags = ["Windows", "Win32", "Desktop"], OpenFile = "main.cpp",
            Files = _ => [("main.cpp", CppWin32), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "c-console", Language = "C", Logo = "c", Group = ToolchainGroup.Native, Toolchains = ["msvc", "llvm-mingw", "zig"],
            Tags = ["Windows", "Console"], OpenFile = "main.c",
            Files = _ => [("main.c", CConsole), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "rust-console", Language = "Rust", Logo = "rust", Group = ToolchainGroup.Native, Toolchains = ["rust"],
            Tags = ["Cargo", "Console"], OpenFile = @"src\main.rs",
            Files = _ => [("Cargo.toml", CargoToml), (@"src\main.rs", RustMain), (".gitignore", GitIgnore("target/"))],
        },
        new()
        {
            Id = "go-console", Language = "Go", Logo = "go", Group = ToolchainGroup.Native, Toolchains = ["go"],
            Tags = ["Module", "Console"], OpenFile = "main.go",
            Files = _ => [("go.mod", GoMod), ("main.go", GoMain), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "zig-console", Language = "Zig", Logo = "zig", Group = ToolchainGroup.Native, Toolchains = ["zig"],
            Tags = ["Console"], OpenFile = "main.zig",
            Files = _ => [("main.zig", ZigMain), (".gitignore", GitIgnore(".zig-cache/", "zig-out/"))],
        },
        new()
        {
            Id = "swift-console", Language = "Swift", Logo = "swift", Group = ToolchainGroup.Native, Toolchains = ["swift"],
            Tags = ["Console"], OpenFile = "main.swift",
            Files = _ => [("main.swift", SwiftMain), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "swift-package", Language = "Swift", Logo = "swift", Group = ToolchainGroup.Native, Toolchains = ["swift"],
            Tags = ["Swift Package Manager", "Console"], OpenFile = @"Sources\$ID$\main.swift",
            Files = _ => [("Package.swift", SwiftPackage), (@"Sources\$ID$\main.swift", SwiftPackageMain), (".gitignore", GitIgnore(".build/", ".swiftpm/"))],
        },

        // ------------------------------------------------------------- JavaScript and web
        new()
        {
            Id = "node-console", Language = "JavaScript", Logo = "nodejs", Group = ToolchainGroup.Web, Toolchains = ["node"],
            Tags = ["Node.js", "Console"], OpenFile = "index.js",
            Files = _ => [("package.json", NodePackage), ("index.js", NodeIndex), (".gitignore", GitIgnore("node_modules/"))],
        },
        new()
        {
            Id = "typescript-console", Language = "TypeScript", Logo = "typescript", Group = ToolchainGroup.Web, Toolchains = ["typescript", "node"],
            Tags = ["Node.js", "Console"], OpenFile = @"src\main.ts",
            Files = _ => [("tsconfig.json", TsConfig), (@"src\main.ts", TsMain), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "electron-app", Language = "JavaScript", Logo = "electron", Group = ToolchainGroup.Web, Toolchains = ["electron", "node"],
            Tags = ["Electron", "HTML", "Desktop"], OpenFile = "main.js",
            Files = _ => [("package.json", ElectronPackage), ("main.js", ElectronMain), ("preload.js", ElectronPreload),
                          ("index.html", ElectronHtml), ("renderer.js", ElectronRenderer), ("styles.css", ElectronCss),
                          (".gitignore", GitIgnore("node_modules/", "out/"))],
        },
        new()
        {
            Id = "deno-app", Language = "TypeScript", Logo = "deno", Group = ToolchainGroup.Web, Toolchains = ["deno"],
            Tags = ["Deno", "Console"], OpenFile = "main.ts",
            Files = _ => [("deno.json", DenoJson), ("main.ts", DenoMain), (".gitignore", GitIgnore())],
        },
        new()
        {
            Id = "bun-app", Language = "TypeScript", Logo = "bun", Group = ToolchainGroup.Web, Toolchains = ["bun"],
            Tags = ["Bun", "Console"], OpenFile = "index.ts",
            Files = _ => [("package.json", BunPackage), ("bunfig.toml", BunConfig), ("index.ts", BunIndex), (".gitignore", GitIgnore("node_modules/"))],
        },

        // ------------------------------------------------------------- scripting
        new()
        {
            Id = "python-console", Language = "Python", Logo = "python", Group = ToolchainGroup.Scripting, Toolchains = ["python"],
            Tags = ["Console"], OpenFile = "main.py",
            Files = _ => [("main.py", PythonMain), (".gitignore", GitIgnore("__pycache__/", ".venv/"))],
        },
        new()
        {
            Id = "php-script", Language = "PHP", Logo = "php", Group = ToolchainGroup.Scripting, Toolchains = ["php"],
            Tags = ["Console"], OpenFile = "index.php",
            Files = _ => [("index.php", PhpIndex), (".gitignore", GitIgnore("vendor/"))],
        },
        new()
        {
            Id = "ruby-script", Language = "Ruby", Logo = "ruby", Group = ToolchainGroup.Scripting, Toolchains = ["ruby"],
            Tags = ["Console"], OpenFile = "main.rb",
            Files = _ => [("main.rb", RubyMain), (".gitignore", GitIgnore())],
        },

        // ------------------------------------------------------------- JVM
        new()
        {
            Id = "java-console", Language = "Java", Logo = "java", Group = ToolchainGroup.Jvm, Toolchains = ["java"],
            Tags = ["Console"], OpenFile = "Main.java",
            Files = _ => [("Main.java", JavaConsole), (".gitignore", GitIgnore("*.class"))],
        },
        new()
        {
            Id = "java-swing", Language = "Java", Logo = "java", Group = ToolchainGroup.Jvm, Toolchains = ["java"],
            Tags = ["Swing", "Desktop"], OpenFile = "Main.java",
            Files = _ => [("Main.java", JavaSwing), (".gitignore", GitIgnore("*.class"))],
        },
        new()
        {
            Id = "kotlin-console", Language = "Kotlin", Logo = "kotlin", Group = ToolchainGroup.Jvm, Toolchains = ["kotlin", "java"],
            Tags = ["JVM", "Console"], OpenFile = "Main.kt",
            Files = _ => [("Main.kt", KotlinMain), (".gitignore", GitIgnore())],
        },

        // ------------------------------------------------------------- cross-platform
        new()
        {
            Id = "dart-console", Language = "Dart", Logo = "dart", Group = ToolchainGroup.CrossPlatform, Toolchains = ["dart"],
            Tags = ["Console"], OpenFile = @"bin\main.dart",
            Files = _ => [("pubspec.yaml", DartPubspec), (@"bin\main.dart", DartMain), (".gitignore", GitIgnore(".dart_tool/"))],
        },
    ];

    private static string GitIgnore(params string[] extra) =>
        "# Build output of .code 18\nbin/\n*.code\n*.code18\n" + string.Concat(extra.Select(e => e + "\n"));

    // =================================================================== .NET

    private static string CsProj(string outputType, string tfmSuffix, string extra = "") => $"""
        <Project Sdk="Microsoft.NET.Sdk">

          <PropertyGroup>
            <OutputType>{outputType}</OutputType>
            <TargetFramework>$TFM${tfmSuffix}</TargetFramework>
        {extra}    <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <RootNamespace>$ID$</RootNamespace>
          </PropertyGroup>

        </Project>

        """;

    private const string CsConsole = """
        Console.Write("What is your name? ");
        string? name = Console.ReadLine();

        Console.WriteLine($"Hello, {(string.IsNullOrWhiteSpace(name) ? "world" : name.Trim())}!");

        """;

    private const string CsWinFormsProgram = """
        namespace $ID$;

        internal static class Program
        {
            [STAThread]
            private static void Main()
            {
                ApplicationConfiguration.Initialize();
                Application.Run(new MainForm());
            }
        }

        """;

    private const string CsWinFormsForm = """
        namespace $ID$;

        public sealed class MainForm : Form
        {
            private readonly TextBox _name = new() { PlaceholderText = "Your name", Width = 240 };
            private readonly Button _greet = new() { Text = "Greet", AutoSize = true };
            private readonly Label _message = new() { AutoSize = true, Margin = new Padding(3, 12, 3, 3) };

            public MainForm()
            {
                Text = "$PROJECT$";
                Font = new Font("Segoe UI", 9.75f);
                AutoScaleMode = AutoScaleMode.Dpi;
                StartPosition = FormStartPosition.CenterScreen;
                ClientSize = new Size(440, 160);

                var input = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
                input.Controls.Add(_name);
                input.Controls.Add(_greet);

                var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(16) };
                layout.Controls.Add(input);
                layout.Controls.Add(_message);
                Controls.Add(layout);

                AcceptButton = _greet;
                _greet.Click += (_, _) => Greet();
            }

            private void Greet()
            {
                string name = string.IsNullOrWhiteSpace(_name.Text) ? "world" : _name.Text.Trim();
                _message.Text = $"Hello, {name}!";
            }
        }

        """;

    private const string WpfAppXaml = """
        <Application x:Class="$ID$.App"
                     xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     StartupUri="MainWindow.xaml">
        </Application>

        """;

    private const string WpfAppCode = """
        using System.Windows;

        namespace $ID$;

        public partial class App : Application
        {
        }

        """;

    private const string WpfWindowXaml = """
        <Window x:Class="$ID$.MainWindow"
                xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                Title="$PROJECT$" Width="460" Height="200"
                WindowStartupLocation="CenterScreen" FontFamily="Segoe UI" FontSize="13">
            <StackPanel Margin="20">
                <TextBlock Text="Your name" Margin="0,0,0,6" />
                <DockPanel>
                    <Button DockPanel.Dock="Right" Content="Greet" MinWidth="80" Margin="8,0,0,0" IsDefault="True" Click="Greet_Click" />
                    <TextBox x:Name="NameBox" VerticalContentAlignment="Center" />
                </DockPanel>
                <TextBlock x:Name="Message" Margin="0,14,0,0" FontSize="15" />
            </StackPanel>
        </Window>

        """;

    private const string WpfWindowCode = """
        using System.Windows;

        namespace $ID$;

        public partial class MainWindow : Window
        {
            public MainWindow()
            {
                InitializeComponent();
            }

            private void Greet_Click(object sender, RoutedEventArgs e)
            {
                string name = string.IsNullOrWhiteSpace(NameBox.Text) ? "world" : NameBox.Text.Trim();
                Message.Text = $"Hello, {name}!";
            }
        }

        """;

    private const string FsProj = """
        <Project Sdk="Microsoft.NET.Sdk">

          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>$TFM$</TargetFramework>
          </PropertyGroup>

          <ItemGroup>
            <Compile Include="Program.fs" />
          </ItemGroup>

        </Project>

        """;

    private const string FsConsole = """
        open System

        [<EntryPoint>]
        let main _ =
            printf "What is your name? "
            let name = Console.ReadLine()
            let who = if String.IsNullOrWhiteSpace name then "world" else name.Trim()
            printfn "Hello, %s!" who
            0

        """;

    private const string VbProj = """
        <Project Sdk="Microsoft.NET.Sdk">

          <PropertyGroup>
            <OutputType>WinExe</OutputType>
            <TargetFramework>$TFM$-windows</TargetFramework>
            <UseWindowsForms>true</UseWindowsForms>
            <RootNamespace>$ID$</RootNamespace>
            <StartupObject>$ID$.Program</StartupObject>
            <OptionStrict>On</OptionStrict>
          </PropertyGroup>

          <ItemGroup>
            <Import Include="System.Drawing" />
            <Import Include="System.Windows.Forms" />
          </ItemGroup>

        </Project>

        """;

    private const string VbProgram = """
        Friend Module Program

            <STAThread>
            Friend Sub Main()
                Application.SetHighDpiMode(HighDpiMode.SystemAware)
                Application.EnableVisualStyles()
                Application.SetCompatibleTextRenderingDefault(False)
                Application.Run(New MainForm())
            End Sub

        End Module

        """;

    private const string VbForm = """
        Public NotInheritable Class MainForm
            Inherits Form

            Private ReadOnly _name As New TextBox With {.PlaceholderText = "Your name", .Width = 240}
            Private ReadOnly _greet As New Button With {.Text = "Greet", .AutoSize = True}
            Private ReadOnly _message As New Label With {.AutoSize = True, .Margin = New Padding(3, 12, 3, 3)}

            Public Sub New()
                Text = "$PROJECT$"
                Font = New Font("Segoe UI", 9.75F)
                AutoScaleMode = AutoScaleMode.Dpi
                StartPosition = FormStartPosition.CenterScreen
                ClientSize = New Size(440, 160)

                Dim input As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = False}
                input.Controls.Add(_name)
                input.Controls.Add(_greet)

                Dim layout As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .Padding = New Padding(16)}
                layout.Controls.Add(input)
                layout.Controls.Add(_message)
                Controls.Add(layout)

                AcceptButton = _greet
                AddHandler _greet.Click, AddressOf Greet
            End Sub

            Private Sub Greet(sender As Object, e As EventArgs)
                Dim who = If(String.IsNullOrWhiteSpace(_name.Text), "world", _name.Text.Trim())
                _message.Text = $"Hello, {who}!"
            End Sub

        End Class

        """;

    // =================================================================== native

    private const string CppConsole = """
        #include <iostream>
        #include <string>

        int main()
        {
            std::cout << "What is your name? ";

            std::string name;
            std::getline(std::cin, name);

            std::cout << "Hello, " << (name.empty() ? "world" : name) << "!\n";
            return 0;
        }

        """;

    private const string CppWin32 = """
        #include <windows.h>

        static LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam)
        {
            switch (message)
            {
            case WM_PAINT:
            {
                PAINTSTRUCT ps;
                HDC hdc = BeginPaint(hwnd, &ps);
                RECT rc;
                GetClientRect(hwnd, &rc);
                SetBkMode(hdc, TRANSPARENT);
                DrawTextW(hdc, L"Hello from $PROJECT$", -1, &rc, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
                EndPaint(hwnd, &ps);
                return 0;
            }
            case WM_DESTROY:
                PostQuitMessage(0);
                return 0;
            }
            return DefWindowProcW(hwnd, message, wParam, lParam);
        }

        int WINAPI wWinMain(HINSTANCE instance, HINSTANCE, PWSTR, int show)
        {
            const wchar_t className[] = L"$ID$Window";

            WNDCLASSEXW wc = {};
            wc.cbSize = sizeof(wc);
            wc.lpfnWndProc = WindowProc;
            wc.hInstance = instance;
            wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
            wc.hbrBackground = reinterpret_cast<HBRUSH>(COLOR_WINDOW + 1);
            wc.lpszClassName = className;
            RegisterClassExW(&wc);

            HWND hwnd = CreateWindowExW(0, className, L"$PROJECT$", WS_OVERLAPPEDWINDOW,
                                        CW_USEDEFAULT, CW_USEDEFAULT, 640, 400, nullptr, nullptr, instance, nullptr);
            if (!hwnd)
                return 1;

            ShowWindow(hwnd, show);
            UpdateWindow(hwnd);

            MSG msg;
            while (GetMessageW(&msg, nullptr, 0, 0) > 0)
            {
                TranslateMessage(&msg);
                DispatchMessageW(&msg);
            }
            return static_cast<int>(msg.wParam);
        }

        """;

    private const string CConsole = """
        #include <stdio.h>
        #include <string.h>

        int main(void)
        {
            char name[128] = "";

            printf("What is your name? ");
            fflush(stdout);

            if (fgets(name, sizeof name, stdin) != NULL)
                name[strcspn(name, "\r\n")] = '\0';

            printf("Hello, %s!\n", name[0] != '\0' ? name : "world");
            return 0;
        }

        """;

    private const string CargoToml = """
        [package]
        name = "$SNAKE$"
        version = "0.1.0"
        edition = "2024"

        [dependencies]

        """;

    private const string RustMain = """
        use std::io::{self, Write};

        fn main() {
            print!("What is your name? ");
            io::stdout().flush().expect("failed to write to stdout");

            let mut name = String::new();
            io::stdin().read_line(&mut name).expect("failed to read from stdin");

            let name = name.trim();
            println!("Hello, {}!", if name.is_empty() { "world" } else { name });
        }

        """;

    private const string GoMod = """
        module $SNAKE$

        go 1.22

        """;

    private const string GoMain = """
        package main

        import (
        	"bufio"
        	"fmt"
        	"os"
        	"strings"
        )

        func main() {
        	fmt.Print("What is your name? ")

        	name, _ := bufio.NewReader(os.Stdin).ReadString('\n')
        	name = strings.TrimSpace(name)
        	if name == "" {
        		name = "world"
        	}

        	fmt.Printf("Hello, %s!\n", name)
        }

        """;

    private const string ZigMain = """
        const std = @import("std");

        pub fn main() void {
            std.debug.print("Hello from {s}!\n", .{"$PROJECT$"});
        }

        """;

    // =================================================================== Swift

    private const string SwiftMain = """
        import Foundation

        print("What is your name? ", terminator: "")
        let name = readLine()?.trimmingCharacters(in: .whitespaces) ?? ""

        print("Hello, \(name.isEmpty ? "world" : name)!")

        """;

    private const string SwiftPackage = """
        // swift-tools-version: 6.0
        import PackageDescription

        let package = Package(
            name: "$ID$",
            targets: [
                .executableTarget(name: "$ID$"),
            ]
        )

        """;

    private const string SwiftPackageMain = """
        import Foundation

        let started = Date()
        let words = ["Swift", "on", "Windows", "with", ".code 18"]

        print("Hello from $PROJECT$!")
        print(words.joined(separator: " "))
        print("Done in \(String(format: "%.3f", Date().timeIntervalSince(started))) s")

        """;

    // =================================================================== JavaScript and web

    private const string NodePackage = """
        {
          "name": "$KEBAB$",
          "version": "1.0.0",
          "private": true,
          "main": "index.js",
          "type": "commonjs"
        }

        """;

    private const string NodeIndex = """
        const readline = require('node:readline/promises');

        async function main() {
          const rl = readline.createInterface({ input: process.stdin, output: process.stdout });
          const name = (await rl.question('What is your name? ')).trim();
          rl.close();

          console.log(`Hello, ${name || 'world'}!`);
        }

        main();

        """;

    private const string TsConfig = """
        {
          "compilerOptions": {
            "target": "es2022",
            "module": "nodenext",
            "moduleResolution": "nodenext",
            "rootDir": "src",
            "strict": true,
            "skipLibCheck": true
          },
          "include": ["src"]
        }

        """;

    private const string TsMain = """
        interface Greeting {
          name: string;
          language: string;
        }

        function greet({ name, language }: Greeting): string {
          return `Hello, ${name}! This program was written in ${language}.`;
        }

        console.log(greet({ name: "world", language: "TypeScript" }));

        """;

    private const string ElectronPackage = """
        {
          "name": "$KEBAB$",
          "productName": "$PROJECT$",
          "version": "1.0.0",
          "private": true,
          "main": "main.js",
          "devDependencies": {
            "electron": "$ELECTRON$"
          }
        }

        """;

    private const string ElectronMain = """
        const { app, BrowserWindow } = require('electron');
        const path = require('node:path');

        function createWindow() {
          const window = new BrowserWindow({
            width: 900,
            height: 600,
            webPreferences: {
              preload: path.join(__dirname, 'preload.js'),
            },
          });

          window.loadFile('index.html');
        }

        app.whenReady().then(() => {
          createWindow();

          app.on('activate', () => {
            if (BrowserWindow.getAllWindows().length === 0) createWindow();
          });
        });

        app.on('window-all-closed', () => {
          if (process.platform !== 'darwin') app.quit();
        });

        """;

    private const string ElectronPreload = """
        const { contextBridge } = require('electron');

        contextBridge.exposeInMainWorld('versions', {
          electron: process.versions.electron,
          chrome: process.versions.chrome,
          node: process.versions.node,
        });

        """;

    private const string ElectronHtml = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="UTF-8">
          <meta http-equiv="Content-Security-Policy" content="default-src 'self'; script-src 'self'">
          <title>$PROJECT$</title>
          <link rel="stylesheet" href="styles.css">
        </head>
        <body>
          <h1>$PROJECT$</h1>
          <p id="versions"></p>
          <script src="renderer.js"></script>
        </body>
        </html>

        """;

    private const string ElectronRenderer = """
        const { electron, chrome, node } = window.versions;

        document.getElementById('versions').textContent =
          `Electron ${electron}, Chromium ${chrome}, Node.js ${node}`;

        """;

    private const string ElectronCss = """
        body {
          margin: 40px;
          font-family: "Segoe UI", system-ui, sans-serif;
          color: #1f2933;
        }

        h1 {
          font-weight: 400;
        }

        """;

    private const string DenoJson = """
        {
          "tasks": {
            "start": "deno run main.ts"
          }
        }

        """;

    private const string DenoMain = """
        const name = prompt("What is your name?")?.trim() || "world";

        console.log(`Hello, ${name}!`);

        """;

    private const string BunPackage = """
        {
          "name": "$KEBAB$",
          "version": "1.0.0",
          "private": true,
          "module": "index.ts",
          "type": "module"
        }

        """;

    private const string BunConfig = """
        # Bun configuration: https://bun.sh/docs/runtime/bunfig

        """;

    private const string BunIndex = """
        const name = prompt("What is your name?")?.trim() || "world";

        console.log(`Hello, ${name}!`);

        """;

    // =================================================================== scripting

    private const string PythonMain = """
        def main() -> None:
            name = input("What is your name? ").strip()
            print(f"Hello, {name or 'world'}!")


        if __name__ == "__main__":
            main()

        """;

    private const string PhpIndex = """
        <?php

        declare(strict_types=1);

        echo 'What is your name? ';
        $name = trim((string) fgets(STDIN));

        echo 'Hello, ' . ($name === '' ? 'world' : $name) . "!\n";

        """;

    private const string RubyMain = """
        print 'What is your name? '
        $stdout.flush

        name = $stdin.gets.to_s.strip
        name = 'world' if name.empty?

        puts "Hello, #{name}!"

        """;

    // =================================================================== JVM

    private const string JavaConsole = """
        import java.util.Scanner;

        public class Main {
            public static void main(String[] args) {
                System.out.print("What is your name? ");
                System.out.flush();

                Scanner in = new Scanner(System.in);
                String name = in.hasNextLine() ? in.nextLine().trim() : "";

                System.out.println("Hello, " + (name.isEmpty() ? "world" : name) + "!");
            }
        }

        """;

    private const string JavaSwing = """
        import java.awt.BorderLayout;
        import java.awt.FlowLayout;
        import javax.swing.BorderFactory;
        import javax.swing.JButton;
        import javax.swing.JFrame;
        import javax.swing.JLabel;
        import javax.swing.JPanel;
        import javax.swing.JTextField;
        import javax.swing.SwingUtilities;
        import javax.swing.UIManager;

        public class Main {
            public static void main(String[] args) {
                SwingUtilities.invokeLater(Main::createWindow);
            }

            private static void createWindow() {
                try {
                    UIManager.setLookAndFeel(UIManager.getSystemLookAndFeelClassName());
                } catch (Exception ignored) {
                    // Keep the default look and feel.
                }

                JTextField name = new JTextField(18);
                JButton greet = new JButton("Greet");
                JLabel message = new JLabel(" ");

                greet.addActionListener(e -> {
                    String who = name.getText().trim();
                    message.setText("Hello, " + (who.isEmpty() ? "world" : who) + "!");
                });

                JPanel input = new JPanel(new FlowLayout(FlowLayout.LEFT));
                input.add(new JLabel("Your name"));
                input.add(name);
                input.add(greet);

                JPanel content = new JPanel(new BorderLayout(0, 8));
                content.setBorder(BorderFactory.createEmptyBorder(12, 12, 12, 12));
                content.add(input, BorderLayout.NORTH);
                content.add(message, BorderLayout.CENTER);

                JFrame frame = new JFrame("$PROJECT$");
                frame.setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
                frame.setContentPane(content);
                frame.getRootPane().setDefaultButton(greet);
                frame.pack();
                frame.setLocationRelativeTo(null);
                frame.setVisible(true);
            }
        }

        """;

    private const string KotlinMain = """
        fun main() {
            print("What is your name? ")
            System.out.flush()

            val name = readlnOrNull()?.trim().orEmpty().ifEmpty { "world" }
            println("Hello, $name!")
        }

        """;

    // =================================================================== Dart

    private const string DartPubspec = """
        name: $SNAKE$
        description: A command-line application.
        version: 1.0.0
        publish_to: none

        environment:
          sdk: ^3.5.0

        """;

    private const string DartMain = """
        import 'dart:io';

        void main() {
          stdout.write('What is your name? ');
          final name = stdin.readLineSync()?.trim() ?? '';

          print('Hello, ${name.isEmpty ? 'world' : name}!');
        }

        """;
}
