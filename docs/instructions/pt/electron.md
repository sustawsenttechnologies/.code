# Electron

O Electron cria aplicativos de área de trabalho com HTML, CSS e JavaScript. Cada aplicativo executa um processo principal Node.js e uma ou mais janelas do Chromium.

| | |
|---|---|
| Versão | {{version}} |
| Local | `{{path}}` |

## Instalação

Selecione **Instalar** no topo desta página, ou abra **Ferramentas > Linguagens e ferramentas** e selecione **Electron**. O .code 18 LTS baixa do GitHub a versão estável mais recente do Electron para Windows x64 (cerca de 115 MB). Para compilar um projeto, também é preciso o [Node.js](code18:topic/node) para o `npm`, então selecione-o junto.

Os projetos não baixam uma cópia própria do Electron. Durante as compilações, o .code 18 LTS define `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, e os programas são executados com o Electron instalado aqui.

## Criar um projeto

[Crie um aplicativo Electron](code18:new/electron-app). O modelo contém:

| Arquivo | Finalidade |
|---|---|
| `package.json` | Nome, versão e `"main": "main.js"`. Lista `electron` em `devDependencies`. |
| `main.js` | Processo principal. Cria a janela e encerra quando a última janela é fechada. |
| `preload.js` | Passa para a página os números de versão do Electron, do Chromium e do Node.js com `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | A página exibida na janela. |

A janela mantém os padrões do Electron: o isolamento de contexto está ativado e a integração com o Node.js está desativada, e o `index.html` define uma Content Security Policy. Mantenha essas configurações. A página deve acessar o Node.js apenas pelas funções que o `preload.js` expõe.

## Compilar e executar

Pressione <kbd>F5</kbd>. Uma pasta é compilada como projeto Electron quando o `package.json` lista `electron` em `dependencies` ou `devDependencies`. O .code 18 LTS:

1. Executa `npm run build` se o `package.json` tiver um script `build`.
2. Verifica a sintaxe de cada arquivo JavaScript com `node --check`.
3. Copia o projeto para o contêiner, sem `node_modules`.
4. Instala as dependências de produção com `npm install --omit=dev`.

O aplicativo abre a própria janela. As mensagens escritas com `console.log` no processo principal aparecem na janela **Saída**. Para ver as mensagens da página, abra as ferramentas de desenvolvedor a partir do processo principal:

```js
window.webContents.openDevTools();
```

## Executar em outros computadores

O contêiner precisa do **Electron** no computador que o executa. O Redistributable oferece a instalação na primeira vez que ele for necessário, e todos os programas Electron daquele computador compartilham a mesma cópia. Assim, cada programa continua pequeno: o modelo gera um contêiner de poucos kilobytes.

## Solução de problemas

**A janela fica em branco.**
Verifique o caminho em `window.loadFile(...)`. Os caminhos são relativos à pasta que contém o `package.json`.

**require is not defined na página.**
Esse é o comportamento esperado com o isolamento de contexto. Mova o código Node.js para `main.js` ou `preload.js` e chame-o por meio do `contextBridge`.

## Saiba mais

* [Documentação do Electron](https://www.electronjs.org/docs/latest/)
* [Modelo de processos](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Lista de verificação de segurança](https://www.electronjs.org/docs/latest/tutorial/security)
* [API do Electron](https://www.electronjs.org/docs/latest/api/app)
