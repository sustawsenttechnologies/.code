# Bun

O Bun é um runtime de JavaScript e TypeScript, um gerenciador de pacotes e um empacotador em um único executável. Ele executa TypeScript diretamente e inicia rapidamente.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Bun**. O .code 18 LTS baixa do GitHub a versão mais recente para Windows x64 (cerca de 45 MB) e a verifica com o checksum SHA-256 publicado.

## Criar um projeto

[Crie um aplicativo Bun](code18:new/bun-app). O modelo contém:

```
package.json
bunfig.toml
index.ts
.gitignore
```

O `bunfig.toml` marca a pasta como projeto Bun. Sem ele, uma pasta com `package.json` é compilada como projeto [Node.js](code18:topic/node).

## Compilar e executar

Pressione <kbd>F5</kbd>. Uma pasta com `bunfig.toml`, `bun.lock` ou `bun.lockb` é compilada como projeto Bun. O .code 18 LTS:

1. Executa `bun build <entry> --target=bun` para relatar erros de sintaxe e de importação. O pacote gerado é descartado.
2. Copia os arquivos do projeto para o contêiner.
3. Instala as dependências de produção com `bun install --production` se o `package.json` tiver alguma.

O arquivo de entrada é o arquivo aberto, o campo `module` ou `main` do `package.json`, ou `index.ts`. O programa é executado com `bun run <entry>`.

## Executar em outros computadores

O contêiner precisa do **Bun** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário.

## Saiba mais

* [Documentação do Bun](https://bun.sh/docs)
* [APIs do Bun](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
