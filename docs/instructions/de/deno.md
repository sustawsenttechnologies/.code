# Deno

Deno ist eine Laufzeit für JavaScript und TypeScript mit integrierter Typprüfung, Formatierung und Tests. Es führt TypeScript direkt aus, ohne separaten Kompilierschritt.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Deno**. .code 18 LTS lädt die neueste Version für Windows x64 von GitHub (etwa 45 MB) herunter und prüft sie mit der veröffentlichten SHA-256-Prüfsumme.

## Projekt erstellen

[Deno-App erstellen](code18:new/deno-app). Die Vorlage enthält `deno.json` und `main.ts`, das mit `prompt()` nach einem Namen fragt und eine Antwort ausgibt.

Importieren Sie Pakete von JSR oder npm mit einem Spezifizierer, zum Beispiel:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. Ein Ordner mit `deno.json` oder `deno.jsonc` wird als Deno-Projekt erstellt. .code 18 LTS:

1. Führt `deno check` für die Einstiegsdatei aus, um Typfehler zu melden.
2. Kopiert die Projektdateien in den Container.

Die Einstiegsdatei ist die geöffnete Datei oder die erste von `main.ts`, `mod.ts`, `src\main.ts` und `main.js`.

Typfehler erscheinen mit Code und Position in der **Fehlerliste**.

> **Wichtig** Programme werden mit `deno run -A` ausgeführt, was alle Berechtigungen erteilt (Dateien, Netzwerk, Umgebung und Unterprozesse). Führen Sie nur Container aus vertrauenswürdigen Quellen aus.

## Auf anderen Computern ausführen

Der Container braucht **Deno** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird. Remote-Importe werden beim ersten Start heruntergeladen und zwischengespeichert.

## Weitere Informationen

* [Deno-Dokumentation](https://docs.deno.com)
* [Deno-Standardbibliothek (JSR)](https://jsr.io/@std)
* [Berechtigungen](https://docs.deno.com/runtime/fundamentals/security/)
