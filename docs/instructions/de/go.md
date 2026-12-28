# Go

Go ist eine kompilierte Sprache von Google mit einfacher Syntax, schnellen Builds und einer umfangreichen Standardbibliothek. Go-Programme werden in eine einzige native Programmdatei kompiliert.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Go**. .code 18 LTS lädt das offizielle Windows x64-Archiv von go.dev (etwa 80 MB) herunter und entpackt es in den oben angezeigten Ordner. `GOROOT` und `PATH` werden für den Rest des Systems nicht geändert.

Eine Go-Installation in `C:\Program Files\Go` oder im `PATH` wird erkannt und verwendet.

## Projekt erstellen

[Go-Modul erstellen](code18:new/go-console). Die Vorlage enthält:

```
go.mod
main.go
.gitignore
```

Der Modulname in `go.mod` wird zum Programmnamen. Fügen Sie Abhängigkeiten mit einer `import`-Zeile und einer `require`-Zeile in `go.mod` hinzu, oder führen Sie `go get` in einem Terminal im Projektordner aus.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS führt Folgendes aus:

```
go build -trimpath -ldflags="-s -w" -o <name>.exe .
```

mit `CGO_ENABLED=0` nach `bin\Release` (in `<name>.code18` gepackt, wenn dieses Ausgabeformat gewählt ist).

* `-trimpath` entfernt lokale Ordnernamen aus dem Programm.
* `-ldflags="-s -w"` lässt in Release-Builds die Symboltabelle weg. Die Konfiguration Debug behält sie.
* In `go.mod` aufgeführte Module werden beim ersten Erstellen heruntergeladen.

Compilerfehler erscheinen mit Datei, Zeile und Spalte in der **Fehlerliste**. Eine Panic zur Laufzeit zeigt Datei und Zeile des fehlgeschlagenen Aufrufs.

Eine einzelne `.go`-Datei ohne `go.mod` wird mit `go build <file>` erstellt.

## Auf anderen Computern ausführen

Go-Programme sind native Programmdateien. Der andere Computer braucht nur die Redistributable.

## Problembehandlung

**go: cannot find main module.**
Öffnen Sie den Ordner, der `go.mod` enthält, nicht einen übergeordneten Ordner.

**Pakete, die cgo verwenden, lassen sich nicht erstellen.**
cgo ist ausgeschaltet, damit Programme keinen C-Compiler und keine C-Laufzeit-DLLs brauchen. Verwenden Sie ein Paket, das nur in Go geschrieben ist.

## Weitere Informationen

* [A Tour of Go](https://go.dev/tour/)
* [Go-Dokumentation](https://go.dev/doc/)
* [Effective Go](https://go.dev/doc/effective_go)
* [Standardbibliothek](https://pkg.go.dev/std)
