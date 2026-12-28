# TypeScript

O TypeScript adiciona tipos estáticos ao JavaScript. O .code 18 LTS compila TypeScript para JavaScript com o compilador TypeScript nativo e executa o resultado com o Node.js.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **TypeScript**. O .code 18 LTS baixa do npm a compilação nativa do compilador para Windows (cerca de 12 MB) e também instala o [Node.js](code18:topic/node) para executar os programas.

## Criar um projeto

[Crie um aplicativo TypeScript](code18:new/typescript-console). O modelo contém:

```
tsconfig.json
src\main.ts
.gitignore
```

O `tsconfig.json` ativa o modo `strict`, tem como destino o ES2022 e usa a resolução de módulos do Node.js, com `rootDir` definido como `src`.

## Compilar e executar

Pressione <kbd>F5</kbd>.

* **Com `tsconfig.json`**, o .code 18 LTS executa `tsc -p tsconfig.json` e grava o JavaScript no contêiner. O programa começa em `src\main.ts`, `src\index.ts`, `main.ts` ou `index.ts`, ou no arquivo aberto.
* **Sem `tsconfig.json`**, o arquivo aberto é compilado com `--strict --target es2022 --module nodenext`.

Os erros de tipo aparecem na **Lista de erros** com o código, por exemplo `TS2322`, e interrompem a compilação.

> **Observação** Se a pasta também tiver `package.json`, ela é compilada como projeto [Node.js](code18:topic/node). Adicione um script `build` que execute `tsc` e defina `main` como o arquivo compilado.

## Executar em outros computadores

O contêiner contém JavaScript e precisa do **Node.js** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário.

## Solução de problemas

**Cannot find name 'process' or 'require'.**
Instale as definições de tipo do Node.js em um projeto com `package.json` (`npm install --save-dev @types/node`), ou use `import` com módulos `node:`.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Defina `module` e `moduleResolution` como `nodenext` no `tsconfig.json`.

## Saiba mais

* [Manual do TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
* [Referência do tsconfig](https://www.typescriptlang.org/tsconfig/)
* [TypeScript com Node.js](https://nodejs.org/learn/typescript/introduction)
