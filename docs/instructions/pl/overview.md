# Wprowadzenie do .code 18 LTS

.code 18 LTS kompiluje projekt kompilatorem danego języka i zapisuje zwykłe pliki programu w `bin\<konfiguracja>` (Python działa ze swoich plików `.py`). Gdy na pasku narzędzi zamiast **Natywnie** wybrano **.code18** lub **.code**, wynik jest dodatkowo pakowany do jednego pliku, który uruchamia się dwukrotnym kliknięciem na każdym komputerze z pakietem .code 18 Redistributable.

Ta strona opisuje przebieg kompilacji, przeznaczenie obu formatów kontenera i miejsce, w którym znajdziesz instrukcje dla poszczególnych języków.

## Utwórz pierwszy projekt

1. Wybierz **Plik > Nowy projekt** (<kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd>).
2. Wybierz szablon. Szablon z dopiskiem **Wymaga ...** potrzebuje języka lub narzędzia, którego jeszcze nie zainstalowano. Wybierz **Zainstaluj teraz**, aby je dodać.
3. Wpisz nazwę i lokalizację, a następnie wybierz **Utwórz**.
4. Naciśnij <kbd>F5</kbd>, aby skompilować i uruchomić program.

Program działa w oknie **Dane wyjściowe**. Tekst wpisany w wierszu wejścia u dołu okna trafia do programu.

[Utwórz aplikację konsolową C#](code18:new/csharp-console) · [Utwórz program w Rust](code18:new/rust-console) · [Utwórz program w C++](code18:new/cpp-console)

## Jak przebiega kompilacja

Przy kompilacji .code 18 LTS sprawdza pliki w folderze projektu i wybiera kompilator:

| Pliki w folderze | Typ projektu | Uruchamiany kompilator |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` lub `main.zig` | Zig | `zig build` lub `zig build-exe` |
| `*.c`, `*.cpp` | C i C++ | MSVC `cl`, Clang lub `zig cc` |
| `package.json` | Node.js lub Electron | `node --check` oraz `npm run build`, jeśli projekt ma skrypt `build` |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` lub `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` i `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | kompilator Pythona .code 18 LTS |
| `*.php`, `*.rb` | PHP, Ruby | kontrola składni przez `php -l` lub `ruby -wc` |

Błędy i ostrzeżenia kompilatora pojawiają się w oknie **Lista błędów**. Kliknij pozycję dwukrotnie, aby przejść do wiersza.

Kontener jest zapisywany w folderze `bin\Release` lub `bin\Debug` wewnątrz projektu, zależnie od konfiguracji wybranej na pasku narzędzi.

> **Uwaga** Jeśli pasek stanu pokazuje inny język, niż oczekujesz, otwórz sam folder projektu, a nie folder nadrzędny. .code 18 LTS kompiluje folder, w którym leży plik projektu.

## Wybierz format kontenera

Format wybierasz na pasku narzędzi, obok konfiguracji.

| Format | Zastosowanie |
|---|---|
| `.code18` | Codzienna praca. Programy w Pythonie ładują każdą funkcję dopiero przy pierwszym wywołaniu, więc duże programy startują szybciej. Pozostałe programy są kompresowane z myślą o szybkości. |
| `.code` | Dystrybucja. Kompresja daje najmniejszy rozmiar pliku. |

Oba formaty zawierają ten sam program i działają tak samo. Przy pierwszym uruchomieniu kontener aplikacji jest jednorazowo rozpakowywany do pamięci podręcznej, a kolejne uruchomienia startują bezpośrednio z niej.

## Debug i Release

| Konfiguracja | Co się zmienia |
|---|---|
| Release | Kompilatory optymalizują program. Informacje debugowania są pomijane. |
| Debug | Optymalizacje są wyłączone, a informacje debugowania zachowane, więc komunikaty o błędach i stosy wywołań wskazują właściwe wiersze. |

## Uruchamianie programów na innych komputerach

Wyślij plik `.code` lub `.code18`. Na drugim komputerze zainstaluj .code 18 Redistributable i kliknij plik dwukrotnie.

Programy skompilowane do kodu natywnego nie potrzebują niczego więcej. Pozostałe wymagają swojego środowiska uruchomieniowego. Jeśli go brakuje, Redistributable podaje jego nazwę i proponuje instalację.

| Język | Co jest potrzebne na drugim komputerze |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Nic |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno lub Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP lub Ruby |

## Języki i narzędzia

Każdy język ma własną stronę w Instrukcjach. Wybierz język z listy po lewej albo otwórz jedną z poniższych stron:

* Pulpit Windows: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Kod natywny: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript i web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Języki skryptowe: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Platforma Java: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Wieloplatformowe: [Dart](code18:topic/dart)

Aby dodać lub usunąć języki, wybierz **Narzędzia > Języki i narzędzia**. [Otwórz Języki i narzędzia](code18:tools)

Narzędzia pobrane przez .code 18 LTS są przechowywane w folderze:

```
{{toolchains}}
```

Narzędzia zainstalowane wcześniej na tym komputerze są wykrywane i używane z ich obecnej lokalizacji. Po zainstalowaniu narzędzia poza .code 18 LTS wybierz **Narzędzia > Wykryj ponownie zainstalowane narzędzia**.

## Skróty klawiaturowe

| Skrót | Polecenie |
|---|---|
| <kbd>F5</kbd> | Kompiluj i uruchom |
| <kbd>F6</kbd> lub <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>B</kbd> | Kompiluj |
| <kbd>Shift</kbd>+<kbd>F5</kbd> | Zatrzymaj |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>N</kbd> | Nowy projekt |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>O</kbd> | Otwórz folder |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Instrukcje |
| <kbd>F1</kbd> | Paleta poleceń edytora |
