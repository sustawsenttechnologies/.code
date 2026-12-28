# Node.js

O Node.js executa JavaScript fora do navegador. O .code 18 LTS o usa para verificar e executar programas JavaScript, para executar o `npm` e como runtime dos programas TypeScript.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Node.js**. O .code 18 LTS baixa a versão LTS atual para Windows x64 do nodejs.org (cerca de 34 MB) e a extrai na pasta mostrada acima. O `npm` está incluído.

Uma instalação do Node.js no `PATH` é detectada e usada.

## Criar um projeto

[Crie um aplicativo Node.js](code18:new/node-console). O modelo contém:

```
package.json
index.js
.gitignore
```

O `index.js` pede um nome com `node:readline/promises` e imprime uma resposta.

## Compilar e executar

Pressione <kbd>F5</kbd>. Para uma pasta com `package.json`, o .code 18 LTS:

1. Executa `npm install` e `npm run build` se o `package.json` tiver um script `build`.
2. Verifica a sintaxe de cada arquivo `.js`, `.mjs` e `.cjs` com `node --check`.
3. Copia os arquivos do projeto para o contêiner. `node_modules` é ignorado; as pastas `dist`, `build` e `out` são mantidas.
4. Executa `npm install --omit=dev`, para que apenas as dependências de produção sejam incluídas.

O programa começa pelo campo `main` do `package.json`, ou por `index.js`.

Os erros de sintaxe aparecem na **Lista de erros**. Uma exceção não tratada em tempo de execução leva ao arquivo e à linha do rastreamento de pilha.

> **Observação** Uma pasta com `bunfig.toml` ou `bun.lock` é compilada como projeto [Bun](code18:topic/bun), e uma pasta com `deno.json` como projeto [Deno](code18:topic/deno).

## Executar em outros computadores

O contêiner precisa do **Node.js** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário.

## Solução de problemas

**O npm install falha com um erro de rede.**
O npm baixa pacotes de registry.npmjs.org. Verifique a conexão e as configurações de proxy e compile novamente.

**Cannot find module.**
Adicione o pacote a `dependencies` no `package.json`, não a `devDependencies`. As dependências de desenvolvimento não são incluídas no contêiner.

## Saiba mais

* [Documentação do Node.js](https://nodejs.org/docs/latest/api/)
* [Aprender Node.js](https://nodejs.org/learn)
* [Documentação do npm](https://docs.npmjs.com)
* [Referência de JavaScript (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
