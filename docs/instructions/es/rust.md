# Rust

Rust es un lenguaje de programación de sistemas que compila en código nativo rápido sin recolector de elementos no utilizados. .code 18 LTS instala la cadena de herramientas estable con rustup y compila los proyectos con Cargo.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Rust**. .code 18 LTS ejecuta el `rustup-init.exe` oficial e instala la cadena de herramientas estable en la carpeta indicada arriba (unos 260 MB de descarga). No modifica su `PATH` ni su perfil de usuario.

* Si [MSVC Build Tools](code18:topic/msvc) está instalado, Rust usa la cadena de herramientas `x86_64-pc-windows-msvc` y el enlazador de Microsoft.
* Si no, usa la cadena de herramientas autónoma `x86_64-pc-windows-gnu`, que no necesita nada más.

Una instalación de Rust en `%USERPROFILE%\.cargo` se detecta y se usa.

## Crear un proyecto

[Crear un programa en Rust](code18:new/rust-console). La plantilla contiene:

```
Cargo.toml
src\main.rs
.gitignore
```

`Cargo.toml` usa la edición 2024. Añada dependencias en `[dependencies]`:

```toml
[dependencies]
rand = "0.9"
```

Cargo las descarga de crates.io la próxima vez que compile.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS ejecuta:

```
cargo build --release --message-format=short
```

y copia `target\release\<name>.exe`, junto con las DLL que haya al lado, en `bin\Release` (empaquetado en `<name>.code18` cuando se selecciona esa salida). El nombre del programa procede de `[[bin]] name` o `[package] name` en `Cargo.toml`.

Los errores del compilador aparecen en la Lista de errores con su código, por ejemplo `E0308`. La configuración Debug ejecuta `cargo build` sin `--release`.

Un único archivo `.rs` sin `Cargo.toml` se compila directamente con `rustc`.

### Aplicaciones de Windows

Para compilar un programa sin ventana de consola, por ejemplo con un crate de interfaz gráfica, añada esta línea al principio de `src\main.rs`:

```rust
#![windows_subsystem = "windows"]
```

.code 18 LTS la detecta y ejecuta el programa como aplicación de ventana.

## Ejecutar en otros equipos

Los programas de Rust son ejecutables nativos. El otro equipo solo necesita el Redistributable.

## Solución de problemas

**error: linker `link.exe` not found.**
Se seleccionó la cadena de herramientas MSVC, pero se quitaron las Build Tools. Vuelva a instalar Rust desde **Herramientas > Lenguajes y herramientas** para que cambie a la cadena de herramientas GNU, o instale MSVC Build Tools.

**La primera compilación tarda mucho.**
Cargo compila cada dependencia una vez. Las compilaciones posteriores reutilizan los resultados de la carpeta `target`.

**El programa entró en pánico (panic).**
La Lista de errores muestra el archivo y la línea del mensaje de pánico. Haga doble clic para ir al código. Compile con la configuración Debug para mantener activas las comprobaciones de desbordamiento y las aserciones de depuración mientras busca la causa.

## Más información

* [The Rust Programming Language](https://doc.rust-lang.org/book/)
* [Rust by Example](https://doc.rust-lang.org/rust-by-example/)
* [The Cargo Book](https://doc.rust-lang.org/cargo/)
* [Biblioteca estándar](https://doc.rust-lang.org/std/)
* [crates.io](https://crates.io)
