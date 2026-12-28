# Python

Python is een taal voor algemeen gebruik met een uitgebreide standaardbibliotheek. .code 18 LTS heeft een eigen Python-compiler: die verwijdert commentaar en ongebruikte code en verpakt de modules van het project in een container die rechtstreeks vanuit het bestand start.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Python**. .code 18 LTS downloadt het officiële CPython-pakket voor Windows x64 van nuget.org (ongeveer 22 MB) en pakt het uit in de map hierboven. Python wordt niet in Windows geregistreerd en `PATH` wordt niet gewijzigd.

Een bestaande Python 3.8 of later wordt gedetecteerd en gebruikt. .code 18 LTS zoekt in deze volgorde:

1. De omgevingsvariabele `CODE18_PYTHON`, ingesteld op het volledige pad van `python.exe`.
2. De Python die door .code 18 LTS is geïnstalleerd.
3. Installaties die in Windows zijn geregistreerd (PEP 514), inclusief die van python.org.
4. Het startprogramma `py` en `PATH`.

## Een project maken

[Maak een Python-app](code18:new/python-console). Het sjabloon bevat `main.py`, dat om een naam vraagt en een antwoord afdrukt.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. Het programma begint bij het geopende bestand, of bij `__main__.py`, `main.py` of `app.py`. De container krijgt de naam van de projectmap.

De compiler:

1. Volgt de imports vanaf het startbestand en verpakt elke module en elk pakket dat bij de projectmap hoort.
2. Verwijdert commentaar, docstrings en lege regels en verkort de inspringing.
3. Laat functies en klassen weg die nooit worden gebruikt.

Syntaxisfouten verschijnen in de **Foutenlijst** voordat er iets wordt uitgevoerd. Een uitzondering tijdens uitvoering verwijst naar de regel in de traceback.

De configuratie Debug laat regelnummers ongewijzigd, zodat tracebacks precies overeenkomen met de broncode.

### Bepalen wat de compiler verwijdert

Code die alleen bereikt wordt via `getattr`, `globals()`, `eval` en dergelijke, wordt gedetecteerd, en de module die het gebruikt wordt in zijn geheel verpakt. Gebruik deze opmerkingen als je meer controle nodig hebt:

| Opmerking | Effect |
|---|---|
| `# c18: keep` | Op de regel die een functie of klasse definieert, of de regel erboven: behoudt die ook als niets hem aanroept. |
| `# c18: no-shake` | Ergens in een module: behoudt alles in die module. |
| `# c18: no-split` | Op de regel die een functie definieert, of de regel erboven: houdt in een `.code18`-container de functie in haar module in plaats van haar bij de eerste aanroep te laden. |

### Pakketten van pip

Alleen modules in de projectmap worden verpakt. Pakketten die met `pip` zijn geïnstalleerd, zoals `requests` of `numpy`, worden tijdens uitvoering uit de Python-installatie geïmporteerd. De computer die het programma uitvoert, moet dezelfde pakketten hebben.

## Uitvoeren op andere computers

De container heeft **Python 3.8 of later** nodig op de computer die hem uitvoert. Redistributable biedt aan om Python te installeren wanneer het voor het eerst nodig is.

## Problemen oplossen

**ModuleNotFoundError voor een pakket dat met pip is geïnstalleerd.**
Het pakket is geïnstalleerd voor een andere Python dan de Python die .code 18 LTS gebruikt. Controleer de versie boven aan deze pagina en voer daarna `"{{exe}}" -m pip install <package>` uit.

**Een functie ontbreekt tijdens uitvoering.**
De compiler heeft hem verwijderd omdat er geen verwijzing naar werd gevonden. Voeg `# c18: keep` toe aan de regel die hem definieert.

## Meer informatie

* [Python-tutorial](https://docs.python.org/3/tutorial/)
* [Python-standaardbibliotheek](https://docs.python.org/3/library/)
* [Python-taalnaslag](https://docs.python.org/3/reference/)
* [Python Package Index](https://pypi.org)
