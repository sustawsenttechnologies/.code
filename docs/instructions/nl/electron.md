# Electron

Electron maakt bureaubladtoepassingen met HTML, CSS en JavaScript. Elke toepassing draait een Node.js-hoofdproces en een of meer Chromium-vensters.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Electron**. .code 18 LTS downloadt de nieuwste stabiele Electron voor Windows x64 van GitHub (ongeveer 115 MB). Voor het bouwen van een project is ook [Node.js](code18:topic/node) nodig voor `npm`, dus selecteer dat erbij.

Projecten downloaden geen eigen kopie van Electron. Tijdens builds stelt .code 18 LTS `ELECTRON_SKIP_BINARY_DOWNLOAD=1` in, en programma's draaien met de Electron die hier is geïnstalleerd.

## Een project maken

[Maak een Electron-app](code18:new/electron-app). Het sjabloon bevat:

| Bestand | Doel |
|---|---|
| `package.json` | Naam, versie en `"main": "main.js"`. Noemt `electron` onder `devDependencies`. |
| `main.js` | Hoofdproces. Maakt het venster en sluit af wanneer het laatste venster sluit. |
| `preload.js` | Geeft de versienummers van Electron, Chromium en Node.js door aan de pagina via `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | De pagina die in het venster wordt getoond. |

Het venster houdt de standaardinstellingen van Electron aan: contextisolatie staat aan en Node.js-integratie staat uit, en `index.html` stelt een Content Security Policy in. Laat deze instellingen staan. De pagina mag Node.js alleen gebruiken via functies die `preload.js` beschikbaar stelt.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. Een map wordt gebouwd als Electron-project wanneer `package.json` `electron` noemt onder `dependencies` of `devDependencies`. .code 18 LTS:

1. Voert `npm run build` uit als `package.json` een `build`-script heeft.
2. Controleert de syntaxis van elk JavaScript-bestand met `node --check`.
3. Kopieert het project naar de container, zonder `node_modules`.
4. Installeert productieafhankelijkheden met `npm install --omit=dev`.

De toepassing opent een eigen venster. Berichten die het hoofdproces schrijft met `console.log` verschijnen in het venster **Uitvoer**. Open de ontwikkelhulpprogramma's vanuit het hoofdproces om berichten van de pagina te zien:

```js
window.webContents.openDevTools();
```

## Uitvoeren op andere computers

De container heeft **Electron** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is, en alle Electron-programma's op die computer delen dezelfde kopie. Zo blijft elk programma klein: het sjabloon levert een container van een paar kilobytes op.

## Problemen oplossen

**Het venster is leeg.**
Controleer het pad in `window.loadFile(...)`. Paden zijn relatief ten opzichte van de map met `package.json`.

**require is not defined in de pagina.**
Dat is zo bedoeld bij contextisolatie. Verplaats Node.js-code naar `main.js` of `preload.js` en roep die aan via `contextBridge`.

## Meer informatie

* [Electron-documentatie](https://www.electronjs.org/docs/latest/)
* [Procesmodel](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Beveiligingschecklist](https://www.electronjs.org/docs/latest/tutorial/security)
* [Electron-API](https://www.electronjs.org/docs/latest/api/app)
