# TypeScript

TypeScript ergänzt JavaScript um statische Typen. .code 18 LTS kompiliert TypeScript mit dem nativen TypeScript-Compiler zu JavaScript und führt das Ergebnis mit Node.js aus.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **TypeScript**. .code 18 LTS lädt den nativen Windows-Build des Compilers von npm (etwa 12 MB) herunter und installiert außerdem [Node.js](code18:topic/node), um die Programme auszuführen.

## Projekt erstellen

[TypeScript-App erstellen](code18:new/typescript-console). Die Vorlage enthält:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` schaltet den Modus `strict` ein, zielt auf ES2022 und verwendet die Modulauflösung von Node.js, wobei `rootDir` auf `src` gesetzt ist.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>.

* **Mit `tsconfig.json`** führt .code 18 LTS `tsc -p tsconfig.json` aus und schreibt das JavaScript in den Container. Das Programm beginnt bei `src\main.ts`, `src\index.ts`, `main.ts` oder `index.ts` oder bei der geöffneten Datei.
* **Ohne `tsconfig.json`** wird die geöffnete Datei mit `--strict --target es2022 --module nodenext` kompiliert.

Typfehler erscheinen mit ihrem Code, etwa `TS2322`, in der **Fehlerliste** und beenden das Erstellen.

> **Hinweis** Enthält der Ordner auch `package.json`, wird er als [Node.js](code18:topic/node)-Projekt erstellt. Fügen Sie ein `build`-Skript hinzu, das `tsc` ausführt, und setzen Sie `main` auf die kompilierte Datei.

## Auf anderen Computern ausführen

Der Container enthält JavaScript und braucht **Node.js** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird.

## Problembehandlung

**Cannot find name 'process' or 'require'.**
Installieren Sie die Node.js-Typdefinitionen in einem Projekt mit `package.json` (`npm install --save-dev @types/node`), oder verwenden Sie `import` mit `node:`-Modulen.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Setzen Sie in `tsconfig.json` sowohl `module` als auch `moduleResolution` auf `nodenext`.

## Weitere Informationen

* [TypeScript-Handbuch](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig-Referenz](https://www.typescriptlang.org/tsconfig/)
* [TypeScript mit Node.js](https://nodejs.org/learn/typescript/introduction)
