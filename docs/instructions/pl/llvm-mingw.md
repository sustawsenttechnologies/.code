# LLVM / Clang (MinGW)

llvm-mingw to kompletny zestaw narzędzi C i C++ dla Windows oparty na Clang, LLD oraz nagłówkach i bibliotekach MinGW-w64. Nie wymaga żadnych składników Visual Studio, dlatego jest najszybszym sposobem na kompilowanie programów w C i C++ w .code 18 LTS.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **LLVM / Clang (MinGW)**. .code 18 LTS pobiera najnowsze wydanie dla x86-64 (około 175 MB) i rozpakowuje je do powyższego folderu. Nic nie jest instalowane w systemie.

## Tworzenie projektu

| Szablon | Zawartość |
|---|---|
| [Aplikacja konsolowa (C++)](code18:new/cpp-console) | `main.cpp`, który wczytuje wiersz i wypisuje odpowiedź |
| [Aplikacja klasyczna Windows (C++)](code18:new/cpp-win32) | `main.cpp` z funkcją `wWinMain`, klasą okna i pętlą komunikatów |
| [Aplikacja konsolowa (C)](code18:new/c-console) | `main.c` |

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. Gdy [MSVC Build Tools](code18:topic/msvc) nie są zainstalowane, .code 18 LTS kompiluje wszystkie pliki `.c` i `.cpp` z folderu projektu za pomocą Clang:

```
clang++ -std=c++20 -O2 -Wall -static <źródła> -o <nazwa>.exe
```

* Pliki C++ są kompilowane jako C++20, a pliki C jako C17.
* `-static` dołącza biblioteki uruchomieniowe C i C++ do programu, więc nie zależy on od bibliotek DLL MinGW.
* Program z funkcją `WinMain` lub `wWinMain` jest konsolidowany z `-mwindows`. `wWinMain` i `wmain` dodają `-municode`.
* Popularne biblioteki Windows (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) są dołączane automatycznie.
* Konfiguracja Debug używa `-g` zamiast `-O2`.

Ostrzeżenia i błędy pojawiają się na liście błędów z plikiem, wierszem i kolumną.

Gdy zainstalowano także MSVC, .code 18 LTS używa MSVC. Jeśli chcesz, aby projekty kompilował Clang, usuń MSVC w **Narzędzia > Języki i narzędzia**.

## Uruchamianie na innych komputerach

Program jest natywnym plikiem wykonywalnym Windows bez dodatkowych bibliotek DLL. Na drugim komputerze wystarczy Redistributable.

## Rozwiązywanie problemów

**undefined reference do funkcji Windows.**
Dołącz bibliotekę dyrektywą, którą rozumie Clang, albo dołącz nagłówek z deklaracją funkcji. Na przykład dla `PlaySound` użyj `#pragma comment(lib, "winmm")`.

**fatal error: 'plik.h' file not found.**
Trzymaj pliki nagłówkowe w folderze projektu i dołączaj je ze ścieżką względną.

## Więcej informacji

* [Dokumentacja Clang](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [Dokumentacja C++](https://pl.cppreference.com)
