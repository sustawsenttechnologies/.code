# .code 18 Build Tools

.code 18 Build Tools erstellen und starten .code 18-Projekte ohne den Editor. Sie enthalten den Compiler `dotcode` und zwei Befehlszeilen, in denen alle installierten Sprachen bereitstehen. Build Tools werden für alle Benutzer in `C:\Program Files\.code 18 Build Tools` installiert.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installation und Updates

Wählen Sie oben auf dieser Seite **Installieren** oder **Extras > Sprachen und Tools** und aktivieren Sie **.code 18 Build Tools**. Setup bietet sie auch auf der Seite **Sprachen und Tools** an.

Wenn ein neuerer Build erscheint, zeigt **Sprachen und Tools** ihn neben der installierten Version. In einer Befehlszeile:

```
dotcode buildtools status
dotcode buildtools update
```

Mehrere Versionen können nebeneinander installiert bleiben: `dotcode buildtools use <Version>` wechselt zwischen ihnen.

## Startmenü

Der Ordner **.code 18 Build Tools** im Startmenü enthält zwei Verknüpfungen:

| Verknüpfung | Was sie öffnet |
|---|---|
| **.code 18 Build Tools Command Prompt** | Die Eingabeaufforderung mit allen installierten Sprachen im `PATH`. |
| **.code 18 Build Tools PowerShell** | PowerShell mit allen installierten Sprachen im `PATH`. |

## Häufig verwendete Befehle

| Befehl | Wirkung |
|---|---|
| `help` | Listet alle Befehle auf. `help <Befehl>` zeigt dessen Optionen und Beispiele. |
| `new <Vorlage> <Name>` | Erstellt ein Projekt aus einer Vorlage. |
| `build` | Erstellt das Projekt im aktuellen Ordner. `build --code` packt es zusätzlich in eine `.code`-Datei. |
| `build --all` | Erstellt alle Projekte im Ordner und darunter, mehrere gleichzeitig. `--changed` lässt unveränderte Projekte aus. |
| `run <Programm>` | Führt ein `.code`- oder `.code18`-Programm in diesem Fenster aus. |
| `watch --run` | Erstellt und startet das Projekt bei jeder Dateiänderung neu. |
| `doctor` | Prüft Build Tools, jede Sprache, `PATH` und Windows-Einstellungen und nennt, was zu beheben ist. |
| `versions` | Zeigt alle installierten Sprachen mit ihrer Version. |
| `toolchains update` | Aktualisiert die von .code 18 installierten Sprachen. `--check` zeigt nur, was neu ist. |
| `config export` | Speichert die installierten Sprachen in `.dotcodeconfig`. `config install` richtet damit einen anderen Computer ein. |
| `binary <file>` | Zeigt, was in einer EXE oder DLL steckt und welche DLLs fehlen. |

## Build Tools entfernen

Entfernen Sie **.code 18 Build Tools** unter **Apps & Features** in den Windows-Einstellungen oder geben Sie `dotcode buildtools uninstall` ein. Die von .code 18 installierten Sprachen bleiben erhalten.

Fehlt im Startmenü eine Verknüpfung von Build Tools, führen Sie in .code 18 Setup **Reparieren** aus.
