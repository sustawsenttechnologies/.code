# Java

Java is een objectgeoriënteerde taal die wordt gecompileerd naar bytecode voor de Java Virtual Machine. .code 18 LTS installeert Eclipse Temurin, de OpenJDK-build van het Eclipse Adoptium-project.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Java (Eclipse Temurin JDK)**. .code 18 LTS downloadt de JDK van de nieuwste release met langetermijnondersteuning voor Windows x64 van adoptium.net (ongeveer 200 MB) en pakt die uit in de map hierboven. `JAVA_HOME` wordt voor de rest van het systeem niet ingesteld.

Een JDK in `PATH` of `JAVA_HOME` wordt gedetecteerd en gebruikt.

## Een project maken

| Sjabloon | Inhoud |
|---|---|
| [Console-app (Java)](code18:new/java-console) | `Main.java` die met `Scanner` een regel leest en een antwoord afdrukt |
| [Swing-app (Java)](code18:new/java-swing) | `Main.java` met een `JFrame`, een tekstveld en een knop |

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS:

1. Compileert elk `.java`-bestand in de projectmap met `javac -encoding UTF-8`.
2. Zoekt de klasse met een `main`-methode. Als meerdere klassen er een hebben, wordt het geopende bestand gebruikt.
3. Maakt `<Name>.jar` met die klasse als `Main-Class`. Bestanden in `src\main\resources` worden aan de jar toegevoegd.

Compilerfouten verschijnen in de **Foutenlijst** met bestand en regel. Een uitzondering tijdens uitvoering verwijst naar de regel in de stacktracering.

De configuratie Debug compileert met `-g`, waardoor namen van lokale variabelen en regelnummers in stacktraceringen behouden blijven.

Programma's die `javax.swing` of `java.awt` gebruiken, worden uitgevoerd als venstertoepassingen.

> **Opmerking** Maven- en Gradle-builds worden niet uitgevoerd. Bibliotheken buiten de JDK worden niet aan het klassenpad toegevoegd: gebruik alleen de Java-klassenbibliotheek, of kopieer de broncode van een bibliotheek naar het project.

## Uitvoeren op andere computers

De container heeft een **Java Runtime** nodig op de computer die hem uitvoert. Redistributable biedt aan om Eclipse Temurin JRE te installeren wanneer die voor het eerst nodig is.

## Meer informatie

* [Java leren (dev.java)](https://dev.java/learn/)
* [Java SE API-documentatie](https://docs.oracle.com/en/java/javase/)
* [Swing-tutorial](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
