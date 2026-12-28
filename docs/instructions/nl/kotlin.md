# Kotlin

Kotlin is een beknopte, statisch getypeerde taal van JetBrains die op de Java Virtual Machine draait en samenwerkt met Java-code.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Kotlin**. .code 18 LTS downloadt de Kotlin-opdrachtregelcompiler uit de officiële releases op GitHub (ongeveer 92 MB) en controleert die met de gepubliceerde SHA-256-controlesom. De compiler draait op Java, dus [Java (Eclipse Temurin JDK)](code18:topic/java) wordt erbij geïnstalleerd.

## Een project maken

[Maak een Kotlin-console-app](code18:new/kotlin-console). Het sjabloon bevat `Main.kt` met een functie `main` die met `readlnOrNull()` een regel leest en een antwoord afdrukt.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS compileert elk `.kt`-bestand in de projectmap tot één jar die de Kotlin-runtime bevat:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Compilerfouten verschijnen in de **Foutenlijst** met bestand en regel. Een uitzondering tijdens uitvoering verwijst naar de regel in de stacktracering.

De Kotlin-compiler start voor elke build een Java Virtual Machine, dus een build duurt een paar seconden, zelfs voor een klein programma.

> **Opmerking** Gradle-builds worden niet uitgevoerd. Gebruik de Kotlin-standaardbibliotheek en de Java-klassenbibliotheek.

## Uitvoeren op andere computers

De container heeft een **Java Runtime** nodig op de computer die hem uitvoert. Redistributable biedt aan om Eclipse Temurin JRE te installeren wanneer die voor het eerst nodig is.

## Meer informatie

* [Kotlin-documentatie](https://kotlinlang.org/docs/home.html)
* [Kotlin-rondleiding](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Opdrachtregelcompiler](https://kotlinlang.org/docs/command-line.html)
* [Standaardbibliotheek](https://kotlinlang.org/api/core/kotlin-stdlib/)
