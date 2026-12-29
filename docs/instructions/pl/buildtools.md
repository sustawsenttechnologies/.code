# .code 18 Build Tools

.code 18 Build Tools kompilują i uruchamiają projekty .code 18 bez edytora. Zawierają kompilator `dotcode` i dwa wiersze polecenia, w których są gotowe wszystkie zainstalowane języki. Build Tools instalują się dla wszystkich użytkowników w folderze `C:\Program Files\.code 18 Build Tools`.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja i aktualizacje

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **.code 18 Build Tools**. Setup proponuje je także na stronie **Języki i narzędzia**.

Gdy pojawi się nowsza kompilacja, **Języki i narzędzia** pokazują ją obok zainstalowanej wersji. Z wiersza polecenia:

```
dotcode buildtools status
dotcode buildtools update
```

Kilka wersji może być zainstalowanych obok siebie: `dotcode buildtools use <wersja>` przełącza między nimi.

## Menu Start

Folder **.code 18 Build Tools** w menu Start ma dwa skróty:

| Skrót | Co otwiera |
|---|---|
| **.code 18 Build Tools Command Prompt** | Wiersz polecenia ze wszystkimi zainstalowanymi językami w `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell ze wszystkimi zainstalowanymi językami w `PATH`. |

## Najczęściej używane polecenia

| Polecenie | Co robi |
|---|---|
| `help` | Wypisuje wszystkie polecenia. `help <polecenie>` pokazuje jego opcje i przykłady. |
| `new <szablon> <nazwa>` | Tworzy projekt z szablonu. |
| `build` | Kompiluje projekt w bieżącym folderze. `build --code` pakuje go też do pliku `.code`. |
| `build --all` | Kompiluje wszystkie projekty w folderze i jego podfolderach, kilka naraz. `--changed` pomija te, w których nic się nie zmieniło. |
| `run <program>` | Uruchamia program `.code` albo `.code18` w tym oknie. |
| `watch --run` | Kompiluje i uruchamia projekt po każdej zmianie pliku. |
| `doctor` | Sprawdza Build Tools, każdy język, `PATH` i ustawienia Windows oraz mówi, co naprawić. |
| `versions` | Pokazuje wszystkie zainstalowane języki z wersjami. |
| `toolchains update` | Aktualizuje języki zainstalowane przez .code 18. `--check` tylko pokazuje, co jest nowe. |
| `config export` | Zapisuje zainstalowane języki do pliku `.dotcodeconfig`. `config install` przygotowuje z niego inny komputer. |
| `binary <file>` | Pokazuje, co jest w pliku EXE lub DLL i których bibliotek DLL brakuje. |

## Usuwanie Build Tools

Usuń **.code 18 Build Tools** w **Aplikacje i funkcje** w Ustawieniach Windows albo wpisz `dotcode buildtools uninstall`. Języki zainstalowane przez .code 18 zostają.

Jeśli w menu Start brakuje skrótu Build Tools, uruchom **Napraw** w .code 18 Setup.
