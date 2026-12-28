# Rozszerzenia

Rozszerzenia dodają do edytora .code 18 LTS narzędzia, języki, motywy kolorów i fragmenty kodu. Otwórz je przez **Rozszerzenia > Zarządzaj rozszerzeniami** albo <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>X</kbd>.

## Instalowanie rozszerzenia

1. Otwórz **Rozszerzenia > Zarządzaj rozszerzeniami**.
2. Znajdź rozszerzenie wyszukiwarką i dwoma filtrami (zainstalowane, aktualizacje, kategoria).
3. Wybierz **Zainstaluj** i przeczytaj, co rozszerzenie będzie mogło robić.

Działa od razu, bez ponownego uruchamiania .code 18 LTS. Gdy pojawi się nowsza wersja, przycisk zmienia się w **Aktualizuj**.

**Zainstaluj z pliku** instaluje plik `.code18ext` otrzymany od kogoś innego. Takiego pliku nie sprawdza lista rozszerzeń, więc instaluj go tylko wtedy, gdy ufasz autorowi.

## Co może rozszerzenie

Każde rozszerzenie działa na odizolowanej stronie. Nie ma dostępu do plików, programów ani internetu, jeśli nie zgodzisz się na to przy instalacji. Aktualizacja, która chce więcej, pyta ponownie.

| Dostęp | Co oznacza |
|---|---|
| Otwarty plik | Czytanie i zmienianie pliku w edytorze. |
| Projekt | Czytanie, a czasem też zmienianie plików otwartego projektu. Nigdy plików poza nim. |
| Internet | Wysyłanie i odbieranie danych, dla wszystkich adresów albo tylko wymienionych. |
| Programy | Uruchamianie wymienionych programów, na przykład `git`. |

> [!WARNING]
> Rozszerzenie, które może uruchamiać program, może zrobić to samo co ten program z Twoimi uprawnieniami. Sprawdź, kto je zrobił.

## Używanie rozszerzeń

Każde rozszerzenie ma własną pozycję w menu **Rozszerzenia** ze swoimi poleceniami i panelem. Polecenia mogą też być w menu pod prawym przyciskiem w kodzie i w eksploratorze projektu oraz w wyszukiwarce poleceń (<kbd>Ctrl</kbd>+<kbd>Q</kbd>). Motywy kolorów są w **Widok > Motyw edytora**.

## Wyłączanie i usuwanie

**Wyłącz** zostawia rozszerzenie, ale go nie uruchamia. **Usuń** kasuje je razem ze wszystkim, co zapisało. Jeśli rozszerzenie jest uszkodzone, uruchom **Napraw** w .code 18 LTS Setup.

## Rozszerzenia .code 18 LTS

| Rozszerzenie | Co dodaje |
|---|---|
| **Git** | Zmiany, przygotowanie, commity, gałęzie, pobieranie i wysyłanie, historia i porównanie. Wymaga Git for Windows. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>G</kbd> |
| **Klient HTTP** | Wysyła żądania do API z panelu albo z plików `.http`. <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> wysyła żądanie przy kursorze. |
| **Podgląd Markdown** | Pokazuje plik `.md` tak, jak będzie wyglądał, na bieżąco podczas pisania. <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>V</kbd> |

## Rozszerzenia tylko dla LTS

Okno rozszerzeń .code 18 LTS ma też rozszerzenia, których zwykły .code 18 nie oferuje. Pokazuje je filtr **Tylko dla LTS**. Inne nowe rozszerzenia zwykłego .code 18 nie pojawiają się w LTS.

| Rozszerzenie | Co dodaje |
|---|---|
| **Bezpieczeństwo zależności** | Znajduje znane luki w pakietach projektu (npm, NuGet, PyPI, Cargo, Go, Maven, Composer, RubyGems, Pub), pokazuje wersję, która je naprawia, i zapisuje listę SBOM w formacie CycloneDX. |
| **Terminy wsparcia** | Pokazuje, do kiedy języki, środowiska, frameworki i obrazy kontenerów projektu dostają poprawki bezpieczeństwa i na którą wersję przejść. |
| **Wykrywanie haseł i kluczy** | Znajduje hasła, klucze prywatne i tokeny w plikach projektu, zanim trafią do repozytorium. Działa bez internetu i sprawdza ponownie każdy zapisany plik. |

## Tworzenie własnego

Rozszerzenie to folder z plikiem `extension.json` i kodem JavaScript. .code 18 Build Tools tworzą działający przykład i go pakują:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Plik `.code18ext` zainstaluj przez **Zainstaluj z pliku**. Format, API i dodawanie rozszerzenia do listy opisuje `extensions/README.md` w [repozytorium .code 18 LTS](https://github.com/sustawsenttechnologies/.code/tree/lts/extensions).
