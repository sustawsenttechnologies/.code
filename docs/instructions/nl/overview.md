# Aan de slag met .code 18 LTS

.code 18 LTS compileert een project met de eigen compiler van de taal en schrijft gewone programmabestanden naar `bin\<configuratie>` (Python draait vanuit de `.py`-bestanden). Kies je in de werkbalk **.code18** of **.code** in plaats van **Native**, dan wordt het resultaat ook verpakt in één bestand dat met een dubbelklik start op elke computer met de .code 18 Redistributable.

## Je eerste project maken

1. Kies **Bestand > Nieuw project** (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>).
2. Kies een sjabloon. Een sjabloon met **Vereist ...** heeft een taal of hulpprogramma nodig dat nog niet is geïnstalleerd; kies **Nu installeren** om het toe te voegen.
3. Voer een naam en een locatie in en kies **Maken**.
4. Druk op <kbd>F5</kbd> om te bouwen en uit te voeren.

Het programma draait in het venster **Uitvoer**. Typ in de invoerregel onderaan om tekst naar het programma te sturen.

[Een C#-consoletoepassing maken](code18:new/csharp-console) · [Een Rust-programma maken](code18:new/rust-console) · [Een C++-programma maken](code18:new/cpp-console)

## Hoe een build werkt

Bij het bouwen bekijkt .code 18 LTS de bestanden in de projectmap en kiest een compiler:

| Bestanden in de map | .code 18 LTS-compiler | Uitgevoerd hulpprogramma |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` of `main.zig` | Zig | `zig build` of `zig build-exe` |
| `*.c`, `*.cpp` | C en C++ | MSVC `cl`, Clang of `zig cc` |
| `package.json` | Node.js of Electron | `node --check`, en `npm run build` als het project een buildscript heeft |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` of `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` en `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | Python-compiler van .code 18 LTS |
| `*.php`, `*.rb` | PHP, Ruby | syntaxiscontrole met `php -l` of `ruby -wc` |

Fouten en waarschuwingen van de compiler verschijnen in de **Foutenlijst**. Dubbelklik op een item om naar de regel te gaan.

## Een containerindeling kiezen

| Indeling | Gebruik |
|---|---|
| `.code18` | Dagelijkse builds. Python-programma's laden elke functie bij de eerste aanroep, zodat grote programma's sneller starten. |
| `.code` | Distributie. Gecomprimeerd voor het kleinste bestand. |

Beide indelingen bevatten hetzelfde programma. Bij de eerste uitvoering pakt de Redistributable de container eenmalig uit naar een cache; latere uitvoeringen starten direct vanuit de cache.

## Debug en Release

| Configuratie | Wat verandert |
|---|---|
| Release | De compilers optimaliseren het programma. Geen foutopsporingsinformatie. |
| Debug | Optimalisaties uit en foutopsporingsinformatie behouden, zodat foutmeldingen en stacktraces naar de juiste regels wijzen. |

## Programma's op andere computers uitvoeren

Stuur het `.code`- of `.code18`-bestand. Installeer op de andere computer de .code 18 Redistributable en dubbelklik op het bestand. Native programma's hebben verder niets nodig; de andere hebben hun runtime nodig en de Redistributable biedt aan die te installeren als hij ontbreekt.

| Taal | Wat de andere computer nodig heeft |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Niets |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno of Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP of Ruby |

## Talen en hulpprogramma's

Elke taal heeft een pagina in Instructies:

* Windows-desktop: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Native code: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript en web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Scripting: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Java-platform: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Platformonafhankelijk: [Dart](code18:topic/dart)

Kies **Extra > Talen en hulpprogramma's** om talen toe te voegen of te verwijderen. [Talen en hulpprogramma's openen](code18:tools)

Hulpprogramma's die .code 18 LTS downloadt, worden opgeslagen in:

```
{{toolchains}}
```

Al geïnstalleerde hulpprogramma's worden gedetecteerd en gebruikt waar ze staan. Kies na het installeren van een hulpprogramma buiten .code 18 LTS **Extra > Geïnstalleerde hulpprogramma's opnieuw detecteren**.

## Sneltoetsen

| Sneltoets | Opdracht |
|---|---|
| <kbd>F5</kbd> | Bouwen en uitvoeren |
| <kbd>F6</kbd> of <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | Bouwen |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | Stoppen |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | Nieuw project |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | Map openen |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Instructies |
| <kbd>F1</kbd> | Opdrachtenpalet van de editor |
