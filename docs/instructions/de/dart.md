# Dart SDK

Dart ist eine für Client-Apps optimierte Sprache von Google, die auch Flutter verwendet. Das Dart SDK kompiliert Befehlszeilenprogramme zu eigenständigen nativen Programmdateien.

| | |
|---|---|
| Version | {{version}} |
| Speicherort | `{{path}}` |

## Installieren

Wählen Sie oben auf dieser Seite **Installieren**, oder öffnen Sie **Extras > Sprachen und Tools** und wählen Sie **Dart SDK**. .code 18 LTS lädt das neueste stabile SDK für Windows x64 (etwa 215 MB) herunter und entpackt es in den oben angezeigten Ordner.

Eine `dart.exe` im `PATH` wird erkannt und verwendet.

## Projekt erstellen

[Dart-Konsolen-App erstellen](code18:new/dart-console). Die Vorlage enthält:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Fügen Sie Pakete von pub.dev unter `dependencies` in `pubspec.yaml` hinzu.

## Erstellen und ausführen

Drücken Sie <kbd>F5</kbd>. .code 18 LTS:

1. Führt `dart pub get` aus, wenn der Ordner `pubspec.yaml` enthält.
2. Kompiliert die Einstiegsdatei mit `dart compile exe` zu einer nativen Programmdatei.

Die Einstiegsdatei ist die geöffnete Datei, wenn sie eine Funktion `main` enthält, andernfalls `bin\<name>.dart`, `bin\main.dart` oder `main.dart`, wobei `<name>` das Feld `name` in `pubspec.yaml` ist.

Compilerfehler erscheinen in der **Fehlerliste**. Eine nicht behandelte Ausnahme zur Laufzeit verweist auf die Zeile in der Stapelüberwachung.

## Auf anderen Computern ausführen

Das Programm ist eine native Programmdatei mit eingebauter Dart-Laufzeit. Der andere Computer braucht nur die Redistributable.

## Weitere Informationen

* [Dart-Dokumentation](https://dart.dev/guides)
* [Sprachüberblick](https://dart.dev/language)
* [Befehlszeilen-Apps](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
