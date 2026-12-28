# TypeScript

TypeScript adds static types to JavaScript. .code 18 LTS compiles TypeScript to JavaScript with the native TypeScript compiler and runs the result on Node.js.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **TypeScript**. .code 18 LTS downloads the native Windows build of the compiler from npm (about 12 MB) and also installs [Node.js](code18:topic/node) to run the programs.

## Create a project

[Create a TypeScript app](code18:new/typescript-console). The template contains:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` turns on `strict` mode, targets ES2022 and uses Node.js module resolution, with `rootDir` set to `src`.

## Build and run

Press <kbd>F5</kbd>.

* **With `tsconfig.json`**, .code 18 LTS runs `tsc -p tsconfig.json` and writes the JavaScript into the container. The program starts from `src\main.ts`, `src\index.ts`, `main.ts` or `index.ts`, or from the file you have open.
* **Without `tsconfig.json`**, the file you have open is compiled with `--strict --target es2022 --module nodenext`.

Type errors appear in the Error List with their code, for example `TS2322`, and stop the build.

> **Note** If the folder also contains `package.json`, it is built as a [Node.js](code18:topic/node) project. Add a `build` script that runs `tsc`, and set `main` to the compiled file.

## Run on other computers

The container holds JavaScript and needs **Node.js** on the computer that runs it. The Redistributable offers to install it the first time it is needed.

## Troubleshooting

**Cannot find name 'process' or 'require'.**
Install the Node.js type definitions in a project with `package.json` (`npm install --save-dev @types/node`), or use `import` with `node:` modules.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Set both `module` and `moduleResolution` to `nodenext` in `tsconfig.json`.

## Learn more

* [TypeScript handbook](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig reference](https://www.typescriptlang.org/tsconfig/)
* [TypeScript with Node.js](https://nodejs.org/learn/typescript/introduction)
