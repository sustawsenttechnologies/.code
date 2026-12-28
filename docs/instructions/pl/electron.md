# Electron

Electron służy do tworzenia aplikacji klasycznych w HTML, CSS i JavaScript. Każda aplikacja działa jako główny proces Node.js z jednym lub kilkoma oknami Chromium.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Electron**. .code 18 LTS pobiera najnowsze stabilne wydanie Electron dla Windows x64 z GitHub (około 115 MB). Do kompilacji projektu potrzebny jest też [Node.js](code18:topic/node) (dla `npm`), więc zaznacz również jego.

Projekty nie pobierają własnej kopii Electron. Podczas kompilacji .code 18 LTS ustawia `ELECTRON_SKIP_BINARY_DOWNLOAD=1`, a programy działają na Electronie zainstalowanym tutaj.

## Tworzenie projektu

[Utwórz aplikację Electron](code18:new/electron-app). Szablon zawiera:

| Plik | Przeznaczenie |
|---|---|
| `package.json` | Nazwa, wersja i `"main": "main.js"`. Zawiera `electron` w sekcji `devDependencies`. |
| `main.js` | Proces główny. Tworzy okno i zamyka aplikację po zamknięciu ostatniego okna. |
| `preload.js` | Przekazuje stronie numery wersji Electron, Chromium i Node.js przez `contextBridge`. |
| `index.html`, `styles.css`, `renderer.js` | Strona wyświetlana w oknie. |

Okno zachowuje domyślne ustawienia Electron: izolacja kontekstu jest włączona, integracja z Node.js wyłączona, a `index.html` ustawia zasady Content Security Policy. Nie zmieniaj tych ustawień. Strona powinna korzystać z Node.js wyłącznie przez funkcje udostępnione w `preload.js`.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. Folder jest kompilowany jako projekt Electron, gdy `package.json` wymienia `electron` w sekcji `dependencies` lub `devDependencies`. .code 18 LTS:

1. Uruchamia `npm run build`, jeśli `package.json` zawiera skrypt `build`.
2. Sprawdza składnię każdego pliku JavaScript poleceniem `node --check`.
3. Kopiuje projekt do kontenera bez folderu `node_modules`.
4. Instaluje zależności produkcyjne poleceniem `npm install --omit=dev`.

Aplikacja otwiera własne okno. Komunikaty wypisane przez `console.log` w procesie głównym pojawiają się w oknie Dane wyjściowe. Aby zobaczyć komunikaty strony, otwórz narzędzia deweloperskie z procesu głównego:

```js
window.webContents.openDevTools();
```

## Uruchamianie na innych komputerach

Kontener wymaga **Electron** na komputerze, który go uruchamia. Redistributable proponuje instalację, gdy jest potrzebna po raz pierwszy, a wszystkie programy Electron na tym komputerze korzystają z tej samej kopii. Dzięki temu programy są małe: szablon mieści się w kontenerze o rozmiarze kilku kilobajtów.

## Rozwiązywanie problemów

**Okno jest puste.**
Sprawdź ścieżkę w `window.loadFile(...)`. Ścieżki są względne wobec folderu zawierającego `package.json`.

**require is not defined na stronie.**
Tak działa izolacja kontekstu. Przenieś kod Node.js do `main.js` lub `preload.js` i wywołuj go przez `contextBridge`.

## Więcej informacji

* [Dokumentacja Electron](https://www.electronjs.org/docs/latest/)
* [Model procesów](https://www.electronjs.org/docs/latest/tutorial/process-model)
* [Lista kontrolna bezpieczeństwa](https://www.electronjs.org/docs/latest/tutorial/security)
* [Interfejs API Electron](https://www.electronjs.org/docs/latest/api/app)
