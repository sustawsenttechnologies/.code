# Kotlin

Kotlin to zwięzły język ze statycznym typowaniem stworzony przez JetBrains. Działa na maszynie wirtualnej Java i współpracuje z kodem w Javie.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Kotlin**. .code 18 LTS pobiera kompilator wiersza poleceń Kotlin z oficjalnych wydań w GitHub (około 92 MB) i sprawdza go z opublikowaną sumą kontrolną SHA-256. Kompilator działa na Javie, dlatego razem z nim instalowana jest [Java (Eclipse Temurin JDK)](code18:topic/java).

## Tworzenie projektu

[Utwórz aplikację konsolową w Kotlinie](code18:new/kotlin-console). Szablon zawiera `Main.kt` z funkcją `main`, która wczytuje wiersz funkcją `readlnOrNull()` i wypisuje odpowiedź.

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS kompiluje wszystkie pliki `.kt` z folderu projektu do jednego archiwum jar z biblioteką uruchomieniową Kotlin:

```
kotlinc <źródła> -include-runtime -d <Nazwa>.jar
```

Błędy kompilatora pojawiają się na liście błędów z plikiem i wierszem. Wyjątek w czasie działania prowadzi do wiersza ze stosu wywołań.

Kompilator Kotlin uruchamia maszynę wirtualną Java przy każdej kompilacji, więc nawet mały program kompiluje się kilka sekund.

> **Uwaga** Kompilacje Gradle nie są uruchamiane. Korzystaj z biblioteki standardowej Kotlin i biblioteki klas Java.

## Uruchamianie na innych komputerach

Kontener wymaga środowiska **Java Runtime** na komputerze, który go uruchamia. Redistributable proponuje instalację Eclipse Temurin JRE, gdy jest potrzebna po raz pierwszy.

## Więcej informacji

* [Dokumentacja Kotlin](https://kotlinlang.org/docs/home.html)
* [Przewodnik po Kotlinie](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Kompilator wiersza poleceń](https://kotlinlang.org/docs/command-line.html)
* [Biblioteka standardowa](https://kotlinlang.org/api/core/kotlin-stdlib/)
