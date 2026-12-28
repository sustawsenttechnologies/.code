# Deno

Deno is a JavaScript and TypeScript runtime with built-in type checking, formatting and testing. It runs TypeScript directly, without a separate compile step.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Deno**. .code 18 LTS downloads the latest release for Windows x64 from GitHub (about 45 MB) and checks it against the published SHA-256 checksum.

## Create a project

[Create a Deno app](code18:new/deno-app). The template contains `deno.json` and `main.ts`, which asks for a name with `prompt()` and prints a reply.

Import packages from JSR or npm with a specifier, for example:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Build and run

Press <kbd>F5</kbd>. A folder with `deno.json` or `deno.jsonc` is built as a Deno project. .code 18 LTS:

1. Runs `deno check` on the entry file to report type errors.
2. Copies the project files into the container.

The entry file is the file you have open, or the first of `main.ts`, `mod.ts`, `src\main.ts` and `main.js`.

Type errors appear in the Error List with their code and location.

> **Important** Programs run with `deno run -A`, which grants all permissions (files, network, environment and subprocesses). Run containers only from sources you trust.

## Run on other computers

The container needs **Deno** on the computer that runs it. The Redistributable offers to install it the first time it is needed. Remote imports are downloaded and cached on the first run.

## Learn more

* [Deno documentation](https://docs.deno.com)
* [Deno standard library (JSR)](https://jsr.io/@std)
* [Permissions](https://docs.deno.com/runtime/fundamentals/security/)
