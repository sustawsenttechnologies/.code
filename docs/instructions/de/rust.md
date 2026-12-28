# Rust

Rust ist eine Systemprogrammiersprache, die schnellen nativen Code ohne Garbage Collector erzeugt. .code 18 LTS installiert die stabile Toolchain mit rustup und erstellt Projekte mit Cargo.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Rust**. .code 18 LTS führt das offizielle `rustup-init.exe` aus und installiert die stabile Toolchain in den oben angezeigten Ordner (etwa 260 MB Download). Ihr `PATH` und Ihr Benutzerprofil werden nicht geändert.

* Wenn die [MSVC Build Tools](code18:topic/msvc) installiert sind, verwendet Rust die Toolchain `x86_64-pc-windows-msvc` und den Microsoft-Linker.
* Andernfalls verwendet es die eigenständige Toolchain `x86_64-pc-windows-gnu`, die nichts weiter benötigt.

Eine Rust-Installation in `%USERPROFILE%\.cargo` wird erkannt und verwendet.

## Projekt erstellen

[Rust-Programm erstellen](code18:new/rust-console). Die Vorlage enthält:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` verwendet die Edition 2024. Fügen Sie Abhängigkeiten unter `[dependencies]` hinzu:

```toml
[dependencies]
rand = "0.9"
```

Cargo lädt sie beim nächsten Erstellen von crates.io herunter.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS führt Folgendes aus:

```
cargo build --release --message-format=short
```

und kopiert `target\release\<name>.exe` zusammen mit den DLLs daneben nach `bin\Release` (in `<name>.code18` gepackt, wenn dieses Ausgabeformat gewählt ist). Der Programmname stammt aus `[[bin]] name` oder `[package] name` in `Cargo.toml`.

Compilerfehler erscheinen mit ihrem Code, etwa `E0308`, in der **Fehlerliste**. Die Konfiguration Debug führt `cargo build` ohne `--release` aus.

Eine einzelne `.rs`-Datei ohne `Cargo.toml` wird direkt mit `rustc` kompiliert.

### Windows-Anwendungen

Um ein Programm ohne Konsolenfenster zu erstellen, etwa mit einer GUI-Crate, fügen Sie diese Zeile am Anfang von `src\main.rs` ein:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS erkennt dies und führt das Programm als Fensteranwendung aus.

## Auf anderen Computern ausführen

Rust-Programme sind native Programmdateien. Der andere Computer braucht nur die Redistributable.

## Problembehandlung

**error: linker `link.exe` not found.**
Die MSVC-Toolchain wurde gewählt, aber die Build Tools wurden entfernt. Installieren Sie Rust über **Extras > Sprachen und Tools** neu, damit es zur GNU-Toolchain wechselt, oder installieren Sie die MSVC Build Tools.

**Das erste Erstellen dauert lange.**
Cargo kompiliert jede Abhängigkeit einmal. Spätere Builds verwenden die Ergebnisse im Ordner `target` wieder.

**Das Programm hat eine Panic ausgelöst.**
Die **Fehlerliste** zeigt Datei und Zeile aus der Panic-Meldung. Doppelklicken Sie, um zum Code zu springen. Erstellen Sie mit der Konfiguration Debug, damit Überlaufprüfungen und Debug-Assertions aktiv bleiben, während Sie die Ursache suchen.

## Weitere Informationen

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Standardbibliothek](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
