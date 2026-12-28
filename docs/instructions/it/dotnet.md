# .NET SDK

.NET SDK compila progetti C#, F# e Visual Basic: app console, app Windows Forms e app WPF. .code 18 LTS esegue `dotnet publish` e inserisce l'applicazione pubblicata in un contenitore.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **.NET SDK**. .code 18 LTS installa la versione con supporto a lungo termine corrente (circa 290 MB da scaricare, 850 MB su disco). L'installazione di .NET a livello di sistema non viene modificata.

Un .NET SDK già installato in `C:\Program Files\dotnet`, ad esempio con Visual Studio, viene rilevato e usato.

## Creare un progetto

| Modello | Contenuto |
|---|---|
| [App console (C#)](code18:new/csharp-console) | `Program.cs` che legge una riga e scrive una risposta |
| [App Windows Forms (C#)](code18:new/csharp-winforms) | `MainForm.cs` con una casella di testo e un pulsante, creati nel codice |
| [App WPF (C#)](code18:new/csharp-wpf) | `MainWindow.xaml` con code-behind |
| [App console (F#)](code18:new/fsharp-console) | `Program.fs` |
| [App Windows Forms (Visual Basic)](code18:new/vb-winforms) | `MainForm.vb` con una casella di testo e un pulsante |

I modelli usano la versione di .NET più recente installata su questo computer.

Puoi anche aprire qualsiasi cartella esistente che contenga un file `.csproj`, `.fsproj` o `.vbproj`.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS esegue:

```
dotnet publish <project> -c Release --self-contained false -p:UseAppHost=true -p:RollForward=LatestMajor
```

in `bin\Release` (e lo inserisce in `<Nome>.code18` quando è selezionato questo formato). Gli errori del compilatore C#, F# o Visual Basic compaiono nell'**Elenco errori** con il loro codice, ad esempio `CS0103`.

* **Le app console** (`<OutputType>Exe</OutputType>`) vengono eseguite nella finestra **Output**. Il testo scritto nella riga di input arriva a `Console.ReadLine`.
* **Le app Windows Forms e WPF** (`<OutputType>WinExe</OutputType>`) aprono una finestra propria. Ciò che scrivono con `Console.WriteLine` o `Debug.WriteLine` compare comunque nella finestra **Output**.

I pacchetti elencati nel file di progetto (`<PackageReference>`) vengono ripristinati da NuGet alla prima compilazione e inclusi nel contenitore.

> **Nota** Le librerie di classi (`<OutputType>Library</OutputType>`) non possono essere inserite in un contenitore da sole. Fai riferimento alla libreria da un progetto di applicazione e compila l'applicazione.

Se la cartella contiene più file di progetto, .code 18 LTS compila il primo in ordine alfabetico. I file di soluzione (`.sln`) non vengono usati.

## Esecuzione su altri computer

Il contenitore dipende dal framework: richiede il **.NET Desktop Runtime** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve. Poiché la compilazione imposta `RollForward=LatestMajor`, un programma compilato per .NET 8 funziona anche con un runtime più recente.

## Risoluzione dei problemi

**NETSDK1045: The current .NET SDK does not support targeting .NET X.**
Il progetto è destinato a una versione di .NET più recente dell'SDK installato. Installa l'SDK più recente oppure cambia `<TargetFramework>` nel file di progetto in una versione disponibile, ad esempio `net8.0-windows`.

**Manca la finestra di progettazione di Windows Forms.**
.code 18 LTS modifica i form come codice. Crea e disponi i controlli nel costruttore del form, come fa il modello.

**Un'app WPF o Windows Forms non si avvia e non viene mostrato nulla.**
Controlla la finestra **Output**. Un'eccezione generata prima che si apra la prima finestra viene stampata lì, e l'**Elenco errori** rimanda alla riga quando l'analisi dello stack la contiene.

## Altre informazioni

* [Documentazione di .NET](https://learn.microsoft.com/dotnet/)
* [Guida a C#](https://learn.microsoft.com/dotnet/csharp/)
* [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/)
* [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/)
* [Guida a F#](https://learn.microsoft.com/dotnet/fsharp/)
* [Guida a Visual Basic](https://learn.microsoft.com/dotnet/visual-basic/)
