# TypeScript

TypeScript añade tipos estáticos a JavaScript. .code 18 LTS compila TypeScript en JavaScript con el compilador nativo de TypeScript y ejecuta el resultado en Node.js.

| | |
|---|---|
| Versión | {{version}} |
| Ubicación | `{{path}}` |

## Instalar

Seleccione **Instalar** en la parte superior de esta página, o **Herramientas > Lenguajes y herramientas** y seleccione **TypeScript**. .code 18 LTS descarga la compilación nativa para Windows del compilador desde npm (unos 12 MB) e instala también [Node.js](code18:topic/node) para ejecutar los programas.

## Crear un proyecto

[Crear una aplicación de TypeScript](code18:new/typescript-console). La plantilla contiene:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` activa el modo `strict`, usa ES2022 como destino y la resolución de módulos de Node.js, con `rootDir` establecido en `src`.

## Compilar y ejecutar

Pulse <kbd>F5</kbd>.

* **Con `tsconfig.json`**, .code 18 LTS ejecuta `tsc -p tsconfig.json` y escribe el JavaScript en el contenedor. El programa se inicia desde `src\main.ts`, `src\index.ts`, `main.ts` o `index.ts`, o desde el archivo que tiene abierto.
* **Sin `tsconfig.json`**, el archivo abierto se compila con `--strict --target es2022 --module nodenext`.

Los errores de tipo aparecen en la Lista de errores con su código, por ejemplo `TS2322`, y detienen la compilación.

> **Nota** Si la carpeta también contiene `package.json`, se compila como proyecto de [Node.js](code18:topic/node). Añada un script `build` que ejecute `tsc` y establezca `main` en el archivo compilado.

## Ejecutar en otros equipos

El contenedor contiene JavaScript y necesita **Node.js** en el equipo que lo ejecuta. El Redistributable ofrece instalarlo la primera vez que se necesita.

## Solución de problemas

**Cannot find name 'process' or 'require'.**
Instale las definiciones de tipos de Node.js en un proyecto con `package.json` (`npm install --save-dev @types/node`) o use `import` con módulos `node:`.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Establezca `module` y `moduleResolution` en `nodenext` en `tsconfig.json`.

## Más información

* [Manual de TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
* [Referencia de tsconfig](https://www.typescriptlang.org/tsconfig/)
* [TypeScript con Node.js](https://nodejs.org/learn/typescript/introduction)
