# TypeScript

TypeScript dodaje do JavaScript typy statyczne. .code 18 LTS kompiluje TypeScript do JavaScript natywnym kompilatorem TypeScript i uruchamia wynik w Node.js.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **TypeScript**. .code 18 LTS pobiera natywną wersję kompilatora dla Windows z npm (około 12 MB) i instaluje także [Node.js](code18:topic/node) do uruchamiania programów.

## Tworzenie projektu

[Utwórz aplikację TypeScript](code18:new/typescript-console). Szablon zawiera:

```
tsconfig.json
src\main.ts
.gitignore
```

`tsconfig.json` włącza tryb `strict`, kompiluje do ES2022 i używa rozwiązywania modułów Node.js, a `rootDir` wskazuje folder `src`.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>.

* **Z `tsconfig.json`** .code 18 LTS uruchamia `tsc -p tsconfig.json` i zapisuje JavaScript w kontenerze. Program startuje z `src\main.ts`, `src\index.ts`, `main.ts` lub `index.ts` albo z otwartego pliku.
* **Bez `tsconfig.json`** otwarty plik jest kompilowany z opcjami `--strict --target es2022 --module nodenext`.

Błędy typów pojawiają się na liście błędów razem z kodem, na przykład `TS2322`, i przerywają kompilację.

> **Uwaga** Jeśli folder zawiera również `package.json`, jest kompilowany jako projekt [Node.js](code18:topic/node). Dodaj skrypt `build` uruchamiający `tsc` i ustaw w polu `main` skompilowany plik.

## Uruchamianie na innych komputerach

Kontener zawiera JavaScript i wymaga **Node.js** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy.

## Rozwiązywanie problemów

**Cannot find name 'process' lub 'require'.**
W projekcie z `package.json` zainstaluj definicje typów Node.js (`npm install --save-dev @types/node`) albo używaj `import` z modułami `node:`.

**TS5110: Option 'module' must be set to 'NodeNext'.**
Ustaw w `tsconfig.json` zarówno `module`, jak i `moduleResolution` na `nodenext`.

## Więcej informacji

* [Podręcznik TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
* [Opcje tsconfig](https://www.typescriptlang.org/tsconfig/)
* [TypeScript w Node.js](https://nodejs.org/learn/typescript/introduction)
