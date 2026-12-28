# Python

Python ist eine universelle Sprache mit einer umfangreichen Standardbibliothek. .code 18 LTS hat einen eigenen Python-Compiler: Er entfernt Kommentare und ungenutzten Code und packt die Module des Projekts in einen Container, der direkt aus der Datei startet.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Python**. .code 18 LTS lädt das offizielle CPython-Paket für Windows x64 von nuget.org (etwa 22 MB) herunter und entpackt es in den oben angezeigten Ordner. Python wird nicht in Windows registriert, und `PATH` wird nicht geändert.

Ein vorhandenes Python 3.8 oder höher wird erkannt und verwendet. .code 18 LTS sucht in dieser Reihenfolge:

1. Die Umgebungsvariable `CODE18_PYTHON`, gesetzt auf den vollständigen Pfad von `python.exe`.
2. Das von .code 18 LTS installierte Python.
3. In Windows registrierte Installationen (PEP 514), einschließlich derer von python.org.
4. Der Starter `py` und der `PATH`.

## Projekt erstellen

[Python-App erstellen](code18:new/python-console). Die Vorlage enthält `main.py`, das nach einem Namen fragt und eine Antwort ausgibt.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. Das Programm beginnt bei der geöffneten Datei oder bei `__main__.py`, `main.py` oder `app.py`. Der Container erhält den Namen des Projektordners.

Der Compiler:

1. Folgt den Importen ab der Einstiegsdatei und packt jedes Modul und Paket, das zum Projektordner gehört.
2. Entfernt Kommentare, Docstrings und Leerzeilen und verkürzt die Einrückung.
3. Lässt Funktionen und Klassen weg, die nie verwendet werden.

Syntaxfehler erscheinen in der **Fehlerliste**, bevor etwas ausgeführt wird. Eine Ausnahme zur Laufzeit verweist auf die Zeile im Traceback.

Die Konfiguration Debug lässt die Zeilennummern unverändert, sodass Tracebacks genau zum Quellcode passen.

### Steuern, was der Compiler entfernt

Code, der nur über `getattr`, `globals()`, `eval` oder Ähnliches erreicht wird, wird erkannt, und das Modul, das ihn verwendet, wird vollständig gepackt. Verwenden Sie diese Kommentare, wenn Sie mehr Kontrolle brauchen:

| Kommentar | Wirkung |
|---|---|
| `# c18: keep` | In der Zeile, die eine Funktion oder Klasse definiert, oder in der Zeile darüber: behält sie, auch wenn nichts sie aufruft. |
| `# c18: no-shake` | An beliebiger Stelle in einem Modul: behält alles in diesem Modul. |
| `# c18: no-split` | In der Zeile, die eine Funktion definiert, oder in der Zeile darüber: behält die Funktion in einem `.code18`-Container in ihrem Modul, statt sie beim ersten Aufruf zu laden. |

### Pakete aus pip

Nur Module im Projektordner werden gepackt. Mit `pip` installierte Pakete wie `requests` oder `numpy` werden zur Laufzeit aus der Python-Installation importiert. Der ausführende Computer muss dieselben Pakete haben.

## Auf anderen Computern ausführen

Der Container braucht **Python 3.8 oder höher** auf dem ausführenden Computer. Die Redistributable bietet die Installation von Python an, sobald es zum ersten Mal benötigt wird.

## Problembehandlung

**ModuleNotFoundError für ein mit pip installiertes Paket.**
Das Paket ist für ein anderes Python installiert als das, welches .code 18 LTS verwendet. Prüfen Sie die Version oben auf dieser Seite und führen Sie dann `"{{exe}}" -m pip install <package>` aus.

**Eine Funktion fehlt zur Laufzeit.**
Der Compiler hat sie entfernt, weil er keinen Verweis darauf gefunden hat. Fügen Sie `# c18: keep` zur Zeile hinzu, die sie definiert.

## Weitere Informationen

* [Python-Tutorial](https://docs.python.org/de/3/tutorial/)
* [Python-Standardbibliothek](https://docs.python.org/de/3/library/)
* [Python-Sprachreferenz](https://docs.python.org/de/3/reference/)
* [Python Package Index](https://pypi.org)
