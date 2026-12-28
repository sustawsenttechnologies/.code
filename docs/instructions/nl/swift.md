# Swift

Swift is een taal voor algemeen gebruik van Apple, als open source ontwikkeld op swift.org. De toolchain voor Windows bevat de compiler, Swift Package Manager en Foundation, en compileert programma's tot systeemeigen uitvoerbare bestanden.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Swift**. .code 18 LTS downloadt de nieuwste release van swift.org (ongeveer 2 GB) en voert het installatieprogramma uit voor jouw gebruikersaccount, in `%LocalAppData%\Programs\Swift`. Na installatie neemt Swift ongeveer 5 GB in beslag.

Swift linkt programma's met de Microsoft-linker en heeft daarom de **MSVC Build Tools** en de Windows SDK nodig. Als die ontbreken, installeert .code 18 LTS ze eerst.

Een Swift die al is geïnstalleerd (via swift.org, winget of het Swift-installatieprogramma) wordt gedetecteerd en gebruikt.

## Een project maken

Er zijn twee sjablonen:

* [Console-app](code18:new/swift-console): één `main.swift`, gecompileerd met `swiftc`.
* [Swift-pakket](code18:new/swift-package): een pakket dat met Swift Package Manager wordt gebouwd:

```
Package.swift
Sources\<Naam>\main.swift
.gitignore
```

Voeg pakketten toe onder `dependencies` in `Package.swift`. Swift Package Manager downloadt ze bij de volgende build.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS:

1. Voert `swift build` uit wanneer de map `Package.swift` bevat, en gebruikt het uitvoerbare product dat daarin wordt genoemd.
2. Compileert anders alle `.swift`-bestanden in de map met `swiftc` tot één programma. Het programma begint in `main.swift` of in het type dat met `@main` is gemarkeerd.
3. Voegt de Swift-runtimebibliotheken toe die het programma gebruikt (`swiftCore.dll`, `Foundation.dll` en andere) aan de container.

Release-builds worden geoptimaliseerd (`-O`). Debug-builds behouden foutopsporingsgegevens, zodat een crash het bestand en de regel noemt.

Compilerfouten verschijnen in de **Foutenlijst**. Een fatale fout tijdens uitvoering, zoals een index buiten bereik, verwijst naar de regel die hem veroorzaakte.

## Uitvoeren op andere computers

De container bevat de Swift-runtime, dus de andere computer heeft alleen Redistributable nodig. Programma's die Foundation importeren zijn groter, omdat Foundation zijn Unicode-gegevens meebrengt.

## Meer informatie

* [Swift-documentatie](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
