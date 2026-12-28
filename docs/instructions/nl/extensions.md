# Extensies

Extensies voegen hulpmiddelen, talen, kleurthema's en codefragmenten toe aan de editor van .code 18 LTS. Open ze met **Extensies > Extensies beheren** of <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>X</kbd>.

## Een extensie installeren

1. Open **Extensies > Extensies beheren**.
2. Zoek de extensie met het zoekvak en de twee filters (geïnstalleerd, updates, categorie).
3. Selecteer **Installeren** en lees wat de extensie mag doen.

De extensie werkt meteen, zonder .code 18 LTS opnieuw te starten. Verschijnt er een nieuwere versie, dan wordt de knop **Bijwerken**.

**Installeren vanuit bestand** installeert een `.code18ext`-bestand dat u van iemand anders hebt. De lijst met extensies controleert dat niet; installeer het alleen als u de maker vertrouwt.

## Wat een extensie mag

Elke extensie draait in een geïsoleerde pagina. Zonder uw toestemming bij de installatie komt ze niet bij bestanden, programma's of internet. Een update die meer vraagt, vraagt het opnieuw.

| Toegang | Betekenis |
|---|---|
| Geopend bestand | Het bestand in de editor lezen en wijzigen. |
| Project | Bestanden van het geopende project lezen of ook wijzigen. Nooit bestanden daarbuiten. |
| Internet | Gegevens verzenden en ontvangen, voor alle adressen of alleen de genoemde. |
| Programma's | De genoemde programma's uitvoeren, bijvoorbeeld `git`. |

> [!WARNING]
> Een extensie die een programma mag uitvoeren, kan met uw rechten alles wat dat programma kan. Let op wie de extensie heeft gemaakt.

## Extensies gebruiken

Elke extensie heeft in het menu **Extensies** een eigen item met opdrachten en een venster. Opdrachten kunnen ook in het snelmenu van de code en de projectverkenner staan, en in Snel starten (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). Kleurthema's staan in het menu **Beeld**, bij de editorthema's.

## Uitschakelen en verwijderen

**Uitschakelen** bewaart de extensie zonder haar uit te voeren. **Verwijderen** wist haar met alles wat is opgeslagen. Is een extensie beschadigd, voer dan **Herstellen** uit in .code 18 LTS Setup.

## Extensies van .code 18 LTS

| Extensie | Wat ze toevoegt |
|---|---|
| **Git** | Wijzigingen, klaarzetten, commits, branches, pull en push, geschiedenis en vergelijking. Vereist Git for Windows. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> |
| **HTTP-client** | Verstuurt aanvragen naar een API vanuit een venster of `.http`-bestanden. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> verstuurt de aanvraag bij de cursor. |
| **Markdown-voorbeeld** | Toont een `.md`-bestand zoals het eruit komt te zien, terwijl u typt. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>V</kbd> |

## Extensies alleen voor LTS

Het venster Extensies van .code 18 LTS bevat ook extensies die de gewone .code 18 niet aanbiedt. Het filter **Alleen voor LTS** toont ze. Andere nieuwe extensies van de gewone .code 18 verschijnen niet in LTS.

| Extensie | Wat ze toevoegt |
|---|---|
| **Beveiliging van afhankelijkheden** | Vindt bekende kwetsbaarheden in de pakketten van een project (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), toont de versie met de oplossing en schrijft een SBOM in CycloneDX. |
| **Ondersteuningsdatums** | Toont tot wanneer talen, runtimes, frameworks en containerimages van een project beveiligingsoplossingen krijgen en naar welke versie je kunt overstappen. |
| **Geheimen zoeken** | Vindt wachtwoorden, privésleutels en tokens in de bestanden van een project voordat ze in een repository komen. Werkt zonder internet en kijkt elk opgeslagen bestand opnieuw na. |

## Zelf een extensie maken

Een extensie is een map met `extension.json` en JavaScript. .code 18 Build Tools maken een werkend voorbeeld en pakken het in:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Installeer het `.code18ext`-bestand met **Installeren vanuit bestand**. De indeling, de API en het toevoegen aan de lijst staan in `extensions/README.md` van de [repository van .code 18 LTS](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).
