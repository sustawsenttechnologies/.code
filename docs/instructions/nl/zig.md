# Zig

Zig is een systeemtaal en toolchain voor algemeen gebruik. De compiler bouwt Zig-code en kan ook C en C++ compileren voor elk doel, dus .code 18 LTS gebruikt hem als derde keus voor C- en C++-projecten.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Zig**. .code 18 LTS downloadt de nieuwste stabiele release voor Windows x64 van ziglang.org (ongeveer 95 MB) en pakt die uit in de map hierboven.

## Een project maken

[Maak een Zig-uitvoerbaar bestand](code18:new/zig-console). Het sjabloon bevat één bestand `main.zig` dat een begroeting afdrukt met `std.debug.print`.

Zig heeft versie 1.0 nog niet bereikt en de standaardbibliotheek verandert tussen releases. Het sjabloon gebruikt alleen functies die al meerdere releases ongewijzigd zijn.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>.

* **Zonder `build.zig`** compileert .code 18 LTS `main.zig` (of `src\main.zig`, of het geopende bestand):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **Met `build.zig`** voert .code 18 LTS `zig build -Doptimize=ReleaseSmall` uit en verpakt het uitvoerbare bestand dat het buildscript installeert. Het buildscript moet `b.installArtifact(exe)` aanroepen.

De configuratie Debug gebruikt `-O Debug`, waarmee veiligheidscontroles en foutopsporingsgegevens behouden blijven.

## Zig gebruiken om C en C++ te bouwen

Wanneer MSVC noch Clang is geïnstalleerd, worden C- en C++-projecten gecompileerd met `zig cc` en `zig c++` voor het doel `x86_64-windows-gnu`. Zie [MSVC Build Tools](code18:topic/msvc) voor de opties die voor alle C- en C++-builds gelden.

## Uitvoeren op andere computers

Zig-programma's zijn systeemeigen uitvoerbare bestanden. De andere computer heeft alleen Redistributable nodig.

## Problemen oplossen

**zig build heeft geen uitvoerbaar bestand geïnstalleerd.**
Voeg `b.installArtifact(exe);` toe aan de functie `build` in `build.zig`.

**Code uit een oudere tutorial wordt niet gecompileerd.**
Bekijk de releaseopmerkingen van jouw Zig-versie ({{version}}). Namen in de standaardbibliotheek, zoals I/O-functies, veranderen tussen releases.

## Meer informatie

* [Zig-documentatie](https://ziglang.org/documentation/master/)
* [Zig-standaardbibliotheek](https://ziglang.org/documentation/master/std/)
* [Zig leren](https://ziglang.org/learn/)
