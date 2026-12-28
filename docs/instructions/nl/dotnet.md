# .NET SDK

De .NET SDK bouwt C#-, F#- en Visual Basic-projecten: console-apps, Windows Forms-apps en WPF-apps. .code 18 LTS voert `dotnet publish` uit en verpakt de gepubliceerde toepassing in een container.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **.NET SDK**. .code 18 LTS installeert de huidige release met langetermijnondersteuning (ongeveer 290 MB downloaden, 850 MB op schijf). De systeembrede .NET-installatie wordt niet gewijzigd.

Een .NET SDK die al in `C:\Program Files\dotnet` staat, bijvoorbeeld via Visual Studio, wordt gedetecteerd en gebruikt.

## Een project maken

| Sjabloon | Inhoud |
|---|---|
| [Console-app (C#)](code18:new/csharp-console) | `Program.cs` die een regel leest en een antwoord schrijft |
| [Windows Forms-app (C#)](code18:new/csharp-winforms) | `MainForm.cs` met een tekstvak en een knop, gemaakt in code |
| [WPF-app (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` met code-behind |
| [Console-app (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Windows Forms-app (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` met een tekstvak en een knop |

De sjablonen richten zich op de nieuwste .NET-versie die op deze computer is geïnstalleerd.

Je kunt ook een bestaande map openen met een `.csproj`-, `.fsproj`- of `.vbproj`-bestand.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS voert uit:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

naar `bin\Release` (verpakt in `<Name>.code18` wanneer die uitvoerindeling is geselecteerd). Fouten van de C#-, F#- of Visual Basic-compiler verschijnen in de **Foutenlijst** met hun code, bijvoorbeeld `CS0103`.

* **Console-apps** (`<OutputType>Exe</OutputType>`) worden uitgevoerd in het venster **Uitvoer**. Tekst die je in de invoerregel typt, gaat naar `Console.ReadLine`.
* **Windows Forms- en WPF-apps** (`<OutputType>WinExe</OutputType>`) openen een eigen venster. Wat ze schrijven met `Console.WriteLine` of `Debug.WriteLine` verschijnt toch in het venster **Uitvoer**.

Pakketten in het projectbestand (`<PackageReference>`) worden bij de eerste build uit NuGet hersteld en in de container opgenomen.

> **Opmerking** Klassenbibliotheken (`<OutputType>Library</OutputType>`) kunnen niet op zichzelf in een container worden verpakt. Verwijs naar de bibliotheek vanuit een toepassingsproject en bouw de toepassing.

Als de map meerdere projectbestanden bevat, bouwt .code 18 LTS het eerste in alfabetische volgorde. Oplossingsbestanden (`.sln`) worden niet gebruikt.

## Uitvoeren op andere computers

De container is frameworkafhankelijk: de computer die hem uitvoert, heeft de **.NET Desktop Runtime** nodig. Redistributable biedt aan om die te installeren wanneer hij voor het eerst nodig is. Omdat de build `RollForward=LatestMajor` instelt, werkt een programma dat voor .NET 8 is gebouwd ook met een nieuwere runtime.

## Problemen oplossen

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
Het project richt zich op een nieuwere .NET-versie dan de geïnstalleerde SDK. Installeer de nieuwste SDK, of wijzig `<TargetFramework>` in het projectbestand naar een versie die je hebt, bijvoorbeeld `net8.0-windows`.

**De Windows Forms-ontwerper ontbreekt.**
.code 18 LTS bewerkt formulieren als code. Maak en plaats besturingselementen in de constructor van het formulier, zoals het sjabloon doet.

**Een WPF- of Windows Forms-app start niet en er verschijnt niets.**
Kijk in het venster **Uitvoer**. Een uitzondering die optreedt voordat het eerste venster opent, wordt daar weergegeven, en de **Foutenlijst** verwijst naar de regel als de stacktracering die bevat.

## Meer informatie

* [.NET-documentatie](https://learn.microsoft.com/dotnet/)
* [C#-handleiding](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [F#-handleiding](https://learn.microsoft.com/dotnet/fsharp/)
* [Visual Basic-handleiding](https://learn.microsoft.com/dotnet/visual-basic/)
