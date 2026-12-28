# PHP

PHP to język skryptowy znany przede wszystkim z tworzenia stron internetowych. Uruchamia także programy wiersza poleceń i w ten sposób używa go .code 18 LTS.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **PHP**. .code 18 LTS pobiera bieżącą wersję x64 z windows.php.net (około 32 MB) i rozpakowuje ją do powyższego folderu.

`php.exe` dostępny w `PATH` jest wykrywany i używany.

## Tworzenie projektu

[Utwórz skrypt PHP](code18:new/php-script). Szablon zawiera `index.php`, który wczytuje wiersz ze standardowego wejścia funkcją `fgets(STDIN)` i wypisuje odpowiedź.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS:

1. Sprawdza składnię każdego pliku `.php` w projekcie poleceniem `php -l`.
2. Kopiuje pliki projektu do kontenera.

Program startuje z otwartego pliku albo z `index.php` lub `main.php` i jest uruchamiany poleceniem `php <plik startowy>`.

Błędy parsowania pojawiają się na liście błędów. Ostrzeżenia i nieobsłużone wyjątki w czasie działania prowadzą do pliku i wiersza zgłoszonego przez PHP.

### Rozszerzenia

Wersja PHP dla Windows zawiera rozszerzenia, takie jak `mbstring`, `openssl`, `curl` i `pdo_sqlite`, w postaci bibliotek DLL w folderze `ext`. Aby włączyć rozszerzenie, skopiuj `php.ini-development` do `php.ini` w folderze PHP i usuń znak `;` przed wierszem `extension=`:

```ini
extension_dir = "ext"
extension=mbstring
```

Komputer, który uruchamia program, potrzebuje tych samych ustawień `php.ini`.

## Uruchamianie na innych komputerach

Kontener wymaga **PHP** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy.

## Więcej informacji

* [Podręcznik PHP](https://www.php.net/manual/pl/)
* [PHP w wierszu poleceń](https://www.php.net/manual/pl/features.commandline.php)
* [Composer](https://getcomposer.org/doc/)
