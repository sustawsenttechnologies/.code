# Kotlin

Kotlin è un linguaggio conciso e a tipizzazione statica di JetBrains che viene eseguito sulla Java Virtual Machine e funziona con il codice Java.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Kotlin**. .code 18 LTS scarica il compilatore Kotlin da riga di comando dalle versioni ufficiali su GitHub (circa 92 MB) e lo verifica con il checksum SHA-256 pubblicato. Il compilatore viene eseguito su Java, quindi insieme viene installato [Java (Eclipse Temurin JDK)](code18:topic/java).

## Creare un progetto

[Crea un'app console Kotlin](code18:new/kotlin-console). Il modello contiene `Main.kt` con una funzione `main` che legge una riga con `readlnOrNull()` e stampa una risposta.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS compila ogni file `.kt` della cartella del progetto in un unico jar che include il runtime di Kotlin:

```
kotlinc <sources> -include-runtime -d <Name>.jar
```

Gli errori del compilatore compaiono nell'**Elenco errori** con file e riga. Un'eccezione in fase di esecuzione rimanda alla riga dell'analisi dello stack.

Il compilatore Kotlin avvia una macchina virtuale Java per ogni compilazione, quindi una compilazione richiede alcuni secondi anche per un programma piccolo.

> **Nota** Le compilazioni Gradle non vengono eseguite. Usa la libreria standard di Kotlin e la libreria di classi Java.

## Esecuzione su altri computer

Il contenitore richiede un **Java Runtime** sul computer che lo esegue. Il Redistributable propone di installare Eclipse Temurin JRE la prima volta che serve.

## Altre informazioni

* [Documentazione di Kotlin](https://kotlinlang.org/docs/home.html)
* [Tour di Kotlin](https://kotlinlang.org/docs/kotlin-tour-welcome.html)
* [Compilatore da riga di comando](https://kotlinlang.org/docs/command-line.html)
* [Libreria standard](https://kotlinlang.org/api/core/kotlin-stdlib/)
