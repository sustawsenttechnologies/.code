# Deno

Deno is een runtime voor JavaScript en TypeScript met ingebouwde typecontrole, opmaak en tests. Het voert TypeScript rechtstreeks uit, zonder aparte compileerstap.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Deno**. .code 18 LTS downloadt de nieuwste release voor Windows x64 van GitHub (ongeveer 45 MB) en controleert die met de gepubliceerde SHA-256-controlesom.

## Een project maken

[Maak een Deno-app](code18:new/deno-app). Het sjabloon bevat `deno.json` en `main.ts`, dat met `prompt()` om een naam vraagt en een antwoord afdrukt.

Importeer pakketten van JSR of npm met een specificatie, bijvoorbeeld:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. Een map met `deno.json` of `deno.jsonc` wordt gebouwd als Deno-project. .code 18 LTS:

1. Voert `deno check` uit op het startbestand om typefouten te melden.
2. Kopieert de projectbestanden naar de container.

Het startbestand is het geopende bestand, of het eerste van `main.ts`, `mod.ts`, `src\main.ts` en `main.js`.

Typefouten verschijnen in de **Foutenlijst** met hun code en locatie.

> **Belangrijk** Programma's worden uitgevoerd met `deno run -A`, wat alle machtigingen verleent (bestanden, netwerk, omgeving en subprocessen). Voer alleen containers uit van bronnen die je vertrouwt.

## Uitvoeren op andere computers

De container heeft **Deno** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is. Externe imports worden bij de eerste uitvoering gedownload en in de cache opgeslagen.

## Meer informatie

* [Deno-documentatie](https://docs.deno.com)
* [Deno-standaardbibliotheek (JSR)](https://jsr.io/@std)
* [Machtigingen](https://docs.deno.com/runtime/fundamentals/security/)
