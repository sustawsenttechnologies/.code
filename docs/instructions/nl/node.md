# Node.js

Node.js voert JavaScript uit buiten de browser. .code 18 LTS gebruikt het om JavaScript-programma's te controleren en uit te voeren, om `npm` uit te voeren en als runtime voor TypeScript-programma's.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Node.js**. .code 18 LTS downloadt de huidige LTS-release voor Windows x64 van nodejs.org (ongeveer 34 MB) en pakt die uit in de map hierboven. `npm` is inbegrepen.

Een Node.js-installatie in `PATH` wordt gedetecteerd en gebruikt.

## Een project maken

[Maak een Node.js-app](code18:new/node-console). Het sjabloon bevat:

```
package.json
index.js
.gitignore
```

`index.js` vraagt om een naam met `node:readline/promises` en drukt een antwoord af.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. Voor een map met `package.json`:

1. Voert .code 18 LTS `npm install` en `npm run build` uit als `package.json` een `build`-script heeft.
2. Controleert het de syntaxis van elk `.js`-, `.mjs`- en `.cjs`-bestand met `node --check`.
3. Kopieert het de projectbestanden naar de container. `node_modules` wordt overgeslagen; de mappen `dist`, `build` en `out` blijven behouden.
4. Voert het `npm install --omit=dev` uit, zodat alleen productieafhankelijkheden worden meegenomen.

Het programma begint bij het veld `main` in `package.json`, of bij `index.js`.

Syntaxisfouten verschijnen in de **Foutenlijst**. Een onverwerkte uitzondering tijdens uitvoering verwijst naar het bestand en de regel in de stacktracering.

> **Opmerking** Een map met `bunfig.toml` of `bun.lock` wordt gebouwd als [Bun](code18:topic/bun)-project, en een map met `deno.json` als [Deno](code18:topic/deno)-project.

## Uitvoeren op andere computers

De container heeft **Node.js** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is.

## Problemen oplossen

**npm install mislukt met een netwerkfout.**
npm downloadt pakketten van registry.npmjs.org. Controleer de verbinding en eventuele proxy-instellingen en bouw opnieuw.

**Cannot find module.**
Voeg het pakket toe aan `dependencies` in `package.json`, niet aan `devDependencies`. Ontwikkelafhankelijkheden worden niet in de container opgenomen.

## Meer informatie

* [Node.js-documentatie](https://nodejs.org/docs/latest/api/)
* [Node.js leren](https://nodejs.org/learn)
* [npm-documentatie](https://docs.npmjs.com)
* [JavaScript-naslag (MDN)](https://developer.mozilla.org/docs/Web/JavaScript)
