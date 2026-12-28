# Electron

Electron erstellt Desktopanwendungen mit HTML, CSS und JavaScript. Jede Anwendung führt einen Node.js-Hauptprozess und ein oder mehrere Chromium-Fenster aus.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Electron**. .code 18 LTS lädt das neueste stabile Electron für Windows x64 von GitHub (etwa 115 MB) herunter. Zum Erstellen eines Projekts wird außerdem [Node.js](code18:topic/node) für `npm` benötigt; wählen Sie es daher mit aus.

Projekte laden keine eigene Kopie von Electron herunter. Beim Erstellen setzt .code 18 LTS `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, und Programme laufen mit dem hier installierten Electron.

## Projekt erstellen

[Electron-App erstellen](code18:new/electron-app). Die Vorlage enthält:

| Datei | Zweck |
|---|---|
| `package.json` | Name, Version und `"main": "main.js"`. Führt `electron` unter `devDependencies` auf. |
| `main.js` | Hauptprozess. Erstellt das Fenster und beendet sich, wenn das letzte Fenster geschlossen wird. |
| `preload.js` | Übergibt die Versionsnummern von Electron, Chromium und Node.js mit `contextBridge` an die Seite. |
| `index.html`, `styles.css`, `renderer.js` | Die im Fenster angezeigte Seite. |

Das Fenster behält die Standardeinstellungen von Electron: Die Kontextisolation ist eingeschaltet, die Node.js-Integration ausgeschaltet, und `index.html` setzt eine Content Security Policy. Behalten Sie diese Einstellungen bei. Die Seite soll Node.js nur über Funktionen erreichen, die `preload.js` bereitstellt.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. Ein Ordner wird als Electron-Projekt erstellt, wenn `package.json` `electron` unter `dependencies` oder `devDependencies` aufführt. .code 18 LTS:

1. Führt `npm run build` aus, wenn `package.json` ein `build`-Skript hat.
2. Prüft die Syntax jeder JavaScript-Datei mit `node --check`.
3. Kopiert das Projekt ohne `node_modules` in den Container.
4. Installiert die Produktionsabhängigkeiten mit `npm install --omit=dev`.

Die Anwendung öffnet ein eigenes Fenster. Meldungen, die der Hauptprozess mit `console.log` schreibt, erscheinen im Fenster **Ausgabe**. Um Meldungen der Seite zu sehen, öffnen Sie die Entwicklertools aus dem Hauptprozess:

```js
window.webContents.openDevTools();
```

## Auf anderen Computern ausführen

Der Container braucht **Electron** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird, und alle Electron-Programme auf diesem Computer teilen sich dieselbe Kopie. So bleibt jedes Programm klein: Die Vorlage ergibt einen Container von wenigen Kilobyte.

## Problembehandlung

**Das Fenster ist leer.**
Prüfen Sie den Pfad in `window.loadFile(...)`. Pfade sind relativ zum Ordner, der `package.json` enthält.

**require is not defined auf der Seite.**
Das ist bei Kontextisolation so vorgesehen. Verschieben Sie Node.js-Code nach `main.js` oder `preload.js` und rufen Sie ihn über `contextBridge` auf.

## Weitere Informationen

* [Electron-Dokumentation](https://www.electronjs.org/docs/latest/)
* [Prozessmodell](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Sicherheitscheckliste](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron-API](https://www.electronjs.org/docs/latest/api/app)
