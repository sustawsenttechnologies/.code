# MSVC Build Tools

MSVC is de C- en C++-compiler van Microsoft, met linker en Windows SDK. .code 18 LTS gebruikt hem om C- en C++-programma's te bouwen, inclusief Win32-bureaubladtoepassingen. Rust gebruikt ook de MSVC-linker wanneer die is geïnstalleerd, en [Swift](code18:topic/swift) heeft hem nodig om zijn programma's te linken.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **MSVC Build Tools**. .code 18 LTS start het Visual Studio-installatieprogramma met de workload **Desktopontwikkeling met C++** en de aanbevolen onderdelen.

* De download is ongeveer 2,6 GB en neemt ongeveer 7 GB op schijf in beslag.
* De Build Tools worden voor alle gebruikers geïnstalleerd. Windows vraagt om beheerdersmachtiging.
* Voor de Build Tools gelden de licentievoorwaarden van Visual Studio, die je in het Visual Studio-installatieprogramma accepteert.

Als Visual Studio 2017 of later met de C++-workload al is geïnstalleerd, wordt die compiler gedetecteerd en gebruikt.

> **Tip** Als je alleen kleine C- of C++-programma's hoeft te bouwen, is [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) een veel kleinere download die dezelfde sjablonen bouwt.

## Een project maken

| Sjabloon | Inhoud |
|---|---|
| [Console-app (C++)](code18:new/cpp-console) | `main.cpp` die een regel leest en een antwoord schrijft |
| [Windows-bureaubladapp (C++)](code18:new/cpp-win32) | `main.cpp` met `wWinMain`, een vensterklasse en een berichtenlus |
| [Console-app (C)](code18:new/c-console) | `main.c` |

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS compileert alle `.c`- en `.cpp`-bestanden in de projectmap en de submappen tot één programma:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++-bestanden worden gecompileerd als C++20 en C-bestanden als C17. Bronbestanden worden als UTF-8 gelezen.
* De C-runtime wordt statisch gelinkt (`/MT`), zodat het programma geen Visual C++ Redistributable nodig heeft.
* Een programma met `WinMain` of `wWinMain` wordt gelinkt als Windows-toepassing (`/SUBSYSTEM:WINDOWS`). `wWinMain` en `wmain` definiëren ook `UNICODE` en `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` en `uuid` worden automatisch gelinkt.
* De configuratie Debug gebruikt `/Od /Zi`.

Compilerfouten zoals `C2065` en linkerfouten zoals `LNK2019` verschijnen in de **Foutenlijst**.

Wanneer meerdere C- en C++-compilers zijn geïnstalleerd, gebruikt .code 18 LTS eerst MSVC, dan Clang, dan Zig.

## Uitvoeren op andere computers

Het programma is een systeemeigen Windows-uitvoerbaar bestand met de C-runtime erin. De andere computer heeft alleen Redistributable nodig.

## Problemen oplossen

**LNK2019: unresolved external symbol.**
De functie is gedeclareerd maar in geen enkel bronbestand gedefinieerd, of staat in een bibliotheek die niet is gelinkt. Voeg een regel `#pragma comment(lib, "name.lib")` toe voor andere Windows-bibliotheken.

**C1083: Cannot open include file.**
Headerbestanden moeten in de projectmap of in de Windows SDK staan. Gebruik in `#include "..."` een pad ten opzichte van het bronbestand.

**Het programma toont onleesbare tekens.**
Sla bronbestanden op als UTF-8 (de standaard in .code 18 LTS) en roep `SetConsoleOutputCP(CP_UTF8)` aan voordat je niet-ASCII-tekst afdrukt.

## Meer informatie

* [C++ in Visual Studio](https://learn.microsoft.com/cpp/)
* [Naslag voor de C-taal](https://learn.microsoft.com/cpp/c-language/)
* [Win32-bureaubladprogrammering](https://learn.microsoft.com/windows/win32/)
* [Compileropties](https://learn.microsoft.com/cpp/build/reference/compiler-options)
