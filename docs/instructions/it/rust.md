# Rust

Rust è un linguaggio di programmazione di sistema che produce codice nativo veloce senza garbage collector. .code 18 LTS installa la toolchain stabile con rustup e compila i progetti con Cargo.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Rust**. .code 18 LTS esegue il file ufficiale `rustup-init.exe` e installa la toolchain stabile nella cartella indicata sopra (circa 260 MB da scaricare). Il `PATH` e il profilo utente non vengono modificati.

* Quando sono installati gli [MSVC Build Tools](code18:topic/msvc), Rust usa la toolchain `x86_64-pc-windows-msvc` e il linker Microsoft.
* Altrimenti usa la toolchain autonoma `x86_64-pc-windows-gnu`, che non richiede altro.

Un'installazione di Rust in `%USERPROFILE%\.cargo` viene rilevata e usata.

## Creare un progetto

[Crea un programma Rust](code18:new/rust-console). Il modello contiene:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` usa l'edizione 2024. Aggiungi le dipendenze in `[dependencies]`:

```toml
[dependencies]
rand = "0.9"
```

Cargo le scarica da crates.io alla compilazione successiva.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS esegue:

```
cargo build --release --message-format=short
```

e copia `target\release\<name>.exe`, insieme alle eventuali DLL accanto, in `bin\Release` (inserito in `<name>.code18` quando è selezionato questo formato). Il nome del programma deriva da `[[bin]] name` o `[package] name` in `Cargo.toml`.

Gli errori del compilatore compaiono nell'**Elenco errori** con il loro codice, ad esempio `E0308`. La configurazione Debug esegue `cargo build` senza `--release`.

Un singolo file `.rs` senza `Cargo.toml` viene compilato direttamente con `rustc`.

### Applicazioni Windows

Per compilare un programma senza finestra di console, ad esempio con un crate per interfacce grafiche, aggiungi questa riga all'inizio di `src\main.rs`:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS la rileva ed esegue il programma come applicazione con finestra.

## Esecuzione su altri computer

I programmi Rust sono eseguibili nativi. Sull'altro computer basta il Redistributable.

## Risoluzione dei problemi

**error: linker `link.exe` not found.**
È stata scelta la toolchain MSVC, ma i Build Tools sono stati rimossi. Reinstalla Rust da **Strumenti > Linguaggi e strumenti** perché passi alla toolchain GNU, oppure installa gli MSVC Build Tools.

**La prima compilazione richiede molto tempo.**
Cargo compila ogni dipendenza una sola volta. Le compilazioni successive riutilizzano i risultati nella cartella `target`.

**Il programma è andato in panic.**
L'**Elenco errori** mostra il file e la riga del messaggio di panic. Fai doppio clic per andare al codice. Compila con la configurazione Debug per mantenere attivi i controlli di overflow e le asserzioni di debug mentre cerchi la causa.

## Altre informazioni

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Libreria standard](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
