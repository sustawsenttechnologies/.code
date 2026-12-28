# Java

Java to obiektowy język programowania kompilowany do kodu bajtowego maszyny wirtualnej Java. .code 18 LTS instaluje Eclipse Temurin, kompilację OpenJDK z projektu Eclipse Adoptium.

| | |
|---|---|
| Wersja | {{version}} |
| Lokalizacja | `{{path}}` |

## Instalacja

Wybierz **Zainstaluj** u góry tej strony albo **Narzędzia > Języki i narzędzia** i zaznacz **Java (Eclipse Temurin JDK)**. .code 18 LTS pobiera JDK najnowszego wydania z długoterminowym wsparciem dla Windows x64 z adoptium.net (około 200 MB) i rozpakowuje je do powyższego folderu. Zmienna `JAVA_HOME` w systemie pozostaje bez zmian.

JDK dostępny w `PATH` lub w `JAVA_HOME` jest wykrywany i używany.

## Tworzenie projektu

| Szablon | Zawartość |
|---|---|
| [Aplikacja konsolowa (Java)](code18:new/java-console) | `Main.java`, który wczytuje wiersz klasą `Scanner` i wypisuje odpowiedź |
| [Aplikacja Swing (Java)](code18:new/java-swing) | `Main.java` z oknem `JFrame`, polem tekstowym i przyciskiem |

## Kompilacja i uruchamianie

Naciśnij <kbd>F5</kbd>. .code 18 LTS:

1. Kompiluje wszystkie pliki `.java` z folderu projektu poleceniem `javac -encoding UTF-8`.
2. Wyszukuje klasę z metodą `main`. Jeśli ma ją kilka klas, używany jest otwarty plik.
3. Tworzy `<Nazwa>.jar` z tą klasą jako `Main-Class`. Pliki z `src\main\resources` są dodawane do archiwum.

Błędy kompilatora pojawiają się na liście błędów z plikiem i wierszem. Wyjątek w czasie działania prowadzi do wiersza ze stosu wywołań.

Konfiguracja Debug kompiluje z opcją `-g`, która zachowuje nazwy zmiennych lokalnych i numery wierszy w stosie wywołań.

Programy korzystające z `javax.swing` lub `java.awt` działają jako aplikacje okienkowe.

> **Uwaga** Kompilacje Maven i Gradle nie są uruchamiane. Biblioteki spoza JDK nie są dodawane do ścieżki klas, dlatego korzystaj z biblioteki klas Java albo skopiuj kod źródłowy biblioteki do projektu.

## Uruchamianie na innych komputerach

Kontener wymaga środowiska **Java Runtime** na komputerze, który go uruchamia. Redistributable proponuje instalację Eclipse Temurin JRE, gdy jest potrzebna po raz pierwszy.

## Więcej informacji

* [Nauka Javy (dev.java)](https://dev.java/learn/)
* [Dokumentacja API Java SE](https://docs.oracle.com/en/java/javase/)
* [Samouczek Swing](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
