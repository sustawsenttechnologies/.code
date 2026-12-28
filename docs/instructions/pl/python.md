# Python

Python to język ogólnego przeznaczenia z bogatą biblioteką standardową. .code 18 LTS ma własny kompilator Pythona: usuwa komentarze i nieużywany kod, a moduły projektu pakuje do kontenera, który startuje bezpośrednio z pliku.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Python**. .code 18 LTS pobiera oficjalny pakiet CPython dla Windows x64 z nuget.org (około 22 MB) i rozpakowuje go do powyższego folderu. Python nie jest rejestrowany w systemie Windows, a zmienna `PATH` pozostaje bez zmian.

Istniejący Python 3.8 lub nowszy jest wykrywany i używany. .code 18 LTS szuka go w tej kolejności:

1. Zmienna środowiskowa `CODE18_PYTHON` z pełną ścieżką do `python.exe`.
2. Python zainstalowany przez .code 18 LTS.
3. Instalacje zarejestrowane w systemie Windows (PEP 514), w tym z python.org.
4. Program uruchamiający `py` i `PATH`.

## Tworzenie projektu

[Utwórz aplikację w Pythonie](code18:new/python-console). Szablon zawiera `main.py`, który pyta o imię i wypisuje odpowiedź.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. Program startuje z otwartego pliku albo z `__main__.py`, `main.py` lub `app.py`. Kontener otrzymuje nazwę folderu projektu.

Kompilator:

1. Śledzi importy od pliku startowego i pakuje każdy moduł i pakiet należący do folderu projektu.
2. Usuwa komentarze, docstringi i puste wiersze oraz skraca wcięcia.
3. Pomija funkcje i klasy, które nigdy nie są używane.

Błędy składni pojawiają się na liście błędów, zanim cokolwiek zostanie uruchomione. Wyjątek w czasie działania prowadzi do wiersza z traceback.

Konfiguracja Debug zachowuje numery wierszy bez zmian, więc traceback dokładnie odpowiada kodowi źródłowemu.

### Kontrolowanie tego, co usuwa kompilator

Kod osiągany wyłącznie przez `getattr`, `globals()`, `eval` i podobne mechanizmy jest wykrywany, a moduł, który ich używa, jest pakowany w całości. Gdy potrzebujesz większej kontroli, użyj tych komentarzy:

| Komentarz | Działanie |
|---|---|
| `# c18: keep` | W wierszu definicji funkcji lub klasy albo w wierszu nad nim: zachowuje ją, nawet jeśli nic jej nie wywołuje. |
| `# c18: no-shake` | W dowolnym miejscu modułu: zachowuje całą zawartość modułu. |
| `# c18: no-split` | W wierszu definicji funkcji albo w wierszu nad nim: w kontenerze `.code18` zostawia funkcję w module zamiast ładować ją przy pierwszym wywołaniu. |

### Pakiety z pip

Pakowane są tylko moduły z folderu projektu. Pakiety zainstalowane przez `pip`, takie jak `requests` lub `numpy`, są importowane z instalacji Pythona w czasie działania. Komputer, który uruchamia program, potrzebuje tych samych pakietów.

## Uruchamianie na innych komputerach

Kontener wymaga **Pythona 3.8 lub nowszego** na komputerze, który go uruchamia. Redistributable proponuje instalację Pythona, gdy jest potrzebny po raz pierwszy.

## Rozwiązywanie problemów

**ModuleNotFoundError dla pakietu zainstalowanego przez pip.**
Pakiet zainstalowano dla innego Pythona niż ten, którego używa .code 18 LTS. Sprawdź wersję na górze tej strony i uruchom `"{{exe}}" -m pip install <pakiet>`.

**W czasie działania brakuje funkcji.**
Kompilator ją usunął, bo nie znalazł do niej żadnego odwołania. Dodaj `# c18: keep` w wierszu, w którym jest zdefiniowana.

## Więcej informacji

* [Samouczek Pythona](https://docs.python.org/pl/3/tutorial/)
* [Biblioteka standardowa Pythona](https://docs.python.org/pl/3/library/)
* [Dokumentacja języka Python](https://docs.python.org/pl/3/reference/)
* [Python Package Index](https://pypi.org)
