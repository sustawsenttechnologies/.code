# Swift

Swift è un linguaggio di uso generale di Apple, sviluppato come open source su swift.org. La toolchain per Windows contiene il compilatore, Swift Package Manager e Foundation, e compila i programmi in eseguibili nativi.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Swift**. .code 18 LTS scarica l'ultima versione da swift.org (circa 2 GB) ed esegue il suo programma di installazione per il tuo account utente, in `%LocalAppData%\Programs\Swift`. Una volta installato, Swift occupa circa 5 GB.

Swift collega i programmi con il linker Microsoft, quindi richiede gli **MSVC Build Tools** e il Windows SDK. Se mancano, .code 18 LTS li installa per primi.

Uno Swift già installato (da swift.org, con winget o con il programma di installazione di Swift) viene rilevato e usato.

## Creare un progetto

Sono disponibili due modelli:

* [App console](code18:new/swift-console): un unico `main.swift`, compilato con `swiftc`.
* [Pacchetto Swift](code18:new/swift-package): un pacchetto compilato con Swift Package Manager:

```
Package.swift
Sources\<Nome>\main.swift
.gitignore
```

Aggiungi i pacchetti in `dependencies` in `Package.swift`. Swift Package Manager li scarica alla compilazione successiva.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS:

1. Esegue `swift build` quando la cartella contiene `Package.swift` e usa il prodotto eseguibile indicato al suo interno.
2. Altrimenti compila tutti i file `.swift` della cartella con `swiftc` in un unico programma. Il programma inizia in `main.swift` o nel tipo contrassegnato con `@main`.
3. Aggiunge al contenitore le librerie del runtime di Swift usate dal programma (`swiftCore.dll`, `Foundation.dll` e altre).

Le compilazioni Release sono ottimizzate (`-O`). Le compilazioni Debug mantengono le informazioni di debug, così un arresto anomalo indica il file e la riga.

Gli errori del compilatore compaiono nell'**Elenco errori**. Un errore irreversibile in fase di esecuzione, come un indice fuori intervallo, rimanda alla riga che lo ha causato.

## Esecuzione su altri computer

Il contenitore include il runtime di Swift, quindi sull'altro computer basta il Redistributable. I programmi che importano Foundation sono più grandi, perché Foundation include i suoi dati Unicode.

## Altre informazioni

* [Documentazione di Swift](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
