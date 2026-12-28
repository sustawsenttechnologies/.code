# MSVC Build Tools

MSVC ist der C- und C++-Compiler von Microsoft mit Linker und Windows SDK. .code 18 LTS erstellt damit C- und C++-Programme, einschließlich Win32-Desktopanwendungen. Rust verwendet ebenfalls den MSVC-Linker, wenn er installiert ist, und [Swift](code18:topic/swift) braucht ihn zum Linken seiner Programme.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **MSVC Build Tools**. .code 18 LTS startet den Visual Studio Installer mit der Workload **Desktopentwicklung mit C++** und den empfohlenen Komponenten.

* Der Download umfasst etwa 2,6 GB und belegt etwa 7 GB auf dem Datenträger.
* Die Build Tools werden für alle Benutzer installiert. Windows fragt nach Administratorberechtigung.
* Für die Build Tools gelten die Visual Studio-Lizenzbedingungen, die Sie im Visual Studio Installer akzeptieren.

Ist Visual Studio 2017 oder höher mit der C++-Workload bereits installiert, wird dessen Compiler erkannt und verwendet.

> **Tipp** Wenn Sie nur kleine C- oder C++-Programme erstellen müssen, ist [LLVM / Clang (MinGW)](code18:topic/llvm-mingw) ein viel kleinerer Download, der dieselben Vorlagen erstellt.

## Projekt erstellen

| Vorlage | Inhalt |
|---|---|
| [Konsolen-App (C++)](code18:new/cpp-console) | `main.cpp`, das eine Zeile liest und eine Antwort schreibt |
| [Windows-Desktop-App (C++)](code18:new/cpp-win32) | `main.cpp` mit `wWinMain`, einer Fensterklasse und einer Nachrichtenschleife |
| [Konsolen-App (C)](code18:new/c-console) | `main.c` |

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS kompiliert alle `.c`- und `.cpp`-Dateien im Projektordner und seinen Unterordnern zu einem Programm:

```
cl /nologo /utf-8 /W3 /EHsc /std:c++20 /O2 /MT <sources> /link /SUBSYSTEM:CONSOLE
```

* C++-Dateien werden als C++20, C-Dateien als C17 kompiliert. Quelldateien werden als UTF-8 gelesen.
* Die C-Laufzeit wird statisch gelinkt (`/MT`), daher braucht das Programm kein Visual C++ Redistributable.
* Ein Programm mit `WinMain` oder `wWinMain` wird als Windows-Anwendung gelinkt (`/SUBSYSTEM:WINDOWS`). `wWinMain` und `wmain` definieren außerdem `UNICODE` und `_UNICODE`.
* `user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32` und `uuid` werden automatisch gelinkt.
* Die Konfiguration Debug verwendet `/Od /Zi`.

Compilerfehler wie `C2065` und Linkerfehler wie `LNK2019` erscheinen in der **Fehlerliste**.

Sind mehrere C- und C++-Compiler installiert, verwendet .code 18 LTS zuerst MSVC, dann Clang, dann Zig.

## Auf anderen Computern ausführen

Das Programm ist eine native Windows-Programmdatei mit eingebauter C-Laufzeit. Der andere Computer braucht nur die Redistributable.

## Problembehandlung

**LNK2019: unresolved external symbol.**
Die Funktion ist deklariert, aber in keiner Quelldatei definiert, oder sie liegt in einer Bibliothek, die nicht gelinkt ist. Fügen Sie für weitere Windows-Bibliotheken eine Zeile `#pragma comment(lib, "name.lib")` hinzu.

**C1083: Cannot open include file.**
Headerdateien müssen im Projektordner oder im Windows SDK liegen. Verwenden Sie in `#include "..."` einen Pfad relativ zur Quelldatei.

**Das Programm gibt unleserliche Zeichen aus.**
Speichern Sie Quelldateien als UTF-8 (Standard in .code 18 LTS) und rufen Sie `SetConsoleOutputCP(CP_UTF8)` auf, bevor Sie Nicht-ASCII-Text ausgeben.

## Weitere Informationen

* [C++ in Visual Studio](https://learn.microsoft.com/cpp/)
* [C-Sprachreferenz](https://learn.microsoft.com/cpp/c-language/)
* [Win32-Desktopprogrammierung](https://learn.microsoft.com/windows/win32/)
* [Compileroptionen](https://learn.microsoft.com/cpp/build/reference/compiler-options)
