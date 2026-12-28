# MSVC Build Tools

MSVC to kompilator C i C++, konsolidator i Windows SDK firmy Microsoft. .code 18 LTS używa go do kompilowania programów w C i C++, w tym aplikacji Win32. Rust również korzysta z konsolidatora MSVC, gdy jest zainstalowany, a [Swift](code18:topic/swift) potrzebuje go do łączenia swoich programów.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **MSVC Build Tools**. .code 18 LTS uruchamia Instalator programu Visual Studio z obciążeniem **Programowanie aplikacji klasycznych w języku C++** i zalecanymi składnikami.

* Do pobrania jest około 2,6 GB, a na dysku zajętych zostaje około 7 GB.
* Build Tools są instalowane dla wszystkich użytkowników. System Windows poprosi o uprawnienia administratora.
* Build Tools podlegają postanowieniom licencyjnym Visual Studio, które akceptujesz w Instalatorze programu Visual Studio.

Jeśli zainstalowano Visual Studio 2017 lub nowsze z obciążeniem C++, jego kompilator jest wykrywany i używany.

> **Porada** Do małych programów w C i C++ wystarczy [LLVM / Clang (MinGW)](code18:topic/llvm-mingw). Jest znacznie mniejszy do pobrania i kompiluje te same szablony.

## Tworzenie projektu

| Szablon | Zawartość |
|---|---|
| [Aplikacja konsolowa (C++)](code18:new/cpp-console) | `main.cpp`, który wczytuje wiersz i wypisuje odpowiedź |
| [Aplikacja klasyczna Windows (C++)](code18:new/cpp-win32) | `main.cpp` z funkcją `wWinMain`, klasą okna i pętlą komunikatów |
| [Aplikacja konsolowa (C)](code18:new/c-console) | `main.c` |

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS kompiluje wszystkie pliki `.c` i `.cpp` z folderu projektu i jego podfolderów w jeden program:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <źródła> /link /SUBSYSTEM:CONSOLE
```

* Pliki C++ są kompilowane jako C++20, a pliki C jako C17. Pliki źródłowe są czytane w kodowaniu UTF-8.
* Biblioteka uruchomieniowa C jest konsolidowana statycznie (`/MT`), więc program nie wymaga pakietu Visual C++ Redistributable.
* Program z funkcją `WinMain` lub `wWinMain` jest konsolidowany jako aplikacja Windows (`/SUBSYSTEM:WINDOWS`). `wWinMain` i `wmain` dodatkowo definiują `UNICODE` i `_UNICODE`.
* Biblioteki `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` i `uuid` są dołączane automatycznie.
* Konfiguracja Debug używa `/Od /Zi`.

Błędy kompilatora, takie jak `C2065`, i konsolidatora, takie jak `LNK2019`, pojawiają się na liście błędów.

Gdy zainstalowano kilka kompilatorów C i C++, .code 18 LTS używa najpierw MSVC, potem Clang, a na końcu Zig.

## Uruchamianie na innych komputerach

Program jest natywnym plikiem wykonywalnym Windows z wbudowaną biblioteką uruchomieniową C. Na drugim komputerze wystarczy Redistributable.

## Rozwiązywanie problemów

**LNK2019: unresolved external symbol.**
Funkcja jest zadeklarowana, ale nie zdefiniowano jej w żadnym pliku źródłowym albo znajduje się w bibliotece, która nie jest dołączona. Inne biblioteki Windows dołącz wierszem `#pragma comment(lib, "nazwa.lib")`.

**C1083: Cannot open include file.**
Pliki nagłówkowe muszą znajdować się w folderze projektu lub w Windows SDK. W `#include "..."` podawaj ścieżkę względem pliku źródłowego.

**Program wypisuje nieczytelne znaki.**
Zapisuj pliki źródłowe w UTF-8 (domyślne ustawienie .code 18 LTS) i przed wypisaniem tekstu spoza ASCII wywołaj `SetConsoleOutputCP(CP_UTF8)`.

## Więcej informacji

* [C++ w Visual Studio](https://learn.microsoft.com/pl-pl/cpp/)
* [Dokumentacja języka C](https://learn.microsoft.com/pl-pl/cpp/c-language/)
* [Programowanie aplikacji klasycznych Win32](https://learn.microsoft.com/pl-pl/windows/win32/)
* [Opcje kompilatora](https://learn.microsoft.com/pl-pl/cpp/build/reference/compiler-options)
