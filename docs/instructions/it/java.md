# Java

Java è un linguaggio orientato agli oggetti che viene compilato in bytecode per la Java Virtual Machine. .code 18 LTS installa Eclipse Temurin, la build di OpenJDK del progetto Eclipse Adoptium.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Java (Eclipse Temurin JDK)**. .code 18 LTS scarica da adoptium.net il JDK dell'ultima versione con supporto a lungo termine per Windows x64 (circa 200 MB) e lo estrae nella cartella indicata sopra. `JAVA_HOME` non viene impostato per il resto del sistema.

Un JDK nel `PATH` o in `JAVA_HOME` viene rilevato e usato.

## Creare un progetto

| Modello | Contenuto |
|---|---|
| [App console (Java)](code18:new/java-console) | `Main.java` che legge una riga con `Scanner` e stampa una risposta |
| [App Swing (Java)](code18:new/java-swing) | `Main.java` con un `JFrame`, un campo di testo e un pulsante |

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS:

1. Compila ogni file `.java` della cartella del progetto con `javac -encoding UTF-8`.
2. Trova la classe con un metodo `main`. Se più classi ne hanno uno, viene usato il file aperto.
3. Crea `<Nome>.jar` con quella classe come `Main-Class`. I file in `src\main\resources` vengono aggiunti al jar.

Gli errori del compilatore compaiono nell'**Elenco errori** con file e riga. Un'eccezione in fase di esecuzione rimanda alla riga dell'analisi dello stack.

La configurazione Debug compila con `-g`, che mantiene i nomi delle variabili locali e i numeri di riga nelle analisi dello stack.

I programmi che usano `javax.swing` o `java.awt` vengono eseguiti come applicazioni con finestra.

> **Nota** Le compilazioni Maven e Gradle non vengono eseguite. Le librerie esterne al JDK non vengono aggiunte al class path: usa solo la libreria di classi Java, oppure copia il codice sorgente di una libreria nel progetto.

## Esecuzione su altri computer

Il contenitore richiede un **Java Runtime** sul computer che lo esegue. Il Redistributable propone di installare Eclipse Temurin JRE la prima volta che serve.

## Altre informazioni

* [Imparare Java (dev.java)](https://dev.java/learn/)
* [Documentazione delle API di Java SE](https://docs.oracle.com/en/java/javase/)
* [Tutorial di Swing](https://docs.oracle.com/javase/tutorial/uiswing/)
* [Eclipse Temurin](https://adoptium.net/temurin/)
