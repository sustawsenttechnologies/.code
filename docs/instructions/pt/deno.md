# Deno

O Deno é um runtime de JavaScript e TypeScript com verificação de tipos, formatação e testes integrados. Ele executa TypeScript diretamente, sem uma etapa de compilação separada.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Deno**. O .code 18 LTS baixa do GitHub a versão mais recente para Windows x64 (cerca de 45 MB) e a verifica com o checksum SHA-256 publicado.

## Criar um projeto

[Crie um aplicativo Deno](code18:new/deno-app). O modelo contém `deno.json` e `main.ts`, que pede um nome com `prompt()` e imprime uma resposta.

Importe pacotes do JSR ou do npm com um especificador, por exemplo:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Compilar e executar

Pressione <kbd>F5</kbd>. Uma pasta com `deno.json` ou `deno.jsonc` é compilada como projeto Deno. O .code 18 LTS:

1. Executa `deno check` no arquivo de entrada para relatar erros de tipo.
2. Copia os arquivos do projeto para o contêiner.

O arquivo de entrada é o arquivo aberto, ou o primeiro entre `main.ts`, `mod.ts`, `src\main.ts` e `main.js`.

Os erros de tipo aparecem na **Lista de erros** com o código e o local.

> **Importante** Os programas são executados com `deno run -A`, que concede todas as permissões (arquivos, rede, ambiente e subprocessos). Execute apenas contêineres de fontes confiáveis.

## Executar em outros computadores

O contêiner precisa do **Deno** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário. As importações remotas são baixadas e armazenadas em cache na primeira execução.

## Saiba mais

* [Documentação do Deno](https://docs.deno.com)
* [Biblioteca padrão do Deno (JSR)](https://jsr.io/@std)
* [Permissões](https://docs.deno.com/runtime/fundamentals/security/)
