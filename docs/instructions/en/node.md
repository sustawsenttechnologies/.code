# Node.js

Node.js runs JavaScript outside the browser. .code 18 LTS uses it to check and run JavaScript programs, to run `npm`, and as the runtime for TypeScript programs.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Node.js**. .code 18 LTS downloads the current LTS release for Windows x64 from nodejs.org (about 34 MB) and extracts it into the folder above. `npm` is included.

A Node.js installation on the `PATH` is detected and used.

## Create a project

[Create a Node.js app](code18:new/node-console). The template contains:

```
package.json
index.js
.gitignore
```

`index.js` asks for a name with `node:readline/promises` and prints a reply.

## Build and run

Press <kbd>F5</kbd>. For a folder with `package.json`, .code 18 LTS:

1. Runs `npm install` and `npm run build` if `package.json` has a `build` script.
2. Checks the syntax of every `.js`, `.mjs` and `.cjs` file with `node --check`.
3. Copies the project files into the container. `node_modules` is left out; the `dist`, `build` and `out` folders are kept.
4. Runs `npm install --omit=dev` so that only production dependencies are packed.

The program starts from the `main` field of `package.json`, or from `index.js`.

Syntax errors appear in the Error List. An uncaught exception at run time is linked to the file and line in the stack trace.

> **Note** A folder that contains `bunfig.toml` or `bun.lock` is built as a [Bun](code18:topic/bun) project, and a folder with `deno.json` as a [Deno](code18:topic/deno) project.

## Run on other computers

The container needs **Node.js** on the computer that runs it. The Redistributable offers to install it the first time it is needed.

## Troubleshooting

**npm install fails with a network error.**
npm downloads packages from registry.npmjs.org. Check your connection and any proxy settings, then build again.

**Cannot find module.**
Add the package to `dependencies` in `package.json`, not `devDependencies`. Development dependencies are not packed.

## Learn more

* [Node.js documentation](https://nodejs.org/docs/latest/api/)
* [Learn Node.js](https://nodejs.org/learn)
* [npm documentation](https://docs.npmjs.com)
* [JavaScript reference (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
