# MSVC Build Tools

MSVC es el compilador de C y C++, el enlazador y el Windows SDK de Microsoft. .code 18 LTS lo usa para compilar programas de C y C++, incluidas aplicaciones de escritorio Win32. Rust también usa el enlazador de MSVC cuando está instalado, y [Swift](code18:topic/swift) lo necesita para enlazar sus programas.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **MSVC Build Tools**. .code 18 LTS inicia Visual Studio Installer con la carga de trabajo **Desarrollo para el escritorio con C++** y sus componentes recomendados.

* La descarga ocupa unos 2,6 GB y se usan unos 7 GB de disco.
* Las Build Tools se instalan para todos los usuarios. Windows pide permiso de administrador.
* Las Build Tools están sujetas a los términos de licencia de Visual Studio, que se aceptan en Visual Studio Installer.

Si ya está instalado Visual Studio 2017 o posterior con la carga de trabajo de C++, su compilador se detecta y se usa.

> **Sugerencia** Si solo necesita compilar programas pequeños de C o C++, [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) es una descarga mucho menor y compila las mismas plantillas.

## Crear un proyecto

| Plantilla | Qué obtiene |
|---|---|
| [Aplicación de consola (C++)](code18:new/cpp-console) | `main.cpp`, que lee una línea y escribe una respuesta |
| [Aplicación de escritorio de Windows (C++)](code18:new/cpp-win32) | `main.cpp` con `wWinMain`, una clase de ventana y un bucle de mensajes |
| [Aplicación de consola (C)](code18:new/c-console) | `main.c` |

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. .code 18 LTS compila todos los archivos `.c` y `.cpp` de la carpeta del proyecto y sus subcarpetas en un solo programa:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* Los archivos de C++ se compilan como C++20 y los de C como C17. Los archivos de código fuente se leen como UTF-8.
* El runtime de C se enlaza de forma estática (`/MT`), así que el programa no necesita el Visual C++ Redistributable.
* Un programa con `WinMain` o `wWinMain` se enlaza como aplicación de Windows (`/SUBSYSTEM:WINDOWS`). `wWinMain` y `wmain` también definen `UNICODE` y `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` y `uuid` se enlazan automáticamente.
* La configuración Debug usa `/Od /Zi`.

Los errores del compilador, como `C2065`, y del enlazador, como `LNK2019`, aparecen en la Lista de errores.

Si hay varios compiladores de C y C++ instalados, .code 18 LTS usa primero MSVC, después Clang y después Zig.

## Ejecutar en otros equipos

El programa es un ejecutable nativo de Windows con el runtime de C incluido. El otro equipo solo necesita el Redistributable.

## Solución de problemas

**LNK2019: unresolved external symbol.**
La función está declarada pero no definida en ningún archivo de código fuente, o está en una biblioteca que no se enlaza. Añada una línea `#pragma comment(lib, "name.lib")` para otras bibliotecas de Windows.

**C1083: Cannot open include file.**
Los archivos de encabezado deben estar en la carpeta del proyecto o en el Windows SDK. Use una ruta relativa al archivo de código fuente en `#include "..."`.

**El programa muestra caracteres ilegibles.**
Guarde los archivos de código fuente como UTF-8 (el valor predeterminado en .code 18 LTS) y llame a `SetConsoleOutputCP(CP_UTF8)` antes de imprimir texto fuera de ASCII.

## Más información

* [C++ en Visual Studio](https://learn.microsoft.com/cpp/)
* [Referencia del lenguaje C](https://learn.microsoft.com/cpp/c-language/)
* [Programación de escritorio Win32](https://learn.microsoft.com/windows/win32/)
* [Opciones del compilador](https://learn.microsoft.com/cpp/build/reference/compiler-options)
