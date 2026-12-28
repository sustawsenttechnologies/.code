# .code 18 Build Tools

.code 18 Build Tools bouwen en starten .code 18 LTS-projecten zonder de editor. Ze bevatten de compiler `dotcode` en twee opdrachtregels waarin alle geïnstalleerde talen klaarstaan. Build Tools worden voor alle gebruikers geïnstalleerd in `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installatie en updates

Selecteer **Installeren** boven aan deze pagina, of **Extra > Talen en hulpprogramma's** en vink **.code 18 Build Tools** aan. Setup biedt ze ook aan op de pagina **Talen en hulpprogramma's**.

Als er een nieuwere build verschijnt, toont **Talen en hulpprogramma's** die naast de geïnstalleerde versie. Vanaf een opdrachtregel:

```
dotcode buildtools status
dotcode buildtools update
```

Meerdere versies kunnen naast elkaar geïnstalleerd blijven: `dotcode buildtools use <versie>` wisselt tussen ze.

## Startmenu

De map **.code 18 Build Tools** in het Startmenu heeft twee snelkoppelingen:

| Snelkoppeling | Wat die opent |
|---|---|
| **.code 18 Build Tools Command Prompt** | De opdrachtprompt met alle geïnstalleerde talen in `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell met alle geïnstalleerde talen in `PATH`. |

## Meest gebruikte opdrachten

| Opdracht | Wat die doet |
|---|---|
| `help` | Toont alle opdrachten. `help <opdracht>` toont de opties en voorbeelden. |
| `new <sjabloon> <naam>` | Maakt een project op basis van een sjabloon. |
| `build` | Bouwt het project in de huidige map. `build --code` verpakt het ook in een `.code`-bestand. |
| `run <programma>` | Voert een `.code`- of `.code18`-programma uit in dit venster. |
| `watch --run` | Bouwt en start het project opnieuw telkens als een bestand verandert. |
| `doctor` | Controleert Build Tools, elke taal, `PATH` en Windows-instellingen, en zegt wat er hersteld moet worden. |
| `versions` | Toont alle geïnstalleerde talen met hun versie. |

## Build Tools verwijderen

Verwijder **.code 18 Build Tools** via **Apps en onderdelen** in Windows-instellingen, of typ `dotcode buildtools uninstall`. De talen die .code 18 LTS heeft geïnstalleerd, blijven.

Ontbreekt in het Startmenu een snelkoppeling van Build Tools, voer dan **Herstellen** uit in .code 18 LTS Setup.
