# LLVM / Clang (MinGW)

llvm-mingw ist eine vollständige C- und C++-Toolchain für Windows auf Basis von Clang, LLD und den Headern und Bibliotheken von MinGW-w64. Sie braucht keine Visual Studio-Komponenten und ist daher der schnellste Weg, in .code 18 LTS C- und C++-Programme zu erstellen.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **LLVM / Clang (MinGW)**. .code 18 LTS lädt die neueste x86-64-Version (etwa 175 MB) herunter und entpackt sie in den oben angezeigten Ordner. Systemweit wird nichts installiert.

## Projekt erstellen

| Vorlage | Inhalt |
|---|---|
| [Konsolen-App (C++)](code18:new/cpp-console) | `main.cpp`, das eine Zeile liest und eine Antwort schreibt |
| [Windows-Desktop-App (C++)](code18:new/cpp-win32) | `main.cpp` mit `wWinMain`, einer Fensterklasse und einer Nachrichtenschleife |
| [Konsolen-App (C)](code18:new/c-console) | `main.c` |

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. Wenn die [MSVC Build Tools](code18:topic/msvc) nicht installiert sind, kompiliert .code 18 LTS alle `.c`- und `.cpp`-Dateien im Projektordner mit Clang:

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* C++-Dateien werden als C++20, C-Dateien als C17 kompiliert.
* `-static` bindet die C- und C++-Laufzeit in das Programm ein, sodass es nicht von MinGW-DLLs abhängt.
* Ein Programm mit `WinMain` oder `wWinMain` wird mit `-mwindows` gelinkt. `wWinMain` und `wmain` fügen `-municode` hinzu.
* Häufige Windows-Bibliotheken (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) werden automatisch gelinkt.
* Die Konfiguration Debug verwendet `-g` statt `-O2`.

Warnungen und Fehler erscheinen mit Datei, Zeile und Spalte in der **Fehlerliste**.

Ist auch MSVC installiert, verwendet .code 18 LTS MSVC. Entfernen Sie MSVC über **Extras > Sprachen und Tools**, wenn Clang Ihre Projekte erstellen soll.

## Auf anderen Computern ausführen

Das Programm ist eine native Windows-Programmdatei ohne zusätzliche DLLs. Der andere Computer braucht nur die Redistributable.

## Problembehandlung

**undefined reference auf eine Windows-Funktion.**
Linken Sie die Bibliothek mit einem Pragma, das Clang erkennt, oder binden Sie den Header ein, der die Funktion deklariert. Zum Beispiel `#pragma comment(lib, "winmm")` für `PlaySound`.

**fatal error: 'file.h' file not found.**
Legen Sie Header im Projektordner ab und binden Sie sie mit einem relativen Pfad ein.

## Weitere Informationen

* [Clang-Dokumentation](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [C++-Referenz](https://en.cppreference.com)
