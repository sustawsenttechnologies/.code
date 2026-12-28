# Dart SDK

Dart is een taal van Google die is geoptimaliseerd voor clienttoepassingen en ook door Flutter wordt gebruikt. De Dart SDK compileert opdrachtregelprogramma's tot zelfstandige systeemeigen uitvoerbare bestanden.

| | |
|---|---|
| Versie | {{version}} |
| Locatie | `{{path}}` |

## Installeren

Kies **Installeren** boven aan deze pagina, of open **Extra > Talen en hulpprogramma's** en selecteer **Dart SDK**. .code 18 LTS downloadt de nieuwste stabiele SDK voor Windows x64 (ongeveer 215 MB) en pakt die uit in de map hierboven.

Een `dart.exe` in `PATH` wordt gedetecteerd en gebruikt.

## Een project maken

[Maak een Dart-console-app](code18:new/dart-console). Het sjabloon bevat:

```
pubspec.yaml
bin\main.dart
.gitignore
```

Voeg pakketten van pub.dev toe onder `dependencies` in `pubspec.yaml`.

## Bouwen en uitvoeren

Druk op <kbd>F5</kbd>. .code 18 LTS:

1. Voert `dart pub get` uit wanneer de map `pubspec.yaml` bevat.
2. Compileert het startbestand tot een systeemeigen uitvoerbaar bestand met `dart compile exe`.

Het startbestand is het geopende bestand als het een functie `main` bevat, en anders `bin\<name>.dart`, `bin\main.dart` of `main.dart`, waarbij `<name>` het veld `name` in `pubspec.yaml` is.

Compilerfouten verschijnen in de **Foutenlijst**. Een onverwerkte uitzondering tijdens uitvoering verwijst naar de regel in de stacktracering.

## Uitvoeren op andere computers

Het programma is een systeemeigen uitvoerbaar bestand met de Dart-runtime erin. De andere computer heeft alleen Redistributable nodig.

## Meer informatie

* [Dart-documentatie](https://dart.dev/guides)
* [Taaloverzicht](https://dart.dev/language)
* [Opdrachtregel-apps](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
