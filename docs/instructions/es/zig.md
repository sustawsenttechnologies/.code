# Zig

Zig es un lenguaje de sistemas de uso general y una cadena de herramientas. Su compilador compila código Zig y también puede compilar C y C++ para cualquier destino, por lo que .code 18 LTS lo usa como tercera opción para proyectos de C y C++.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Zig**. .code 18 LTS descarga la última versión estable para Windows x64 desde ziglang.org (unos 95 MB) y la extrae en la carpeta indicada arriba.

## Crear un proyecto

[Crear un ejecutable de Zig](code18:new/zig-console). La plantilla contiene un único `main.zig` que muestra un saludo con `std.debug.print`.

Zig todavía no ha llegado a la versión 1.0 y la biblioteca estándar cambia entre versiones. La plantilla solo usa funciones que no han cambiado en varias versiones.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>.

* **Sin `build.zig`**, .code 18 LTS compila `main.zig` (o `src\main.zig`, o el archivo que tiene abierto):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **Con `build.zig`**, .code 18 LTS ejecuta `zig build -Doptimize=ReleaseSmall` y empaqueta el ejecutable que instala el script de compilación. El script debe llamar a `b.installArtifact(exe)`.

La configuración Debug usa `-O Debug`, que conserva las comprobaciones de seguridad y la información de depuración.

## Usar Zig para compilar C y C++

Si no están instalados ni MSVC ni Clang, los proyectos de C y C++ se compilan con `zig cc` y `zig c++` para el destino `x86_64-windows-gnu`. Consulte [MSVC Build Tools](code18:topic/msvc) para ver las opciones que se aplican a todas las compilaciones de C y C++.

## Ejecutar en otros equipos

Los programas de Zig son ejecutables nativos. El otro equipo solo necesita el Redistributable.

## Solución de problemas

**zig build no instaló ningún ejecutable.**
Añada `b.installArtifact(exe);` a la función `build` de `build.zig`.

**El código de un tutorial antiguo no se compila.**
Consulte las notas de la versión de su Zig ({{version}}). Los nombres de la biblioteca estándar, como las funciones de E/S, cambian entre versiones.

## Más información

* [Documentación de Zig](https://ziglang.org/documentation/master/)
* [Biblioteca estándar de Zig](https://ziglang.org/documentation/master/std/)
* [Aprender Zig](https://ziglang.org/learn/)
