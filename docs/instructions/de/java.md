# Java

Java ist eine objektorientierte Sprache, die in Bytecode für die Java Virtual Machine kompiliert wird. .code 18 LTS installiert Eclipse Temurin, den OpenJDK-Build des Projekts Eclipse Adoptium.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Java (Eclipse Temurin JDK)**. .code 18 LTS lädt das JDK der neuesten Version mit Langzeitsupport für Windows x64 von adoptium.net (etwa 200 MB) herunter und entpackt es in den oben angezeigten Ordner. `JAVA_HOME` wird für den Rest des Systems nicht gesetzt.

Ein JDK im `PATH` oder in `JAVA_HOME` wird erkannt und verwendet.

## Projekt erstellen

| Vorlage | Inhalt |
|---|---|
| [Konsolen-App (Java)](code18:new/java-console) | `Main.java`, das mit `Scanner` eine Zeile liest und eine Antwort ausgibt |
| [Swing-App (Java)](code18:new/java-swing) | `Main.java` mit einem `JFrame`, einem Textfeld und einer Schaltfläche |

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS:

1. Kompiliert jede `.java`-Datei im Projektordner mit `javac -encoding UTF-8`.
2. Sucht die Klasse mit einer `main`-Methode. Haben mehrere Klassen eine, wird die geöffnete Datei verwendet.
3. Erstellt `<Name>.jar` mit dieser Klasse als `Main-Class`. Dateien in `src\main\resources` werden der JAR-Datei hinzugefügt.

Compilerfehler erscheinen mit Datei und Zeile in der **Fehlerliste**. Eine Ausnahme zur Laufzeit verweist auf die Zeile in der Stapelüberwachung.

Die Konfiguration Debug kompiliert mit `-g`, wodurch Namen lokaler Variablen und Zeilennummern in Stapelüberwachungen erhalten bleiben.

Programme, die `javax.swing` oder `java.awt` verwenden, laufen als Fensteranwendungen.

> **Hinweis** Maven- und Gradle-Builds werden nicht ausgeführt. Bibliotheken außerhalb des JDK werden nicht zum Klassenpfad hinzugefügt: Verwenden Sie nur die Java-Klassenbibliothek, oder kopieren Sie den Quellcode einer Bibliothek in das Projekt.

## Auf anderen Computern ausführen

Der Container braucht eine **Java-Laufzeit** auf dem ausführenden Computer. Die Redistributable bietet die Installation von Eclipse Temurin JRE an, sobald sie zum ersten Mal benötigt wird.

## Weitere Informationen

* [Java lernen (dev.java)](https://dev.java/learn/)
* [Java SE-API-Dokumentation](https://docs.oracle.com/en/java/javase/)
* [Swing-Tutorial](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
