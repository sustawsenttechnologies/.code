# Primeros pasos con .code 18 LTS

.code 18 LTS compila un proyecto con el compilador propio del lenguaje y escribe archivos de programa normales en `bin\<configuración>` (Python se ejecuta desde sus archivos `.py`). Si en la barra de herramientas selecciona **.code18** o **.code** en lugar de **Nativo**, el resultado se empaqueta además en un solo archivo que se ejecuta con un doble clic en cualquier equipo que tenga el .code 18 Redistributable.

Esta página explica cómo funciona una compilación, para qué sirven los dos formatos de contenedor y dónde encontrar las instrucciones de cada lenguaje.

## Cree su primer proyecto

1. Seleccione **Archivo > Nuevo proyecto** (<kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>N</kbd>).
2. Elija una plantilla. Una plantilla que muestra **Requiere ...** necesita un lenguaje o una herramienta que aún no está instalado; seleccione **Instalar ahora** para añadirlo.
3. Escriba un nombre y una ubicación y seleccione **Crear**.
4. Pulse <kbd>F5</kbd> para compilar y ejecutar.

El programa se ejecuta en la ventana **Salida**. Escriba en la línea de entrada de la parte inferior de la ventana para enviar texto al programa.

[Crear una aplicación de consola en C#](code18:new/csharp-console) · [Crear un programa en Rust](code18:new/rust-console) · [Crear un programa en C++](code18:new/cpp-console)

## Cómo funciona una compilación

Al compilar, .code 18 LTS examina los archivos de la carpeta del proyecto y elige un compilador:

| Archivos en la carpeta | Compilador de .code 18 LTS | Herramienta que se ejecuta |
|---|---|---|
| `*.csproj`, `*.fsproj`, `*.vbproj` | .NET | `dotnet publish` |
| `Cargo.toml` | Rust | `cargo build` |
| `go.mod` | Go | `go build` |
| `build.zig` o `main.zig` | Zig | `zig build` o `zig build-exe` |
| `*.c`, `*.cpp` | C y C++ | MSVC `cl`, Clang o `zig cc` |
| `package.json` | Node.js o Electron | `node --check`, y `npm run build` si el proyecto tiene un script de compilación |
| `tsconfig.json` | TypeScript | `tsc` |
| `deno.json` | Deno | `deno check` |
| `bunfig.toml` o `bun.lock` | Bun | `bun build` |
| `*.java` | Java | `javac` y `jar` |
| `*.kt` | Kotlin | `kotlinc` |
| `pubspec.yaml` | Dart | `dart compile exe` |
| `Package.swift`, `*.swift` | Swift | `swift build`, `swiftc` |
| `*.py` | Python | compilador de Python de .code 18 LTS |
| `*.php`, `*.rb` | PHP, Ruby | comprobación de sintaxis con `php -l` o `ruby -wc` |

Los errores y advertencias del compilador aparecen en la **Lista de errores**. Haga doble clic en una entrada para ir a la línea.

El contenedor se escribe en `bin\Release` o `bin\Debug` dentro de la carpeta del proyecto, según la configuración seleccionada en la barra de herramientas.

> **Nota** Si la barra de estado muestra un lenguaje que no esperaba, abra la propia carpeta del proyecto en lugar de una carpeta superior. .code 18 LTS compila la carpeta que contiene el archivo de proyecto.

## Elija un formato de contenedor

Seleccione el formato en la barra de herramientas, junto a la configuración.

| Formato | Para qué usarlo |
|---|---|
| `.code18` | Compilaciones diarias. Los programas de Python cargan cada función la primera vez que se llama, por lo que los programas grandes se inician antes. Los demás programas se comprimen para ganar velocidad. |
| `.code` | Distribución. Comprimido para obtener el menor tamaño de archivo. |

Ambos formatos contienen el mismo programa y se ejecutan igual. La primera vez que se ejecuta un contenedor de aplicación, el Redistributable lo desempaqueta una vez en una caché; las ejecuciones posteriores se inician directamente desde la caché.

## Debug y Release

| Configuración | Qué cambia |
|---|---|
| Release | Los compiladores optimizan el programa. No se incluye información de depuración. |
| Debug | Las optimizaciones se desactivan y se conserva la información de depuración, de modo que los mensajes de error y los seguimientos de pila apuntan a las líneas correctas. |

## Ejecutar programas en otros equipos

Envíe el archivo `.code` o `.code18`. En el otro equipo, instale el .code 18 Redistributable y haga doble clic en el archivo.

Los programas compilados en código nativo no necesitan nada más. Los demás necesitan su entorno de ejecución. Si falta un entorno de ejecución, el Redistributable indica cuál es y ofrece instalarlo.

| Lenguaje | Qué necesita el otro equipo |
|---|---|
| C, C++, Rust, Go, Zig, Swift, Dart | Nada |
| C#, F#, Visual Basic | .NET Desktop Runtime |
| JavaScript (Node.js), TypeScript | Node.js |
| Electron | Electron |
| Deno, Bun | Deno o Bun |
| Java, Kotlin | Java Runtime |
| Python, PHP, Ruby | Python, PHP o Ruby |

## Lenguajes y herramientas

Cada lenguaje tiene su propia página en Instrucciones. Seleccione un lenguaje en la lista de la izquierda o abra uno de estos:

* Escritorio de Windows: [.NET SDK](code18:topic/dotnet), [MSVC Build Tools](code18:topic/msvc)
* Código nativo: [Rust](code18:topic/rust), [LLVM / Clang](code18:topic/llvm-mingw), [Go](code18:topic/go), [Zig](code18:topic/zig), [Swift](code18:topic/swift)
* JavaScript y web: [Node.js](code18:topic/node), [Electron](code18:topic/electron), [TypeScript](code18:topic/typescript), [Deno](code18:topic/deno), [Bun](code18:topic/bun)
* Scripting: [Python](code18:topic/python), [PHP](code18:topic/php), [Ruby](code18:topic/ruby)
* Plataforma Java: [Java](code18:topic/java), [Kotlin](code18:topic/kotlin)
* Multiplataforma: [Dart](code18:topic/dart)

Para añadir o quitar lenguajes, seleccione **Herramientas > Lenguajes y herramientas**. [Abrir Lenguajes y herramientas](code18:tools)

Las herramientas que descarga .code 18 LTS se guardan en:

```
{{toolchains}}
```

Las herramientas que ya estaban instaladas en este equipo se detectan y se usan donde están. Después de instalar una herramienta fuera de .code 18 LTS, seleccione **Herramientas > Volver a detectar las herramientas instaladas**.

## Métodos abreviados de teclado

| Método abreviado | Comando |
|---|---|
| <kbd>F5</kbd> | Compilar y ejecutar |
| <kbd>F6</kbd> o <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>B</kbd> | Compilar |
| <kbd>Mayús</kbd>+<kbd>F5</kbd> | Detener |
| <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>N</kbd> | Nuevo proyecto |
| <kbd>Ctrl</kbd>+<kbd>Mayús</kbd>+<kbd>O</kbd> | Abrir carpeta |
| <kbd>Ctrl</kbd>+<kbd>F1</kbd> | Instrucciones |
| <kbd>F1</kbd> | Paleta de comandos del editor |
