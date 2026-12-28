# Rust

Rust is een programmeertaal voor systemen die snelle systeemeigen code oplevert zonder garbage collector. .code 18 LTS installeert de stabiele toolchain met rustup en bouwt projecten met Cargo.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Rust**. .code 18 LTS voert de officiële `rustup-init.exe` uit en installeert de stabiele toolchain in de map hierboven (ongeveer 260 MB downloaden). Je `PATH` en gebruikersprofiel worden niet gewijzigd.

* Wanneer de [MSVC Build Tools](code18:topic/msvc) zijn geïnstalleerd, gebruikt Rust de toolchain `x86_64-pc-windows-msvc` en de Microsoft-linker.
* Anders gebruikt het de zelfstandige toolchain `x86_64-pc-windows-gnu`, die niets anders nodig heeft.

Een Rust-installatie in `%USERPROFILE%\.cargo` wordt gedetecteerd en gebruikt.

## Een project maken

[Maak een Rust-programma](code18:new/rust-console). Het sjabloon bevat:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` gebruikt editie 2024. Voeg afhankelijkheden toe onder `[dependencies]`:

```toml
[dependencies]
rand = "0.9"
```

Cargo downloadt ze bij de volgende build van crates.io.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS voert uit:

```
cargo build --release --message-format=short
```

en kopieert `target\release\<name>.exe`, samen met DLL's ernaast, naar `bin\Release` (verpakt in `<name>.code18` wanneer die uitvoerindeling is geselecteerd). De programmanaam komt uit `[[bin]] name` of `[package] name` in `Cargo.toml`.

Compilerfouten verschijnen in de **Foutenlijst** met hun code, bijvoorbeeld `E0308`. De configuratie Debug voert `cargo build` uit zonder `--release`.

Eén `.rs`-bestand zonder `Cargo.toml` wordt rechtstreeks met `rustc` gecompileerd.

### Windows-toepassingen

Als je een programma zonder consolevenster wilt bouwen, bijvoorbeeld met een GUI-crate, voeg je deze regel boven aan `src\main.rs` toe:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS detecteert dit en voert het programma uit als venstertoepassing.

## Uitvoeren op andere computers

Rust-programma's zijn systeemeigen uitvoerbare bestanden. De andere computer heeft alleen Redistributable nodig.

## Problemen oplossen

**error: linker `link.exe` not found.**
De MSVC-toolchain is gekozen, maar de Build Tools zijn verwijderd. Installeer Rust opnieuw via **Extra > Talen en hulpprogramma's** zodat het overschakelt naar de GNU-toolchain, of installeer de MSVC Build Tools.

**De eerste build duurt lang.**
Cargo compileert elke afhankelijkheid één keer. Latere builds hergebruiken de resultaten in de map `target`.

**Het programma kreeg een panic.**
De **Foutenlijst** toont het bestand en de regel uit de panic-melding. Dubbelklik om naar de code te gaan. Bouw met de configuratie Debug om overloopcontroles en debug-asserties actief te houden terwijl je de oorzaak zoekt.

## Meer informatie

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Standaardbibliotheek](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
