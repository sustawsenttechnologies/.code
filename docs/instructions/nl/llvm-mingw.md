# LLVM / Clang (MinGW)

llvm-mingw is een volledige C- en C++-toolchain voor Windows, gebaseerd op Clang, LLD en de headers en bibliotheken van MinGW-w64. Er zijn geen Visual Studio-onderdelen voor nodig, dus het is de snelste manier om C- en C++-programma's te bouwen in .code 18 LTS.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **LLVM / Clang (MinGW)**. .code 18 LTS downloadt de nieuwste x86-64-release (ongeveer 175 MB) en pakt die uit in de map hierboven. Er wordt niets systeembreed geïnstalleerd.

## Een project maken

| Sjabloon | Inhoud |
|---|---|
| [Console-app (C++)](code18:new/cpp-console) | `main.cpp` die een regel leest en een antwoord schrijft |
| [Windows-bureaubladapp (C++)](code18:new/cpp-win32) | `main.cpp` met `wWinMain`, een vensterklasse en een berichtenlus |
| [Console-app (C)](code18:new/c-console) | `main.c` |

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. Wanneer de [MSVC Build Tools](code18:topic/msvc) niet zijn geïnstalleerd, compileert .code 18 LTS alle `.c`- en `.cpp`-bestanden in de projectmap met Clang:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++-bestanden worden gecompileerd als C++20 en C-bestanden als C17.
* `-static` neemt de C- en C++-runtimes op in het programma, zodat het niet afhankelijk is van MinGW-DLL's.
* Een programma met `WinMain` of `wWinMain` wordt gelinkt met `-mwindows`. `wWinMain` en `wmain` voegen `-municode` toe.
* Veelgebruikte Windows-bibliotheken (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) worden automatisch gelinkt.
* De configuratie Debug gebruikt `-g` in plaats van `-O2`.

Waarschuwingen en fouten verschijnen in de **Foutenlijst** met bestand, regel en kolom.

Als MSVC ook is geïnstalleerd, gebruikt .code 18 LTS MSVC. Verwijder MSVC via **Extra > Talen en hulpprogramma's** als je wilt dat Clang je projecten bouwt.

## Uitvoeren op andere computers

Het programma is een systeemeigen Windows-uitvoerbaar bestand zonder extra DLL's. De andere computer heeft alleen Redistributable nodig.

## Problemen oplossen

**undefined reference naar een Windows-functie.**
Link de bibliotheek met een pragma dat Clang herkent, of neem de header op die de functie declareert. Gebruik bijvoorbeeld `#pragma comment(lib, "winmm")` voor `PlaySound`.

**fatal error: 'file.h' file not found.**
Houd headers in de projectmap en neem ze op met een relatief pad.

## Meer informatie

* [Clang-documentatie](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++-naslag](https://en.cppreference.com)
