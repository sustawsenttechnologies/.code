# Rust

Rust est un langage de programmation système qui produit du code natif rapide, sans ramasse-miettes. .code 18 LTS installe la chaîne d'outils stable avec rustup et compile les projets avec Cargo.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Rust**. .code 18 LTS exécute le `rustup-init.exe` officiel et installe la chaîne d'outils stable dans le dossier indiqué ci-dessus (environ 260 Mo à télécharger). Votre `PATH` et votre profil utilisateur ne sont pas modifiés.

* Si [MSVC Build Tools](code18:topic/msvc) est installé, Rust utilise la chaîne d'outils `x86_64-pc-windows-msvc` et l'éditeur de liens Microsoft.
* Sinon, il utilise la chaîne d'outils autonome `x86_64-pc-windows-gnu`, qui n'a besoin de rien d'autre.

Une installation de Rust dans `%USERPROFILE%\.cargo` est détectée et utilisée.

## Créer un projet

[Créer un programme Rust](code18:new/rust-console). Le modèle contient :

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` utilise l'édition 2024. Ajoutez des dépendances sous `[dependencies]` :

```toml
[dependencies]
rand = "0.9"
```

Cargo les télécharge depuis crates.io lors de la compilation suivante.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS exécute :

```
cargo build --release --message-format=short
```

et copie `target\release\<name>.exe`, avec les éventuelles DLL situées à côté, dans `bin\Release` (empaqueté dans `<name>.code18` lorsque cette sortie est sélectionnée). Le nom du programme provient de `[[bin]] name` ou `[package] name` dans `Cargo.toml`.

Les erreurs du compilateur s'affichent dans la Liste d'erreurs avec leur code, par exemple `E0308`. La configuration Debug exécute `cargo build` sans `--release`.

Un fichier `.rs` isolé sans `Cargo.toml` est compilé directement avec `rustc`.

### Applications Windows

Pour compiler un programme sans fenêtre de console, par exemple avec une crate d'interface graphique, ajoutez cette ligne au début de `src\main.rs` :

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS la détecte et exécute le programme comme application fenêtrée.

## Exécuter sur d'autres ordinateurs

Les programmes Rust sont des exécutables natifs. L'autre ordinateur n'a besoin que du Redistributable.

## Dépannage

**error: linker `link.exe` not found.**
La chaîne d'outils MSVC a été choisie, mais les Build Tools ont été supprimés. Réinstallez Rust depuis **Outils > Langages et outils** pour passer à la chaîne d'outils GNU, ou installez MSVC Build Tools.

**La première compilation est longue.**
Cargo compile chaque dépendance une fois. Les compilations suivantes réutilisent les résultats du dossier `target`.

**Le programme a paniqué (panic).**
La Liste d'erreurs affiche le fichier et la ligne du message de panique. Double-cliquez pour accéder au code. Compilez avec la configuration Debug pour garder actives les vérifications de dépassement et les assertions de débogage pendant que vous cherchez la cause.

## En savoir plus

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Bibliothèque standard](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
