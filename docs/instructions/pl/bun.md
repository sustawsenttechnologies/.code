# Bun

Bun to środowisko uruchomieniowe JavaScript i TypeScript, menedżer pakietów i bundler w jednym pliku wykonywalnym. Uruchamia TypeScript bezpośrednio i szybko startuje.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Bun**. .code 18 LTS pobiera najnowsze wydanie dla Windows x64 z GitHub (około 45 MB) i sprawdza je z opublikowaną sumą kontrolną SHA-256.

## Tworzenie projektu

[Utwórz aplikację Bun](code18:new/bun-app). Szablon zawiera:

```
package.json
bunfig.toml
index.ts
.gitignore
```

`bunfig.toml` oznacza folder jako projekt Bun. Bez niego folder z `package.json` jest kompilowany jako projekt [Node.js](code18:topic/node).

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. Folder z `bunfig.toml`, `bun.lock` lub `bun.lockb` jest kompilowany jako projekt Bun. .code 18 LTS:

1. Uruchamia `bun build <plik startowy> --target=bun`, aby zgłosić błędy składni i importów. Wynikowy pakiet jest odrzucany.
2. Kopiuje pliki projektu do kontenera.
3. Instaluje zależności produkcyjne poleceniem `bun install --production`, jeśli `package.json` je zawiera.

Plikiem startowym jest otwarty plik, pole `module` lub `main` w `package.json` albo `index.ts`. Program jest uruchamiany poleceniem `bun run <plik startowy>`.

## Uruchamianie na innych komputerach

Kontener wymaga **Bun** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy.

## Więcej informacji

* [Dokumentacja Bun](https://bun.sh/docs)
* [Interfejsy API Bun](https://bun.sh/docs/runtime/bun-apis)
* [bunfig.toml](https://bun.sh/docs/runtime/bunfig)
