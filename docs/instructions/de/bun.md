# Bun

Bun vereint eine Laufzeit für JavaScript und TypeScript, einen Paketmanager und einen Bundler in einer Programmdatei. Es führt TypeScript direkt aus und startet schnell.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Bun**. .code 18 LTS lädt die neueste Version für Windows x64 von GitHub (etwa 45 MB) herunter und prüft sie mit der veröffentlichten SHA-256-Prüfsumme.

## Projekt erstellen

[Bun-App erstellen](code18:new/bun-app). Die Vorlage enthält:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` kennzeichnet den Ordner als Bun-Projekt. Ohne diese Datei wird ein Ordner mit `package.json` als [Node.js](code18:topic/node)-Projekt erstellt.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. Ein Ordner mit `bunfig.toml`, `bun.lock` oder `bun.lockb` wird als Bun-Projekt erstellt. .code 18 LTS:

1. Führt `bun build <entry> --target=bun` aus, um Syntax- und Importfehler zu melden. Das Bundle wird verworfen.
2. Kopiert die Projektdateien in den Container.
3. Installiert Produktionsabhängigkeiten mit `bun install --production`, wenn `package.json` welche enthält.

Die Einstiegsdatei ist die geöffnete Datei, das Feld `module` oder `main` in `package.json` oder `index.ts`. Das Programm wird mit `bun run <entry>` ausgeführt.

## Auf anderen Computern ausführen

Der Container braucht **Bun** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird.

## Weitere Informationen

* [Bun-Dokumentation](https://bun.sh/docs)
* [Bun-APIs](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
