# Deno

Deno to środowisko uruchomieniowe JavaScript i TypeScript z wbudowanym sprawdzaniem typów, formatowaniem i testami. Uruchamia TypeScript bezpośrednio, bez osobnego etapu kompilacji.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Deno**. .code 18 LTS pobiera najnowsze wydanie dla Windows x64 z GitHub (około 45 MB) i sprawdza je z opublikowaną sumą kontrolną SHA-256.

## Tworzenie projektu

[Utwórz aplikację Deno](code18:new/deno-app). Szablon zawiera `deno.json` i `main.ts`, który pyta o imię funkcją `prompt()` i wypisuje odpowiedź.

Pakiety z JSR lub npm importuje się z prefiksem, na przykład:

```ts
import { assertEquals } from "jsr:@std/assert";
```

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. Folder z `deno.json` lub `deno.jsonc` jest kompilowany jako projekt Deno. .code 18 LTS:

1. Uruchamia `deno check` dla pliku startowego, aby zgłosić błędy typów.
2. Kopiuje pliki projektu do kontenera.

Plikiem startowym jest otwarty plik albo pierwszy z plików `main.ts`, `mod.ts`, `src\main.ts` i `main.js`.

Błędy typów pojawiają się na liście błędów razem z kodem i lokalizacją.

> **Ważne** Programy są uruchamiane poleceniem `deno run -A`, które nadaje wszystkie uprawnienia (pliki, sieć, zmienne środowiskowe i podprocesy). Uruchamiaj tylko kontenery z zaufanych źródeł.

## Uruchamianie na innych komputerach

Kontener wymaga **Deno** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy. Importy zdalne są pobierane i zapisywane w pamięci podręcznej przy pierwszym uruchomieniu.

## Więcej informacji

* [Dokumentacja Deno](https://docs.deno.com)
* [Biblioteka standardowa Deno (JSR)](https://jsr.io/@std)
* [Uprawnienia](https://docs.deno.com/runtime/fundamentals/security/)
