# .NET SDK

.NET SDK kompiluje projekty w językach C#, F# i Visual Basic: aplikacje konsolowe, Windows Forms i WPF. .code 18 LTS uruchamia `dotnet publish` i pakuje opublikowaną aplikację do kontenera.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **.NET SDK**. .code 18 LTS instaluje bieżące wydanie z długoterminowym wsparciem (LTS): około 290 MB do pobrania i 850 MB na dysku. Systemowa instalacja .NET pozostaje bez zmian.

.NET SDK zainstalowany wcześniej w `C:\Program Files\dotnet`, na przykład razem z Visual Studio, jest wykrywany i używany.

## Tworzenie projektu

| Szablon | Zawartość |
|---|---|
| [Aplikacja konsolowa (C#)](code18:new/csharp-console) | `Program.cs`, który wczytuje wiersz i wypisuje odpowiedź |
| [Aplikacja Windows Forms (C#)](code18:new/csharp-winforms) | `MainForm.cs` z polem tekstowym i przyciskiem tworzonymi w kodzie |
| [Aplikacja WPF (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` z plikiem code-behind |
| [Aplikacja konsolowa (F#)](code18:new/fsharp-console) | `Program.fs` |
| [Aplikacja Windows Forms (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` z polem tekstowym i przyciskiem |

Szablony są przeznaczone dla najnowszej wersji .NET zainstalowanej na tym komputerze.

Możesz też otworzyć dowolny istniejący folder z plikiem `.csproj`, `.fsproj` lub `.vbproj`.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS uruchamia:

```
dotnet publish <projekt> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

do `bin\Release` (i pakuje go do `<Nazwa>.code18`, gdy wybrano taki wynik). Błędy kompilatora C#, F# lub Visual Basic pojawiają się na liście błędów razem z kodem, na przykład `CS0103`.

* **Aplikacje konsolowe** (`<OutputType>Exe</OutputType>`) działają w oknie Dane wyjściowe. Tekst wpisany w wierszu wejścia trafia do `Console.ReadLine`.
* **Aplikacje Windows Forms i WPF** (`<OutputType>WinExe</OutputType>`) otwierają własne okno. To, co wypisują przez `Console.WriteLine` lub `Debug.WriteLine`, nadal pojawia się w oknie Dane wyjściowe.

Pakiety wymienione w pliku projektu (`<PackageReference>`) są pobierane z NuGet przy pierwszej kompilacji i trafiają do kontenera.

> **Uwaga** Biblioteki klas (`<OutputType>Library</OutputType>`) nie mogą być pakowane samodzielnie. Dodaj odwołanie do biblioteki w projekcie aplikacji i skompiluj aplikację.

Jeśli folder zawiera kilka plików projektu, .code 18 LTS kompiluje pierwszy w kolejności alfabetycznej. Pliki rozwiązań (`.sln`) nie są używane.

## Uruchamianie na innych komputerach

Kontener jest zależny od platformy: na komputerze, który go uruchamia, musi być zainstalowany **.NET Desktop Runtime**. Redistributable proponuje jego instalację, gdy jest potrzebny po raz pierwszy. Kompilacja ustawia `RollForward=LatestMajor`, więc program zbudowany dla .NET 8 działa także na nowszym środowisku.

## Rozwiązywanie problemów

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
Projekt jest przeznaczony dla nowszej wersji .NET niż zainstalowany SDK. Zainstaluj nowszy SDK albo zmień `<TargetFramework>` w pliku projektu na posiadaną wersję, na przykład `net8.0-windows`.

**Brak projektanta Windows Forms.**
.code 18 LTS edytuje formularze jako kod. Twórz i rozmieszczaj kontrolki w konstruktorze formularza, tak jak w szablonie.

**Aplikacja WPF lub Windows Forms nie startuje i nic się nie pojawia.**
Sprawdź okno Dane wyjściowe. Wyjątek zgłoszony przed otwarciem pierwszego okna jest tam wypisywany, a lista błędów prowadzi do wiersza, jeśli stos wywołań go zawiera.

## Więcej informacji

* [Dokumentacja .NET](https://learn.microsoft.com/pl-pl/dotnet/)
* [Przewodnik po C#](https://learn.microsoft.com/pl-pl/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/pl-pl/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/pl-pl/dotnet/desktop/wpf/)
* [Przewodnik po F#](https://learn.microsoft.com/pl-pl/dotnet/fsharp/)
* [Przewodnik po Visual Basic](https://learn.microsoft.com/pl-pl/dotnet/visual-basic/)
