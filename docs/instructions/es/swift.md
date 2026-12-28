# Swift

Swift es un lenguaje de uso general de Apple, desarrollado como código abierto en swift.org. La cadena de herramientas para Windows incluye el compilador, Swift Package Manager y Foundation, y compila los programas a ejecutables nativos.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Swift**. .code 18 LTS descarga la última versión de swift.org (unos 2 GB) y ejecuta su instalador para su cuenta de usuario, en `%LocalAppData%\Programs\Swift`. Una vez instalado, Swift ocupa unos 5 GB.

Swift enlaza los programas con el enlazador de Microsoft, por lo que necesita **MSVC Build Tools** y el Windows SDK. .code 18 LTS los instala primero si faltan.

Un Swift ya instalado (desde swift.org, winget o el instalador de Swift) se detecta y se usa.

## Crear un proyecto

Hay dos plantillas:

* [Aplicación de consola](code18:new/swift-console): un único `main.swift`, compilado con `swiftc`.
* [Paquete Swift](code18:new/swift-package): un paquete compilado con Swift Package Manager:

```
Package.swift
Sources\<Nombre>\main.swift
.gitignore
```

Agregue paquetes en `dependencies` de `Package.swift`. Swift Package Manager los descarga en la siguiente compilación.

## Compilar y ejecutar

Presione <kbd>F5</kbd>. .code 18 LTS:

1. Ejecuta `swift build` cuando la carpeta tiene `Package.swift` y toma el producto ejecutable indicado en él.
2. En otro caso, compila todos los archivos `.swift` de la carpeta con `swiftc` en un solo programa. El programa empieza en `main.swift` o en el tipo marcado con `@main`.
3. Agrega al contenedor las bibliotecas del runtime de Swift que usa el programa (`swiftCore.dll`, `Foundation.dll` y otras).

Las compilaciones Release se optimizan (`-O`). Las compilaciones Debug conservan la información de depuración, así que un fallo indica el archivo y la línea.

Los errores del compilador aparecen en la Lista de errores. Un error fatal en tiempo de ejecución, como un índice fuera de rango, lleva a la línea que lo causó.

## Ejecutar en otros equipos

El contenedor incluye el runtime de Swift, así que el otro equipo solo necesita el Redistributable. Los programas que importan Foundation son más grandes, porque Foundation incluye sus datos Unicode.

## Más información

* [Documentación de Swift](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
