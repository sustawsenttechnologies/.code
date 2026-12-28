# PHP

PHP is een scripttaal die vooral bekend is van webontwikkeling. Het voert ook opdrachtregelprogramma's uit, en zo gebruikt .code 18 LTS het.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **PHP**. .code 18 LTS downloadt de huidige x64-build van windows.php.net (ongeveer 32 MB) en pakt die uit in de map hierboven.

Een `php.exe` in `PATH` wordt gedetecteerd en gebruikt.

## Een project maken

[Maak een PHP-script](code18:new/php-script). Het sjabloon bevat `index.php`, dat met `fgets(STDIN)` een regel van de standaardinvoer leest en een antwoord afdrukt.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS:

1. Controleert de syntaxis van elk `.php`-bestand in het project met `php -l`.
2. Kopieert de projectbestanden naar de container.

Het programma begint bij het geopende bestand, of bij `index.php` of `main.php`, en wordt uitgevoerd met `php <entry>`.

Parseerfouten verschijnen in de **Foutenlijst**. Waarschuwingen en onverwerkte uitzonderingen tijdens uitvoering verwijzen naar het bestand en de regel die PHP meldt.

### Extensies

De PHP-build voor Windows bevat extensies zoals `mbstring`, `openssl`, `curl` en `pdo_sqlite` als DLL's in de map `ext`. Om er een in te schakelen, kopieer je `php.ini-development` naar `php.ini` in de PHP-map en verwijder je de `;` vóór de regel `extension=`:

```ini
extension_dir = "ext"
extension=mbstring
```

De computer die het programma uitvoert, heeft dezelfde instellingen in `php.ini` nodig.

## Uitvoeren op andere computers

De container heeft **PHP** nodig op de computer die hem uitvoert. Redistributable biedt aan om het te installeren wanneer het voor het eerst nodig is.

## Meer informatie

* [PHP-handleiding](https://www.php.net/manual/en/)
* [PHP op de opdrachtregel](https://www.php.net/manual/en/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)
