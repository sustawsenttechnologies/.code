# Zig

Zig to język programowania systemowego ogólnego przeznaczenia wraz z zestawem narzędzi. Jego kompilator buduje kod w Zig, a także kompiluje C i C++ na dowolną platformę, dlatego .code 18 LTS używa go jako trzeciej opcji dla projektów C i C++.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Zig**. .code 18 LTS pobiera najnowsze stabilne wydanie dla Windows x64 z ziglang.org (około 95 MB) i rozpakowuje je do powyższego folderu.

## Tworzenie projektu

[Utwórz program w Zig](code18:new/zig-console). Szablon zawiera jeden plik `main.zig`, który wypisuje powitanie funkcją `std.debug.print`.

Zig nie osiągnął jeszcze wersji 1.0, a biblioteka standardowa zmienia się między wydaniami. Szablon używa wyłącznie funkcji, które od kilku wydań pozostają bez zmian.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>.

* **Bez `build.zig`** .code 18 LTS kompiluje `main.zig` (albo `src\main.zig`, albo otwarty plik):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<nazwa>.exe
  ```

* **Z `build.zig`** .code 18 LTS uruchamia `zig build -Doptimize=ReleaseSmall` i pakuje plik wykonywalny instalowany przez skrypt budowania. Skrypt musi wywoływać `b.installArtifact(exe)`.

Konfiguracja Debug używa `-O Debug`, które zachowuje kontrole bezpieczeństwa i informacje debugowania.

## Kompilowanie C i C++ za pomocą Zig

Gdy nie zainstalowano ani MSVC, ani Clang, projekty C i C++ są kompilowane przez `zig cc` i `zig c++` dla platformy `x86_64-windows-gnu`. Opcje wspólne dla wszystkich kompilacji C i C++ opisano na stronie [MSVC Build Tools](code18:topic/msvc).

## Uruchamianie na innych komputerach

Programy w Zig są natywnymi plikami wykonywalnymi. Na drugim komputerze wystarczy Redistributable.

## Rozwiązywanie problemów

**zig build did not install an executable.**
Dodaj `b.installArtifact(exe);` do funkcji `build` w pliku `build.zig`.

**Kod ze starszego poradnika się nie kompiluje.**
Sprawdź informacje o wydaniu dla swojej wersji Zig ({{version}}). Nazwy w bibliotece standardowej, na przykład funkcje wejścia-wyjścia, zmieniają się między wydaniami.

## Więcej informacji

* [Dokumentacja Zig](https://ziglang.org/documentation/master/)
* [Biblioteka standardowa Zig](https://ziglang.org/documentation/master/std/)
* [Nauka Zig](https://ziglang.org/learn/)
