# Node.js

Node.js führt JavaScript außerhalb des Browsers aus. .code 18 LTS verwendet es, um JavaScript-Programme zu prüfen und auszuführen, um `npm` auszuführen und als Laufzeit für TypeScript-Programme.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Node.js**. .code 18 LTS lädt die aktuelle LTS-Version für Windows x64 von nodejs.org (etwa 34 MB) herunter und entpackt sie in den oben angezeigten Ordner. `npm` ist enthalten.

Eine Node.js-Installation im `PATH` wird erkannt und verwendet.

## Projekt erstellen

[Node.js-App erstellen](code18:new/node-console). Die Vorlage enthält:

```
package.json
index.js
.gitignore
```

`index.js` fragt mit `node:readline/promises` nach einem Namen und gibt eine Antwort aus.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. Für einen Ordner mit `package.json`:

1. Führt .code 18 LTS `npm install` und `npm run build` aus, wenn `package.json` ein `build`-Skript hat.
2. Prüft es die Syntax jeder `.js`-, `.mjs`- und `.cjs`-Datei mit `node --check`.
3. Kopiert es die Projektdateien in den Container. `node_modules` wird übersprungen; die Ordner `dist`, `build` und `out` bleiben erhalten.
4. Führt es `npm install --omit=dev` aus, damit nur Produktionsabhängigkeiten aufgenommen werden.

Das Programm beginnt beim Feld `main` in `package.json` oder bei `index.js`.

Syntaxfehler erscheinen in der **Fehlerliste**. Eine nicht behandelte Ausnahme zur Laufzeit verweist auf Datei und Zeile in der Stapelüberwachung.

> **Hinweis** Ein Ordner mit `bunfig.toml` oder `bun.lock` wird als [Bun](code18:topic/bun)-Projekt erstellt, ein Ordner mit `deno.json` als [Deno](code18:topic/deno)-Projekt.

## Auf anderen Computern ausführen

Der Container braucht **Node.js** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird.

## Problembehandlung

**npm install schlägt mit einem Netzwerkfehler fehl.**
npm lädt Pakete von registry.npmjs.org herunter. Prüfen Sie die Verbindung und gegebenenfalls die Proxyeinstellungen und erstellen Sie erneut.

**Cannot find module.**
Fügen Sie das Paket in `package.json` unter `dependencies` hinzu, nicht unter `devDependencies`. Entwicklungsabhängigkeiten werden nicht in den Container aufgenommen.

## Weitere Informationen

* [Node.js-Dokumentation](https://nodejs.org/docs/latest/api/)
* [Node.js lernen](https://nodejs.org/learn)
* [npm-Dokumentation](https://docs.npmjs.com)
* [JavaScript-Referenz (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
