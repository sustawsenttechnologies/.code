# Node.js

Node.js uruchamia JavaScript poza przeglądarką. .code 18 LTS używa go do sprawdzania i uruchamiania programów w JavaScript, do uruchamiania `npm` oraz jako środowiska uruchomieniowego programów w TypeScript.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Node.js**. .code 18 LTS pobiera bieżące wydanie LTS dla Windows x64 z nodejs.org (około 34 MB) i rozpakowuje je do powyższego folderu. `npm` jest dołączony.

Instalacja Node.js dostępna w `PATH` jest wykrywana i używana.

## Tworzenie projektu

[Utwórz aplikację Node.js](code18:new/node-console). Szablon zawiera:

```
package.json
index.js
.gitignore
```

`index.js` pyta o imię za pomocą `node:readline/promises` i wypisuje odpowiedź.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. Dla folderu z `package.json` .code 18 LTS:

1. Uruchamia `npm install` i `npm run build`, jeśli `package.json` zawiera skrypt `build`.
2. Sprawdza składnię każdego pliku `.js`, `.mjs` i `.cjs` poleceniem `node --check`.
3. Kopiuje pliki projektu do kontenera. Folder `node_modules` jest pomijany, a foldery `dist`, `build` i `out` są zachowywane.
4. Uruchamia `npm install --omit=dev`, aby spakować tylko zależności produkcyjne.

Program startuje z pliku wskazanego w polu `main` pliku `package.json` albo z `index.js`.

Błędy składni pojawiają się na liście błędów. Nieobsłużony wyjątek w czasie działania prowadzi do pliku i wiersza ze stosu wywołań.

> **Uwaga** Folder zawierający `bunfig.toml` lub `bun.lock` jest kompilowany jako projekt [Bun](code18:topic/bun), a folder z `deno.json` jako projekt [Deno](code18:topic/deno).

## Uruchamianie na innych komputerach

Kontener wymaga **Node.js** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy.

## Rozwiązywanie problemów

**npm install kończy się błędem sieci.**
npm pobiera pakiety z registry.npmjs.org. Sprawdź połączenie i ustawienia serwera proxy, a następnie skompiluj ponownie.

**Cannot find module.**
Dodaj pakiet do sekcji `dependencies` w `package.json`, a nie do `devDependencies`. Zależności deweloperskie nie są pakowane.

## Więcej informacji

* [Dokumentacja Node.js](https://nodejs.org/docs/latest/api/)
* [Nauka Node.js](https://nodejs.org/learn)
* [Dokumentacja npm](https://docs.npmjs.com)
* [Dokumentacja JavaScript (MDN)](https://developer.mozilla.org/pl/docs/Web/JavaScript)
