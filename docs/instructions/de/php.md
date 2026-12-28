# PHP

PHP ist eine Skriptsprache, die vor allem aus der Webentwicklung bekannt ist. Sie führt auch Befehlszeilenprogramme aus, und so verwendet .code 18 LTS sie.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **PHP**. .code 18 LTS lädt den aktuellen x64-Build von windows.php.net (etwa 32 MB) herunter und entpackt ihn in den oben angezeigten Ordner.

Eine `php.exe` im `PATH` wird erkannt und verwendet.

## Projekt erstellen

[PHP-Skript erstellen](code18:new/php-script). Die Vorlage enthält `index.php`, das mit `fgets(STDIN)` eine Zeile von der Standardeingabe liest und eine Antwort ausgibt.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS:

1. Prüft die Syntax jeder `.php`-Datei im Projekt mit `php -l`.
2. Kopiert die Projektdateien in den Container.

Das Programm beginnt bei der geöffneten Datei oder bei `index.php` oder `main.php` und wird mit `php <entry>` ausgeführt.

Analysefehler erscheinen in der **Fehlerliste**. Warnungen und nicht behandelte Ausnahmen zur Laufzeit verweisen auf die Datei und Zeile, die PHP meldet.

### Erweiterungen

Der PHP-Build für Windows enthält Erweiterungen wie `mbstring`, `openssl`, `curl` und `pdo_sqlite` als DLLs im Ordner `ext`. Um eine davon zu aktivieren, kopieren Sie im PHP-Ordner `php.ini-development` nach `php.ini` und entfernen das `;` vor der Zeile `extension=`:

```ini
extension_dir = "ext"
extension=mbstring
```

Der ausführende Computer braucht dieselben Einstellungen in `php.ini`.

## Auf anderen Computern ausführen

Der Container braucht **PHP** auf dem ausführenden Computer. Die Redistributable bietet die Installation an, sobald es zum ersten Mal benötigt wird.

## Weitere Informationen

* [PHP-Handbuch](https://www.php.net/manual/de/)
* [PHP auf der Befehlszeile](https://www.php.net/manual/de/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)
