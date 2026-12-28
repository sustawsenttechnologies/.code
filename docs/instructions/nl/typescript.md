# TypeScript

TypeScript voegt statische typen toe aan JavaScript. .code 18 LTS compileert TypeScript naar JavaScript met de systeemeigen TypeScript-compiler en voert het resultaat uit met Node.js.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **TypeScript**. .code 18 LTS downloadt de systeemeigen Windows-build van de compiler van npm (ongeveer 12 MB) en installeert ook [Node.js](code18:topic/node) om de programma's uit te voeren.

## Een project maken

[Maak een TypeScript-app](code18:new/typescript-console). Het sjabloon bevat:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` zet de modus `strict` aan, richt zich op ES2022 en gebruikt de moduleresolutie van Node.js, met `rootDir` ingesteld op `src`.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>.

* **Met `tsconfig.json`** voert .code 18 LTS `tsc -p tsconfig.json` uit en schrijft het JavaScript naar de container. Het programma begint bij `src\main.ts`, `src\index.ts`, `main.ts` of `index.ts`, of bij het geopende bestand.
* **Zonder `tsconfig.json`** wordt het geopende bestand gecompileerd met `--strict --target es2022 --module nodenext`.

Typefouten verschijnen in de **Foutenlijst** met hun code, bijvoorbeeld `TS2322`, en stoppen de build.

> **Opmerking** Als de map ook `package.json` bevat, wordt hij gebouwd als [Node.js](code18:topic/node)-project. Voeg een `build`-script toe dat `tsc` uitvoert en stel `main` in op het gecompileerde bestand.

## Uitvoeren op andere computers

De container bevat JavaScript en heeft **Node.js** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is.

## Problemen oplossen

**Cannot find name 'process' or 'require'.**
Installeer de typedefinities van Node.js in een project met `package.json` (`npm install --save-dev @types/node`), of gebruik `import` met `node:`-modules.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Stel zowel `module` als `moduleResolution` in op `nodenext` in `tsconfig.json`.

## Meer informatie

* [TypeScript-handboek](https://www.typescriptlang.org/docs/handbook/intro.html)
* [tsconfig-naslag](https://www.typescriptlang.org/tsconfig/)
* [TypeScript met Node.js](https://nodejs.org/learn/typescript/introduction)
