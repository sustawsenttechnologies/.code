# Rust

Rust to język programowania systemowego, który kompiluje się do szybkiego kodu natywnego bez odśmiecania pamięci. .code 18 LTS instaluje stabilny zestaw narzędzi przez rustup i kompiluje projekty za pomocą Cargo.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Rust**. .code 18 LTS uruchamia oficjalny `rustup-init.exe` i instaluje stabilny zestaw narzędzi w powyższym folderze (około 260 MB do pobrania). Zmienna `PATH` i profil użytkownika pozostają bez zmian.

* Gdy zainstalowano [MSVC Build Tools](code18:topic/msvc), Rust używa zestawu `x86_64-pc-windows-msvc` i konsolidatora Microsoft.
* W przeciwnym razie używa samodzielnego zestawu `x86_64-pc-windows-gnu`, który nie wymaga niczego więcej.

Instalacja Rusta w `%USERPROFILE%\.cargo` jest wykrywana i używana.

## Tworzenie projektu

[Utwórz program w Rust](code18:new/rust-console). Szablon zawiera:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` używa edycji 2024. Zależności dodaje się w sekcji `[dependencies]`:

```toml
[dependencies]
rand = "0.9"
```

Cargo pobierze je z crates.io przy następnej kompilacji.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS uruchamia:

```
cargo build --release --message-format=short
```

i kopiuje `target\release\<nazwa>.exe` razem z sąsiednimi bibliotekami DLL do `bin\Release` (pakowany do `<nazwa>.code18`, gdy wybrano taki wynik). Nazwa programu pochodzi z `[[bin]] name` lub `[package] name` w `Cargo.toml`.

Błędy kompilatora pojawiają się na liście błędów razem z kodem, na przykład `E0308`. Konfiguracja Debug uruchamia `cargo build` bez `--release`.

Pojedynczy plik `.rs` bez `Cargo.toml` jest kompilowany bezpośrednio przez `rustc`.

### Aplikacje okienkowe

Aby zbudować program bez okna konsoli, na przykład z biblioteką GUI, dodaj na początku `src\main.rs` wiersz:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS go wykryje i uruchomi program jako aplikację okienkową.

## Uruchamianie na innych komputerach

Programy w Rust są natywnymi plikami wykonywalnymi. Na drugim komputerze wystarczy Redistributable.

## Rozwiązywanie problemów

**error: linker `link.exe` not found.**
Wybrano zestaw MSVC, ale Build Tools zostały odinstalowane. Zainstaluj Rusta ponownie w **Narzędzia > Języki i narzędzia**, aby przełączył się na zestaw GNU, albo zainstaluj MSVC Build Tools.

**Pierwsza kompilacja trwa długo.**
Cargo kompiluje każdą zależność jeden raz. Kolejne kompilacje korzystają z wyników zapisanych w folderze `target`.

**Program zakończył się paniką (panic).**
Lista błędów pokazuje plik i wiersz z komunikatu. Kliknij pozycję dwukrotnie, aby przejść do kodu. Szukając przyczyny, kompiluj w konfiguracji Debug, w której kontrola przepełnień i asercje debugowania są włączone.

## Więcej informacji

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Biblioteka standardowa](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
