# Electron

Electron crea applicazioni desktop con HTML, CSS e JavaScript. Ogni applicazione esegue un processo principale Node.js e una o più finestre Chromium.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Electron**. .code 18 LTS scarica da GitHub l'ultima versione stabile di Electron per Windows x64 (circa 115 MB). Per compilare un progetto serve anche [Node.js](code18:topic/node) per `npm`, quindi selezionalo insieme.

I progetti non scaricano una propria copia di Electron. Durante le compilazioni .code 18 LTS imposta `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, e i programmi vengono eseguiti con l'Electron installato qui.

## Creare un progetto

[Crea un'app Electron](code18:new/electron-app). Il modello contiene:

| File | Scopo |
|---|---|
| `package.json` | Nome, versione e `"main": "main.js"`. Elenca `electron` in `devDependencies`. |
| `main.js` | Processo principale. Crea la finestra e termina quando si chiude l'ultima finestra. |
| `preload.js` | Passa alla pagina i numeri di versione di Electron, Chromium e Node.js con `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | La pagina mostrata nella finestra. |

La finestra mantiene le impostazioni predefinite di Electron: l'isolamento del contesto è attivo e l'integrazione di Node.js è disattivata, e `index.html` imposta una Content Security Policy. Mantieni queste impostazioni. La pagina deve accedere a Node.js solo tramite le funzioni esposte da `preload.js`.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. Una cartella viene compilata come progetto Electron quando `package.json` elenca `electron` in `dependencies` o `devDependencies`. .code 18 LTS:

1. Esegue `npm run build` se `package.json` ha uno script `build`.
2. Controlla la sintassi di ogni file JavaScript con `node --check`.
3. Copia il progetto nel contenitore, senza `node_modules`.
4. Installa le dipendenze di produzione con `npm install --omit=dev`.

L'applicazione apre una finestra propria. I messaggi scritti con `console.log` nel processo principale compaiono nella finestra **Output**. Per vedere i messaggi della pagina, apri gli strumenti di sviluppo dal processo principale:

```js
window.webContents.openDevTools();
```

## Esecuzione su altri computer

Il contenitore richiede **Electron** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve, e tutti i programmi Electron su quel computer condividono la stessa copia. Così ogni programma resta piccolo: il modello genera un contenitore di pochi kilobyte.

## Risoluzione dei problemi

**La finestra è vuota.**
Controlla il percorso in `window.loadFile(...)`. I percorsi sono relativi alla cartella che contiene `package.json`.

**require is not defined nella pagina.**
È il comportamento previsto con l'isolamento del contesto. Sposta il codice Node.js in `main.js` o `preload.js` e richiamalo tramite `contextBridge`.

## Altre informazioni

* [Documentazione di Electron](https://www.electronjs.org/docs/latest/)
* [Modello dei processi](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Elenco di controllo per la sicurezza](https://www.electronjs.org/docs/latest/tutorial/security)
* [API di Electron](https://www.electronjs.org/docs/latest/api/app)
