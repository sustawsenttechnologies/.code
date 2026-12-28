# Deno

Deno es un entorno de ejecución de JavaScript y TypeScript con comprobación de tipos, formato y pruebas integrados. Ejecuta TypeScript directamente, sin un paso de compilación aparte.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Deno**. .code 18 LTS descarga la última versión para Windows x64 desde GitHub (unos 45 MB) y la comprueba con la suma SHA-256 publicada.

## Crear un proyecto

[Crear una aplicación de Deno](code18:new/deno-app). La plantilla contiene `deno.json` y `main.ts`, que pide un nombre con `prompt()` y escribe una respuesta.

Importe paquetes de JSR o npm con un especificador, por ejemplo:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. Una carpeta con `deno.json` o `deno.jsonc` se compila como proyecto de Deno. .code 18 LTS:

1. Ejecuta `deno check` en el archivo de entrada para informar de errores de tipo.
2. Copia los archivos del proyecto en el contenedor.

El archivo de entrada es el que tiene abierto, o el primero de `main.ts`, `mod.ts`, `src\main.ts` y `main.js`.

Los errores de tipo aparecen en la Lista de errores con su código y ubicación.

> **Importante** Los programas se ejecutan con `deno run -A`, que concede todos los permisos (archivos, red, entorno y subprocesos). Ejecute solo contenedores de orígenes de confianza.

## Ejecutar en otros equipos

El contenedor necesita **Deno** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita. Las importaciones remotas se descargan y se guardan en caché en la primera ejecución.

## Más información

* [Documentación de Deno](https://docs.deno.com)
* [Biblioteca estándar de Deno (JSR)](https://jsr.io/@std)
* [Permisos](https://docs.deno.com/runtime/fundamentals/security/)
