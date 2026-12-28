# Erste Schritte mit .code 18 LTS

.code 18 LTS erstellt ein Projekt mit dem Compiler der jeweiligen Sprache und schreibt normale Programmdateien nach `bin\<Konfiguration>` (Python läuft aus seinen `.py`-Dateien). Ist in der Symbolleiste statt **Nativ** das Format **.code18** oder **.code** ausgewählt, wird das Ergebnis zusätzlich in eine einzige Datei gepackt, die auf jedem Computer mit der .code 18 Redistributable per Doppelklick startet.

Diese Seite erklärt, wie das Erstellen funktioniert, wofür die beiden Containerformate gedacht sind und wo Sie die Anleitungen für jede Sprache finden.

## Das erste Projekt erstellen

1. Wählen Sie **Datei > Neues Projekt** (<kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>N</kbd>).
2. Wählen Sie eine Vorlage. Eine Vorlage mit **Benötigt ...** braucht eine Sprache oder ein Tool, das noch nicht installiert ist; wählen Sie **Jetzt installieren**, um es hinzuzufügen.
3. Geben Sie einen Namen und einen Speicherort ein und wählen Sie **Erstellen**.
4. Drücken Sie <kbd>F5</kbd>, um das Projekt zu erstellen und auszuführen.

Das Programm läuft im Fenster **Ausgabe**. Text, den Sie in die Eingabezeile unten im Fenster eingeben, wird an das Programm gesendet.

[C#-Konsolen-App erstellen](code18:new/csharp-console) · [Rust-Programm erstellen](code18:new/rust-console) · [C++-Programm erstellen](code18:new/cpp-console)

## So funktioniert das Erstellen

Beim Erstellen prüft .code 18 LTS die Dateien im Projektordner und wählt einen Builder:

| Dateien im Ordner | Builder | Ausgeführter Compiler |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` oder `main.zig` | Zig | `zig build` oder `zig build-exe` |
| `*.c`, `*.cpp` | C und C++ | MSVC `cl`, Clang oder `zig cc` |
| `package.json` | Node.js oder Electron | `node --check` und `npm run build`, wenn das Projekt ein Build-Skript hat |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` oder `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` und `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | .code 18 LTS Python-Compiler |
| `*.php`, `*.rb` | PHP, Ruby | Syntaxprüfung mit `php -l` oder `ruby -wc` |

Fehler und Warnungen des Compilers erscheinen in der **Fehlerliste**. Doppelklicken Sie auf einen Eintrag, um zur Zeile zu springen.

Der Container wird je nach der in der Symbolleiste gewählten Konfiguration nach `bin\Release` oder `bin\Debug` im Projektordner geschrieben.

> **Hinweis** Zeigt die Statusleiste eine unerwartete Sprache an, öffnen Sie den Projektordner selbst und nicht einen übergeordneten Ordner. .code 18 LTS erstellt den Ordner, der die Projektdatei enthält.

## Containerformat wählen

Wählen Sie das Format in der Symbolleiste neben der Konfiguration.

| Format | Verwendung |
|---|---|
| `.code18` | Alltägliche Builds. Python-Programme laden jede Funktion erst beim ersten Aufruf, sodass große Programme schneller starten. Andere Programme werden auf Geschwindigkeit komprimiert. |
| `.code` | Weitergabe. Auf die kleinste Dateigröße komprimiert. |

Beide Formate enthalten dasselbe Programm und laufen gleich. Beim ersten Start eines Anwendungscontainers entpackt die Redistributable ihn einmal in einen Cache; spätere Starts laufen direkt aus dem Cache.

## Debug und Release

| Konfiguration | Was sich ändert |
|---|---|
| Release | Die Compiler optimieren das Programm. Debuginformationen werden weggelassen. |
| Debug | Optimierungen sind ausgeschaltet und Debuginformationen bleiben erhalten, sodass Fehlermeldungen und Stapelüberwachungen auf die richtigen Zeilen zeigen. |

## Programme auf anderen Computern ausführen

Senden Sie die `.code`- oder `.code18`-Datei. Installieren Sie auf dem anderen Computer die .code 18 Redistributable und doppelklicken Sie auf die Datei.

Programme, die in nativen Code kompiliert werden, brauchen nichts weiter. Andere Programme benötigen ihre Laufzeit. Fehlt eine Laufzeit, nennt die Redistributable sie und bietet die Installation an.

| Sprache | Was der andere Computer braucht |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Nichts |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno oder Bun |
| Java, Kotlin | Java-Laufzeit |
| Python, PHP, Ruby | Python, PHP oder Ruby |

## Sprachen und Tools

Jede Sprache hat in den Anleitungen eine eigene Seite. Wählen Sie eine Sprache in der Liste links aus oder öffnen Sie eine davon:

* Windows-Desktop: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Nativer Code: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript und Web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Skriptsprachen: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java-Plattform: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Plattformübergreifend: [Dart](code18:topic/dart)

Um Sprachen hinzuzufügen oder zu entfernen, wählen Sie **Extras > Sprachen und Tools**. [Sprachen und Tools öffnen](code18:tools)

Tools, die .code 18 LTS herunterlädt, werden hier gespeichert:

```
{{toolchains}}
```

Tools, die bereits auf diesem Computer installiert waren, werden erkannt und an ihrem Ort verwendet. Wenn Sie ein Tool außerhalb von .code 18 LTS installiert haben, wählen Sie **Extras > Installierte Tools neu erkennen**.

## Tastenkombinationen

| Tastenkombination | Befehl |
|---|---|
| <kbd>F5</kbd> | Erstellen und ausführen |
| <kbd>F6</kbd> oder <kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>B</kbd> | Erstellen |
| <kbd>Umschalt</kbd>+<kbd>F5</kbd> | Anhalten |
| <kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>N</kbd> | Neues Projekt |
| <kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>O</kbd> | Ordner öffnen |
| <kbd>Strg</kbd>+<kbd>F1</kbd> | Anleitungen |
| <kbd>F1</kbd> | Befehlspalette des Editors |
