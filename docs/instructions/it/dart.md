# Dart SDK

Dart è un linguaggio di Google ottimizzato per le applicazioni client, usato anche da Flutter. Dart SDK compila i programmi da riga di comando in eseguibili nativi autonomi.

| | |
|---|---|
| Versione | {{version}} |
| Percorso | `{{path}}` |

## Installazione

Seleziona **Installa** in alto in questa pagina, oppure **Strumenti > Linguaggi e strumenti** e seleziona **Dart SDK**. .code 18 LTS scarica l'ultimo SDK stabile per Windows x64 (circa 215 MB) e lo estrae nella cartella indicata sopra.

Un `dart.exe` nel `PATH` viene rilevato e usato.

## Creare un progetto

[Crea un'app console Dart](code18:new/dart-console). Il modello contiene:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Aggiungi i pacchetti di pub.dev in `dependencies` in `pubspec.yaml`.

## Compilare ed eseguire

Premi <kbd>F5</kbd>. .code 18 LTS:

1. Esegue `dart pub get` quando la cartella contiene `pubspec.yaml`.
2. Compila il file di avvio in un eseguibile nativo con `dart compile exe`.

Il file di avvio è il file aperto se contiene una funzione `main`, oppure `bin\<name>.dart`, `bin\main.dart` o `main.dart`, dove `<name>` è il campo `name` in `pubspec.yaml`.

Gli errori del compilatore compaiono nell'**Elenco errori**. Un'eccezione non gestita in fase di esecuzione rimanda alla riga dell'analisi dello stack.

## Esecuzione su altri computer

Il programma è un eseguibile nativo che include il runtime di Dart. Sull'altro computer basta il Redistributable.

## Altre informazioni

* [Documentazione di Dart](https://dart.dev/guides)
* [Panoramica del linguaggio](https://dart.dev/language)
* [App da riga di comando](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
