# Zig

Zig ist eine universelle Systemsprache und Toolchain. Ihr Compiler erstellt Zig-Code und kann auch C und C++ für jedes Ziel kompilieren, daher verwendet .code 18 LTS ihn als dritte Wahl für C- und C++-Projekte.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Zig**. .code 18 LTS lädt die neueste stabile Version für Windows x64 von ziglang.org (etwa 95 MB) herunter und entpackt sie in den oben angezeigten Ordner.

## Projekt erstellen

[Zig-Programm erstellen](code18:new/zig-console). Die Vorlage enthält eine einzige Datei `main.zig`, die mit `std.debug.print` einen Gruß ausgibt.

Zig hat Version 1.0 noch nicht erreicht, und die Standardbibliothek ändert sich zwischen den Versionen. Die Vorlage verwendet nur Funktionen, die seit mehreren Versionen unverändert sind.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>.

* **Ohne `build.zig`** kompiliert .code 18 LTS `main.zig` (oder `src\main.zig` oder die geöffnete Datei):

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **Mit `build.zig`** führt .code 18 LTS `zig build -Doptimize=ReleaseSmall` aus und packt die Programmdatei, die das Build-Skript installiert. Das Build-Skript muss `b.installArtifact(exe)` aufrufen.

Die Konfiguration Debug verwendet `-O Debug`, wodurch Sicherheitsprüfungen und Debuginformationen erhalten bleiben.

## Zig zum Erstellen von C und C++ verwenden

Sind weder MSVC noch Clang installiert, werden C- und C++-Projekte mit `zig cc` und `zig c++` für das Ziel `x86_64-windows-gnu` kompiliert. Die Optionen, die für alle C- und C++-Builds gelten, finden Sie unter [MSVC Build Tools](code18:topic/msvc).

## Auf anderen Computern ausführen

Zig-Programme sind native Programmdateien. Der andere Computer braucht nur die Redistributable.

## Problembehandlung

**zig build hat keine Programmdatei installiert.**
Fügen Sie `b.installArtifact(exe);` zur Funktion `build` in `build.zig` hinzu.

**Code aus einem älteren Tutorial lässt sich nicht kompilieren.**
Lesen Sie die Versionshinweise Ihrer Zig-Version ({{version}}). Namen in der Standardbibliothek, etwa E/A-Funktionen, ändern sich zwischen den Versionen.

## Weitere Informationen

* [Zig-Dokumentation](https://ziglang.org/documentation/master/)
* [Zig-Standardbibliothek](https://ziglang.org/documentation/master/std/)
* [Zig lernen](https://ziglang.org/learn/)
