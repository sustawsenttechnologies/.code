# Bun

Bun è un runtime JavaScript e TypeScript, un gestore di pacchetti e un bundler in un unico eseguibile. Esegue TypeScript direttamente e si avvia rapidamente.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Bun**. .code 18 LTS scarica da GitHub l'ultima versione per Windows x64 (circa 45 MB) e la verifica con il checksum SHA-256 pubblicato.

## Creare un progetto

[Crea un'app Bun](code18:new/bun-app). Il modello contiene:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` contrassegna la cartella come progetto Bun. Senza questo file, una cartella con `package.json` viene compilata come progetto [Node.js](code18:topic/node).

## Compilare ed eseguire

Premi <kbd>F5</kbd>. Una cartella con `bunfig.toml`, `bun.lock` o `bun.lockb` viene compilata come progetto Bun. .code 18 LTS:

1. Esegue `bun build <entry> --target=bun` per segnalare errori di sintassi e di importazione. Il bundle viene scartato.
2. Copia i file del progetto nel contenitore.
3. Installa le dipendenze di produzione con `bun install --production` se `package.json` ne contiene.

Il file di avvio è il file aperto, il campo `module` o `main` di `package.json`, oppure `index.ts`. Il programma viene eseguito con `bun run <entry>`.

## Esecuzione su altri computer

Il contenitore richiede **Bun** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve.

## Altre informazioni

* [Documentazione di Bun](https://bun.sh/docs)
* [API di Bun](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
