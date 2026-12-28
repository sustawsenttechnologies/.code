# Bun

Bun es un entorno de ejecución, gestor de paquetes y empaquetador de JavaScript y TypeScript en un solo ejecutable. Ejecuta TypeScript directamente y se inicia rápido.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Bun**. .code 18 LTS descarga la última versión para Windows x64 desde GitHub (unos 45 MB) y la comprueba con la suma SHA-256 publicada.

## Crear un proyecto

[Crear una aplicación de Bun](code18:new/bun-app). La plantilla contiene:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` marca la carpeta como proyecto de Bun. Sin él, una carpeta con `package.json` se compila como proyecto de [Node.js](code18:topic/node).

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. Una carpeta con `bunfig.toml`, `bun.lock` o `bun.lockb` se compila como proyecto de Bun. .code 18 LTS:

1. Ejecuta `bun build <entry> --target=bun` para informar de errores de sintaxis e importación. El paquete resultante se descarta.
2. Copia los archivos del proyecto en el contenedor.
3. Instala las dependencias de producción con `bun install --production` si `package.json` tiene alguna.

El archivo de entrada es el que tiene abierto, el campo `module` o `main` de `package.json`, o `index.ts`. El programa se ejecuta con `bun run <entry>`.

## Ejecutar en otros equipos

El contenedor necesita **Bun** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita.

## Más información

* [Documentación de Bun](https://bun.sh/docs)
* [API de Bun](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
