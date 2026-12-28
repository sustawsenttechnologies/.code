# Bun

Bun is een runtime voor JavaScript en TypeScript, een pakketbeheerder en een bundler in één uitvoerbaar bestand. Het voert TypeScript rechtstreeks uit en start snel.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Bun**. .code 18 LTS downloadt de nieuwste release voor Windows x64 van GitHub (ongeveer 45 MB) en controleert die met de gepubliceerde SHA-256-controlesom.

## Een project maken

[Maak een Bun-app](code18:new/bun-app). Het sjabloon bevat:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` markeert de map als Bun-project. Zonder dit bestand wordt een map met `package.json` gebouwd als [Node.js](code18:topic/node)-project.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. Een map met `bunfig.toml`, `bun.lock` of `bun.lockb` wordt gebouwd als Bun-project. .code 18 LTS:

1. Voert `bun build <entry> --target=bun` uit om syntaxis- en importfouten te melden. De bundel wordt weggegooid.
2. Kopieert de projectbestanden naar de container.
3. Installeert productieafhankelijkheden met `bun install --production` als `package.json` die heeft.

Het startbestand is het geopende bestand, het veld `module` of `main` in `package.json`, of `index.ts`. Het programma wordt uitgevoerd met `bun run <entry>`.

## Uitvoeren op andere computers

De container heeft **Bun** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is.

## Meer informatie

* [Bun-documentatie](https://bun.sh/docs)
* [Bun-API's](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
