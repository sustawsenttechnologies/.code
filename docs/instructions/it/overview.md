# Introduzione a .code 18 LTS

.code 18 LTS compila un progetto con il compilatore del linguaggio e scrive normali file di programma in `bin\<configurazione>` (Python viene eseguito dai suoi file `.py`). Se nella barra degli strumenti scegli **.code18** o **.code** invece di **Nativo**, il risultato viene inoltre impacchettato in un unico file che si avvia con un doppio clic su qualsiasi computer con il .code 18 Redistributable.

## Crea il primo progetto

1. Seleziona **File > Nuovo progetto** (<kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>N</kbd>).
2. Scegli un modello. Un modello con **Richiede ...** ha bisogno di un linguaggio o strumento non ancora installato; seleziona **Installa ora** per aggiungerlo.
3. Inserisci un nome e una posizione e seleziona **Crea**.
4. Premi <kbd>F5</kbd> per compilare ed eseguire.

Il programma viene eseguito nella finestra **Output**. Scrivi nella riga di input in basso per inviare testo al programma.

[Crea un'app console C#](code18:new/csharp-console) · [Crea un programma Rust](code18:new/rust-console) · [Crea un programma C++](code18:new/cpp-console)

## Come funziona una compilazione

Durante la compilazione .code 18 LTS esamina i file nella cartella del progetto e sceglie un compilatore:

| File nella cartella | Compilatore .code 18 LTS | Strumento eseguito |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` o `main.zig` | Zig | `zig build` o `zig build-exe` |
| `*.c`, `*.cpp` | C e C++ | MSVC `cl`, Clang o `zig cc` |
| `package.json` | Node.js o Electron | `node --check`, e `npm run build` se il progetto ha uno script di build |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` o `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` e `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | compilatore Python di .code 18 LTS |
| `*.php`, `*.rb` | PHP, Ruby | controllo della sintassi con `php -l` o `ruby -wc` |

Errori e avvisi del compilatore compaiono in **Elenco errori**. Fai doppio clic su una voce per andare alla riga.

## Scegli un formato contenitore

| Formato | Quando usarlo |
|---|---|
| `.code18` | Build quotidiane. I programmi Python caricano ogni funzione alla prima chiamata, quindi i programmi grandi si avviano prima. |
| `.code` | Distribuzione. Compresso per ottenere il file più piccolo. |

Entrambi i formati contengono lo stesso programma. Alla prima esecuzione di un contenitore il Redistributable lo estrae una volta in una cache; le esecuzioni successive partono direttamente dalla cache.

## Debug e Release

| Configurazione | Cosa cambia |
|---|---|
| Release | I compilatori ottimizzano il programma. Nessuna informazione di debug. |
| Debug | Ottimizzazioni disattivate e informazioni di debug mantenute, così messaggi di errore e stack trace puntano alle righe giuste. |

## Eseguire i programmi su altri computer

Invia il file `.code` o `.code18`. Sull'altro computer installa il .code 18 Redistributable e fai doppio clic sul file. I programmi nativi non richiedono altro; gli altri richiedono il proprio runtime e il Redistributable propone di installarlo se manca.

| Linguaggio | Cosa serve all'altro computer |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Niente |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno o Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP o Ruby |

## Linguaggi e strumenti

Ogni linguaggio ha una pagina in Istruzioni:

* Desktop Windows: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Codice nativo: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript e web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Scripting: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Piattaforma Java: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Multipiattaforma: [Dart](code18:topic/dart)

Per aggiungere o rimuovere linguaggi seleziona **Strumenti > Linguaggi e strumenti**. [Apri Linguaggi e strumenti](code18:tools)

Gli strumenti scaricati da .code 18 LTS sono salvati in:

```
{{toolchains}}
```

Gli strumenti già installati vengono rilevati e usati dove si trovano. Dopo aver installato uno strumento fuori da .code 18 LTS seleziona **Strumenti > Rileva di nuovo gli strumenti installati**.

## Scorciatoie da tastiera

| Scorciatoia | Comando |
|---|---|
| <kbd>F5</kbd> | Compila ed esegui |
| <kbd>F6</kbd> o <kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>B</kbd> | Compila |
| <kbd>Maiusc</kbd>+<kbd>F5</kbd> | Arresta |
| <kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>N</kbd> | Nuovo progetto |
| <kbd>Ctrl</kbd>+<kbd>Maiusc</kbd>+<kbd>O</kbd> | Apri cartella |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Istruzioni |
| <kbd>F1</kbd> | Riquadro comandi dell'editor |
