# Swift

Swift to język ogólnego przeznaczenia firmy Apple, rozwijany jako open source na swift.org. Zestaw narzędzi dla Windows zawiera kompilator, Swift Package Manager i Foundation, a programy kompiluje do natywnych plików wykonywalnych.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Swift**. .code 18 LTS pobiera najnowsze wydanie ze swift.org (około 2 GB) i uruchamia jego instalator dla Twojego konta, do folderu `%LocalAppData%\Programs\Swift`. Po instalacji Swift zajmuje około 5 GB.

Swift łączy programy linkerem firmy Microsoft, dlatego wymaga **MSVC Build Tools** i Windows SDK. Jeśli ich brakuje, .code 18 LTS instaluje je najpierw.

Swift zainstalowany wcześniej (ze swift.org, przez winget albo instalator Swift) jest wykrywany i używany.

## Tworzenie projektu

Dostępne są dwa szablony:

* [Aplikacja konsolowa](code18:new/swift-console): jeden plik `main.swift`, kompilowany przez `swiftc`.
* [Pakiet Swift](code18:new/swift-package): pakiet budowany przez Swift Package Manager:

```
Package.swift
Sources\<Nazwa>\main.swift
.gitignore
```

Pakiety dodaje się w sekcji `dependencies` pliku `Package.swift`. Swift Package Manager pobiera je przy następnej kompilacji.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS:

1. Uruchamia `swift build`, gdy folder zawiera `Package.swift`, i bierze wskazany w nim produkt wykonywalny.
2. W przeciwnym razie kompiluje wszystkie pliki `.swift` z folderu przez `swiftc` w jeden program. Program zaczyna się w `main.swift` albo w typie oznaczonym `@main`.
3. Dołącza do kontenera biblioteki środowiska Swift używane przez program (`swiftCore.dll`, `Foundation.dll` i inne).

Kompilacja Release jest optymalizowana (`-O`). Kompilacja Debug zachowuje informacje debugowania, więc awaria wskazuje plik i wiersz.

Błędy kompilatora pojawiają się na liście błędów. Błąd krytyczny w czasie działania, na przykład indeks poza zakresem, prowadzi do wiersza, który go spowodował.

## Uruchamianie na innych komputerach

Kontener zawiera środowisko Swift, więc na drugim komputerze wystarczy Redistributable. Programy importujące Foundation są większe, bo Foundation zawiera dane Unicode.

## Więcej informacji

* [Dokumentacja Swift](https://www.swift.org/documentation/)
* [The Swift Programming Language](https://docs.swift.org/swift-book/)
* [Swift Package Manager](https://www.swift.org/documentation/package-manager/)
* [Swift Package Index](https://swiftpackageindex.com)
