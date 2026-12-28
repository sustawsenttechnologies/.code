# Node.js

Node.js ejecuta JavaScript fuera del navegador. .code 18 LTS lo usa para comprobar y ejecutar programas de JavaScript, para ejecutar `npm` y como entorno de ejecución de los programas de TypeScript.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **Node.js**. .code 18 LTS descarga la versión LTS actual para Windows x64 desde nodejs.org (unos 34 MB) y la extrae en la carpeta indicada arriba. Incluye `npm`.

Una instalación de Node.js en el `PATH` se detecta y se usa.

## Crear un proyecto

[Crear una aplicación de Node.js](code18:new/node-console). La plantilla contiene:

```
package.json
index.js
.gitignore
```

`index.js` pide un nombre con `node:readline/promises` y escribe una respuesta.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>. Para una carpeta con `package.json`, .code 18 LTS:

1. Ejecuta `npm install` y `npm run build` si `package.json` tiene un script `build`.
2. Comprueba la sintaxis de cada archivo `.js`, `.mjs` y `.cjs` con `node --check`.
3. Copia los archivos del proyecto en el contenedor. Se omite `node_modules`; se conservan las carpetas `dist`, `build` y `out`.
4. Ejecuta `npm install --omit=dev` para que solo se empaqueten las dependencias de producción.

El programa se inicia desde el campo `main` de `package.json`, o desde `index.js`.

Los errores de sintaxis aparecen en la Lista de errores. Una excepción no controlada en tiempo de ejecución se enlaza con el archivo y la línea del seguimiento de pila.

> **Nota** Una carpeta que contiene `bunfig.toml` o `bun.lock` se compila como proyecto de [Bun](code18:topic/bun), y una carpeta con `deno.json` como proyecto de [Deno](code18:topic/deno).

## Ejecutar en otros equipos

El contenedor necesita **Node.js** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita.

## Solución de problemas

**npm install falla con un error de red.**
npm descarga los paquetes de registry.npmjs.org. Compruebe la conexión y la configuración del proxy y vuelva a compilar.

**Cannot find module.**
Añada el paquete a `dependencies` en `package.json`, no a `devDependencies`. Las dependencias de desarrollo no se empaquetan.

## Más información

* [Documentación de Node.js](https://nodejs.org/docs/latest/api/)
* [Aprender Node.js](https://nodejs.org/learn)
* [Documentación de npm](https://docs.npmjs.com)
* [Referencia de JavaScript (MDN)](https://developer.mozilla.org/es/docs/Web/JavaScript)
