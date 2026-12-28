# Node.js

Node.js esegue JavaScript al di fuori del browser. .code 18 LTS lo usa per controllare ed eseguire programmi JavaScript, per eseguire `npm` e come runtime per i programmi TypeScript.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Node.js**. .code 18 LTS scarica da nodejs.org la versione LTS corrente per Windows x64 (circa 34 MB) e la estrae nella cartella indicata sopra. `npm` è incluso.

Un'installazione di Node.js nel `PATH` viene rilevata e usata.

## Creare un progetto

[Crea un'app Node.js](code18:new/node-console). Il modello contiene:

```
package.json
index.js
.gitignore
```

`index.js` chiede un nome con `node:readline/promises` e stampa una risposta.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. Per una cartella con `package.json`, .code 18 LTS:

1. Esegue `npm install` e `npm run build` se `package.json` ha uno script `build`.
2. Controlla la sintassi di ogni file `.js`, `.mjs` e `.cjs` con `node --check`.
3. Copia i file del progetto nel contenitore. `node_modules` viene escluso; le cartelle `dist`, `build` e `out` vengono mantenute.
4. Esegue `npm install --omit=dev`, così vengono incluse solo le dipendenze di produzione.

Il programma parte dal campo `main` di `package.json`, oppure da `index.js`.

Gli errori di sintassi compaiono nell'**Elenco errori**. Un'eccezione non gestita in fase di esecuzione rimanda al file e alla riga dell'analisi dello stack.

> **Nota** Una cartella che contiene `bunfig.toml` o `bun.lock` viene compilata come progetto [Bun](code18:topic/bun), e una cartella con `deno.json` come progetto [Deno](code18:topic/deno).

## Esecuzione su altri computer

Il contenitore richiede **Node.js** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve.

## Risoluzione dei problemi

**npm install non riesce con un errore di rete.**
npm scarica i pacchetti da registry.npmjs.org. Controlla la connessione e le eventuali impostazioni del proxy, poi compila di nuovo.

**Cannot find module.**
Aggiungi il pacchetto a `dependencies` in `package.json`, non a `devDependencies`. Le dipendenze di sviluppo non vengono incluse nel contenitore.

## Altre informazioni

* [Documentazione di Node.js](https://nodejs.org/docs/latest/api/)
* [Imparare Node.js](https://nodejs.org/learn)
* [Documentazione di npm](https://docs.npmjs.com)
* [Riferimento JavaScript (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
