# Erweiterungen

Erweiterungen fügen dem Editor von .code 18 Werkzeuge, Sprachen, Farbdesigns und Codeausschnitte hinzu. Öffnen Sie sie mit **Erweiterungen > Erweiterungen verwalten** oder <kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>X</kbd>.

## Eine Erweiterung installieren

1. Öffnen Sie **Erweiterungen > Erweiterungen verwalten**.
2. Suchen Sie die Erweiterung mit dem Suchfeld und den beiden Filtern (installiert, Updates, Kategorie).
3. Wählen Sie **Installieren** und lesen Sie, was die Erweiterung tun kann.

Sie funktioniert sofort, ohne Neustart von .code 18. Erscheint eine neuere Version, wird die Schaltfläche zu **Aktualisieren**.

**Aus Datei installieren** installiert eine `.code18ext`-Datei, die Sie von jemand anderem haben. Sie wird nicht von der Erweiterungsliste geprüft; installieren Sie sie nur, wenn Sie dem Autor vertrauen.

## Was eine Erweiterung darf

Jede Erweiterung läuft in einer isolierten Seite. Ohne Ihre Zustimmung bei der Installation erreicht sie weder Dateien noch Programme noch das Internet. Ein Update, das mehr verlangt, fragt erneut.

| Zugriff | Bedeutung |
|---|---|
| Geöffnete Datei | Die Datei im Editor lesen und ändern. |
| Projekt | Dateien des geöffneten Projekts lesen oder auch ändern. Niemals Dateien außerhalb. |
| Internet | Daten senden und empfangen, für alle oder nur für die genannten Adressen. |
| Programme | Die genannten Programme ausführen, zum Beispiel `git`. |

> [!WARNING]
> Eine Erweiterung, die ein Programm ausführen darf, kann mit Ihren Rechten alles, was dieses Programm kann. Achten Sie darauf, wer sie erstellt hat.

## Erweiterungen verwenden

Jede Erweiterung hat im Menü **Erweiterungen** einen eigenen Eintrag mit ihren Befehlen und ihrem Bereich. Befehle können auch im Kontextmenü des Codes und des Projekt-Explorers sowie im Schnellstart (<kbd>Strg</kbd>+<kbd>Q</kbd>) stehen. Farbdesigns finden Sie im Menü **Ansicht** beim Editordesign.

## Ausschalten und entfernen

**Ausschalten** behält die Erweiterung, ohne sie auszuführen. **Entfernen** löscht sie mit allem, was sie gespeichert hat. Ist eine Erweiterung beschädigt, führen Sie in .code 18 Setup **Reparieren** aus.

## Erweiterungen von .code 18

| Erweiterung | Was sie hinzufügt |
|---|---|
| **Git** | Änderungen, Bereitstellen, Commits, Branches, Pull und Push, Verlauf und Vergleich. Benötigt Git for Windows. <kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>G</kbd> |
| **HTTP-Client** | Sendet Anfragen an eine API aus einem Bereich oder aus `.http`-Dateien. <kbd>Strg</kbd>+<kbd>Alt</kbd>+<kbd>R</kbd> sendet die Anfrage am Cursor. |
| **Markdown-Vorschau** | Zeigt eine `.md`-Datei während der Eingabe so, wie sie aussehen wird. <kbd>Strg</kbd>+<kbd>Umschalt</kbd>+<kbd>V</kbd> |

## Eigene Erweiterungen

Eine Erweiterung ist ein Ordner mit `extension.json` und JavaScript. .code 18 Build Tools erstellen ein funktionierendes Beispiel und packen es:

```
dotcode extension new me.my-extension
dotcode extension pack my-extension
```

Installieren Sie die `.code18ext`-Datei mit **Aus Datei installieren**. Format, API und die Aufnahme in die Liste beschreibt `extensions/README.md` im [Repository von .code 18](https://github.com/sustawsenttechnologies/.code/tree/main/extensions).
