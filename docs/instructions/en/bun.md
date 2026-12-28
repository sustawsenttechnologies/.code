# Bun

Bun is a JavaScript and TypeScript runtime, package manager and bundler in a single executable. It runs TypeScript directly and starts quickly.

| | |
|---|---|
| Version | {{version}} |
| Location | `{{path}}` |

## Install

Select **Install** at the top of this page, or **Tools > Languages and Tools** and select **Bun**. .code 18 LTS downloads the latest release for Windows x64 from GitHub (about 45 MB) and checks it against the published SHA-256 checksum.

## Create a project

[Create a Bun app](code18:new/bun-app). The template contains:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` marks the folder as a Bun project. Without it, a folder with `package.json` is built as a [Node.js](code18:topic/node) project.

## Build and run

Press <kbd>F5</kbd>. A folder with `bunfig.toml`, `bun.lock` or `bun.lockb` is built as a Bun project. .code 18 LTS:

1. Runs `bun build <entry> --target=bun` to report syntax and import errors. The bundle is discarded.
2. Copies the project files into the container.
3. Installs production dependencies with `bun install --production` if `package.json` has any.

The entry file is the file you have open, the `module` or `main` field of `package.json`, or `index.ts`. The program runs with `bun run <entry>`.

## Run on other computers

The container needs **Bun** on the computer that runs it. The Redistributable offers to install it the first time it is needed.

## Learn more

* [Bun documentation](https://bun.sh/docs)
* [Bun APIs](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
