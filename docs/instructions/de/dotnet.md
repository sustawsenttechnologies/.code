# .NET SDK

Das .NET SDK erstellt C#-, F#- und Visual Basic-Projekte: Konsolen-Apps, Windows Forms-Apps und WPF-Apps. .code 18 LTS führt `dotnet publish` aus und packt die veröffentlichte Anwendung in einen Container.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **.NET SDK**. .code 18 LTS installiert die aktuelle Version mit Langzeitsupport (etwa 290 MB Download, 850 MB auf dem Datenträger). Die systemweite .NET-Installation wird nicht geändert.

Ein bereits in `C:\Program Files\dotnet` installiertes .NET SDK, etwa durch Visual Studio, wird erkannt und verwendet.

## Projekt erstellen

| Vorlage | Inhalt |
|---|---|
| [Konsolen-App (C#)](code18:new/csharp-console) | `Program.cs`, das eine Zeile liest und eine Antwort schreibt |
| [Windows Forms-App (C#)](code18:new/csharp-winforms) | `MainForm.cs` mit einem Textfeld und einer Schaltfläche, im Code erstellt |
| [WPF-App (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` mit CodeBehind |
| [Konsolen-App (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows Forms-App (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` mit einem Textfeld und einer Schaltfläche |

Die Vorlagen verwenden die neueste auf diesem Computer installierte .NET-Version.

Sie können auch jeden vorhandenen Ordner öffnen, der eine `.csproj`-, `.fsproj`- oder `.vbproj`-Datei enthält.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS führt Folgendes aus:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

nach `bin\Release` (in `<Name>.code18` gepackt, wenn dieses Ausgabeformat gewählt ist). Fehler des C#-, F#- oder Visual Basic-Compilers erscheinen mit ihrem Code, etwa `CS0103`, in der **Fehlerliste**.

* **Konsolen-Apps** (`<OutputType>Exe</OutputType>`) laufen im Fenster **Ausgabe**. Text, den Sie in die Eingabezeile eingeben, geht an `Console.ReadLine`.
* **Windows Forms- und WPF-Apps** (`<OutputType>WinExe</OutputType>`) öffnen ein eigenes Fenster. Was sie mit `Console.WriteLine` oder `Debug.WriteLine` schreiben, erscheint trotzdem im Fenster **Ausgabe**.

In der Projektdatei aufgeführte Pakete (`<PackageReference>`) werden beim ersten Erstellen aus NuGet wiederhergestellt und in den Container aufgenommen.

> **Hinweis** Klassenbibliotheken (`<OutputType>Library</OutputType>`) lassen sich nicht allein in einen Container packen. Verweisen Sie aus einem Anwendungsprojekt auf die Bibliothek und erstellen Sie die Anwendung.

Enthält der Ordner mehrere Projektdateien, erstellt .code 18 LTS die alphabetisch erste. Projektmappendateien (`.sln`) werden nicht verwendet.

## Auf anderen Computern ausführen

Der Container ist frameworkabhängig: Der ausführende Computer braucht die **.NET Desktop Runtime**. Die Redistributable bietet die Installation an, sobald sie zum ersten Mal benötigt wird. Da das Erstellen `RollForward=LatestMajor` setzt, läuft ein für .NET 8 erstelltes Programm auch mit einer neueren Laufzeit.

## Problembehandlung

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
Das Projekt zielt auf eine neuere .NET-Version als das installierte SDK. Installieren Sie das neueste SDK oder ändern Sie `<TargetFramework>` in der Projektdatei auf eine vorhandene Version, etwa `net8.0-windows`.

**Der Windows Forms-Designer fehlt.**
.code 18 LTS bearbeitet Formulare als Code. Erstellen und platzieren Sie Steuerelemente im Konstruktor des Formulars, wie es die Vorlage tut.

**Eine WPF- oder Windows Forms-App startet nicht und es erscheint nichts.**
Sehen Sie im Fenster **Ausgabe** nach. Eine Ausnahme, die vor dem Öffnen des ersten Fensters auftritt, wird dort ausgegeben, und die **Fehlerliste** verweist auf die Zeile, wenn die Stapelüberwachung sie enthält.

## Weitere Informationen

* [.NET-Dokumentation](https://learn.microsoft.com/dotnet/)
* [C#-Leitfaden](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F#-Leitfaden](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic-Leitfaden](https://learn.microsoft.com/dotnet/visual-basic/)
