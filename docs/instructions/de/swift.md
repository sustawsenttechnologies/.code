# Swift

Swift ist eine universelle Sprache von Apple, die als Open Source auf swift.org entwickelt wird. Die Toolchain für Windows enthält den Compiler, den Swift Package Manager und Foundation und kompiliert Programme zu nativen Programmdateien.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Swift**. .code 18 LTS lädt die neueste Version von swift.org (etwa 2 GB) herunter und führt deren Installationsprogramm für Ihr Benutzerkonto aus, nach `%LocalAppData%\Programs\Swift`. Nach der Installation belegt Swift etwa 5 GB.

Swift linkt Programme mit dem Microsoft-Linker und braucht daher die **MSVC Build Tools** und das Windows SDK. Fehlen diese, installiert .code 18 LTS sie zuerst.

Ein bereits installiertes Swift (von swift.org, mit winget oder mit dem Swift-Installationsprogramm) wird erkannt und verwendet.

## Projekt erstellen

Es gibt zwei Vorlagen:

* [Konsolen-App](code18:new/swift-console): eine einzelne `main.swift`, mit `swiftc` kompiliert.
* [Swift-Paket](code18:new/swift-package): ein Paket, das mit dem Swift Package Manager erstellt wird:

```
Package.swift
Sources\<Name>\main.swift
.gitignore
```

Fügen Sie Pakete unter `dependencies` in `Package.swift` hinzu. Der Swift Package Manager lädt sie beim nächsten Erstellen herunter.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS:

1. Führt `swift build` aus, wenn der Ordner `Package.swift` enthält, und verwendet das darin genannte ausführbare Produkt.
2. Kompiliert andernfalls alle `.swift`-Dateien im Ordner mit `swiftc` zu einem Programm. Das Programm beginnt in `main.swift` oder in dem mit `@main` markierten Typ.
3. Fügt dem Container die Swift-Laufzeitbibliotheken hinzu, die das Programm verwendet (`swiftCore.dll`, `Foundation.dll` und weitere).

Release-Builds werden optimiert (`-O`). Debug-Builds behalten Debuginformationen, sodass ein Absturz Datei und Zeile nennt.

Compilerfehler erscheinen in der **Fehlerliste**. Ein schwerwiegender Laufzeitfehler, etwa ein Index außerhalb des Bereichs, verweist auf die Zeile, die ihn verursacht hat.

## Auf anderen Computern ausführen

Der Container enthält die Swift-Laufzeit, daher braucht der andere Computer nur die Redistributable. Programme, die Foundation importieren, sind größer, weil Foundation seine Unicode-Daten mitbringt.

## Weitere Informationen

* [Swift-Dokumentation](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
