# Kotlin

Kotlin ist eine prägnante, statisch typisierte Sprache von JetBrains, die auf der Java Virtual Machine läuft und mit Java-Code zusammenarbeitet.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Kotlin**. .code 18 LTS lädt den Kotlin-Befehlszeilencompiler aus den offiziellen Versionen auf GitHub (etwa 92 MB) herunter und prüft ihn mit der veröffentlichten SHA-256-Prüfsumme. Der Compiler läuft auf Java, daher wird [Java (Eclipse Temurin JDK)](code18:topic/java) mit installiert.

## Projekt erstellen

[Kotlin-Konsolen-App erstellen](code18:new/kotlin-console). Die Vorlage enthält `Main.kt` mit einer Funktion `main`, die mit `readlnOrNull()` eine Zeile liest und eine Antwort ausgibt.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS kompiliert jede `.kt`-Datei im Projektordner zu einer JAR-Datei, die die Kotlin-Laufzeit enthält:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Compilerfehler erscheinen mit Datei und Zeile in der **Fehlerliste**. Eine Ausnahme zur Laufzeit verweist auf die Zeile in der Stapelüberwachung.

Der Kotlin-Compiler startet für jedes Erstellen eine Java Virtual Machine, daher dauert ein Build selbst für ein kleines Programm einige Sekunden.

> **Hinweis** Gradle-Builds werden nicht ausgeführt. Verwenden Sie die Kotlin-Standardbibliothek und die Java-Klassenbibliothek.

## Auf anderen Computern ausführen

Der Container braucht eine **Java-Laufzeit** auf dem ausführenden Computer. Die Redistributable bietet die Installation von Eclipse Temurin JRE an, sobald sie zum ersten Mal benötigt wird.

## Weitere Informationen

* [Kotlin-Dokumentation](https://kotlinlang.org/docs/home.html)
* [Kotlin-Tour](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Befehlszeilencompiler](https://kotlinlang.org/docs/command-line.html)
* [Standardbibliothek](https://kotlinlang.org/api/core/kotlin-stdlib/)
