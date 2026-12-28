# Deno

Deno è un runtime JavaScript e TypeScript con controllo dei tipi, formattazione e test integrati. Esegue TypeScript direttamente, senza un passaggio di compilazione separato.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Deno**. .code 18 LTS scarica da GitHub l'ultima versione per Windows x64 (circa 45 MB) e la verifica con il checksum SHA-256 pubblicato.

## Creare un progetto

[Crea un'app Deno](code18:new/deno-app). Il modello contiene `deno.json` e `main.ts`, che chiede un nome con `prompt()` e stampa una risposta.

Importa pacchetti da JSR o npm con uno specificatore, ad esempio:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Compilare ed eseguire

Premi <kbd>F5</kbd>. Una cartella con `deno.json` o `deno.jsonc` viene compilata come progetto Deno. .code 18 LTS:

1. Esegue `deno check` sul file di avvio per segnalare gli errori di tipo.
2. Copia i file del progetto nel contenitore.

Il file di avvio è il file aperto, oppure il primo tra `main.ts`, `mod.ts`, `src\main.ts` e `main.js`.

Gli errori di tipo compaiono nell'**Elenco errori** con il loro codice e la posizione.

> **Importante** I programmi vengono eseguiti con `deno run -A`, che concede tutte le autorizzazioni (file, rete, ambiente e sottoprocessi). Esegui solo contenitori provenienti da fonti attendibili.

## Esecuzione su altri computer

Il contenitore richiede **Deno** sul computer che lo esegue. Il Redistributable propone di installarlo la prima volta che serve. Le importazioni remote vengono scaricate e memorizzate nella cache alla prima esecuzione.

## Altre informazioni

* [Documentazione di Deno](https://docs.deno.com)
* [Libreria standard di Deno (JSR)](https://jsr.io/@std)
* [Autorizzazioni](https://docs.deno.com/runtime/fundamentals/security/)
