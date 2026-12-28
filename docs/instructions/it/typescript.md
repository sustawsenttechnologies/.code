# TypeScript

TypeScript aggiunge i tipi statici a JavaScript. .code 18 LTS compila TypeScript in JavaScript con il compilatore TypeScript nativo ed esegue il risultato con Node.js.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **TypeScript**. .code 18 LTS scarica da npm la build nativa per Windows del compilatore (circa 12 MB) e installa anche [Node.js](code18:topic/node) per eseguire i programmi.

## Creare un progetto

[Crea un'app TypeScript](code18:new/typescript-console). Il modello contiene:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` attiva la modalità `strict`, ha come destinazione ES2022 e usa la risoluzione dei moduli di Node.js, con `rootDir` impostato su `src`.

## Compilare ed eseguire

Premi <kbd>F5</kbd>.

* **Con `tsconfig.json`**, .code 18 LTS esegue `tsc -p tsconfig.json` e scrive il JavaScript nel contenitore. Il programma parte da `src\main.ts`, `src\index.ts`, `main.ts` o `index.ts`, oppure dal file aperto.
* **Senza `tsconfig.json`**, il file aperto viene compilato con `--strict --target es2022 --module nodenext`.

Gli errori di tipo compaiono nell'**Elenco errori** con il loro codice, ad esempio `TS2322`, e interrompono la compilazione.

> **Nota** Se la cartella contiene anche `package.json`, viene compilata come progetto [Node.js](code18:topic/node). Aggiungi uno script `build` che esegue `tsc` e imposta `main` sul file compilato.

## Esecuzione su altri computer

Il contenitore contiene JavaScript e richiede **Node.js** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve.

## Risoluzione dei problemi

**Cannot find name 'process' or 'require'.**
Installa le definizioni dei tipi di Node.js in un progetto con `package.json` (`npm install --save-dev @types/node`), oppure usa `import` con i moduli `node:`.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Imposta sia `module` sia `moduleResolution` su `nodenext` in `tsconfig.json`.

## Altre informazioni

* [Manuale di TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
* [Riferimento di tsconfig](https://www.typescriptlang.org/tsconfig/)
* [TypeScript con Node.js](https://nodejs.org/learn/typescript/introduction)
