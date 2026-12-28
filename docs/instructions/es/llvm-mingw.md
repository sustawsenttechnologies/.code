# LLVM / Clang (MinGW)

llvm-mingw es una cadena de herramientas completa de C y C++ para Windows basada en Clang, LLD y los encabezados y bibliotecas de MinGW-w64. No necesita componentes de Visual Studio, por lo que es la forma más rápida de compilar programas de C y C++ en .code 18 LTS.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **LLVM / Clang (MinGW)**. .code 18 LTS descarga la última versión x86-64 (unos 175 MB) y la extrae en la carpeta indicada arriba. No se instala nada en todo el sistema.

## Crear un proyecto

| Plantilla | Qué obtiene |
|---|---|
| [Aplicación de consola (C++)](code18:new/cpp-console) | `main.cpp`, que lee una línea y escribe una respuesta |
| [Aplicación de escritorio de Windows (C++)](code18:new/cpp-win32) | `main.cpp` con `wWinMain`, una clase de ventana y un bucle de mensajes |
| [Aplicación de consola (C)](code18:new/c-console) | `main.c` |

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. Si [MSVC Build Tools](code18:topic/msvc) no está instalado, .code 18 LTS compila todos los archivos `.c` y `.cpp` de la carpeta del proyecto con Clang:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* Los archivos de C++ se compilan como C++20 y los de C como C17.
* `-static` enlaza los runtimes de C y C++ en el programa, de modo que no depende de las DLL de MinGW.
* Un programa con `WinMain` o `wWinMain` se enlaza con `-mwindows`. `wWinMain` y `wmain` añaden `-municode`.
* Las bibliotecas habituales de Windows (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) se enlazan automáticamente.
* La configuración Debug usa `-g` en lugar de `-O2`.

Las advertencias y los errores aparecen en la Lista de errores con archivo, línea y columna.

Si MSVC también está instalado, .code 18 LTS usa MSVC. Quite MSVC en **Herramientas > Lenguajes y herramientas** si quiere que Clang compile sus proyectos.

## Ejecutar en otros equipos

El programa es un ejecutable nativo de Windows sin DLL adicionales. El otro equipo solo necesita el Redistributable.

## Solución de problemas

**undefined reference a una función de Windows.**
Enlace la biblioteca con un pragma que Clang entienda o incluya el encabezado que la declara. Por ejemplo, `#pragma comment(lib, "winmm")` para `PlaySound`.

**fatal error: 'file.h' file not found.**
Guarde los encabezados dentro de la carpeta del proyecto e inclúyalos con una ruta relativa.

## Más información

* [Documentación de Clang](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [Referencia de C++](https://en.cppreference.com)
