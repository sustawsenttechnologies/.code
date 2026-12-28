# Dart SDK

Dart est un langage de Google optimisé pour les clients, également utilisé par Flutter. Le Dart SDK compile les programmes en ligne de commande en exécutables natifs autonomes.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Dart SDK**. .code 18 LTS télécharge le dernier SDK stable pour Windows x64 (environ 215 Mo) et l'extrait dans le dossier indiqué ci-dessus.

Un `dart.exe` présent dans le `PATH` est détecté et utilisé.

## Créer un projet

[Créer une application console Dart](code18:new/dart-console). Le modèle contient :

```
pubspec.yaml
bin\main.dart
.gitignore
```

Ajoutez des packages de pub.dev sous `dependencies` dans `pubspec.yaml`.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. .code 18 LTS :

1. Exécute `dart pub get` si le dossier contient `pubspec.yaml`.
2. Compile le fichier d'entrée en exécutable natif avec `dart compile exe`.

Le fichier d'entrée est le fichier ouvert s'il contient une fonction `main`, ou `bin\<name>.dart`, `bin\main.dart` ou `main.dart`, où `<name>` est le `name` de `pubspec.yaml`.

Les erreurs du compilateur s'affichent dans la Liste d'erreurs. Une exception non gérée à l'exécution renvoie à la ligne de la trace de pile.

## Exécuter sur d'autres ordinateurs

Le programme est un exécutable natif qui inclut le runtime Dart. L'autre ordinateur n'a besoin que du Redistributable.

## En savoir plus

* [Documentation de Dart](https://dart.dev/guides)
* [Visite du langage](https://dart.dev/language)
* [Applications en ligne de commande](https://dart.dev/tutorials/server/cmdline)
* [pub.dev](https://pub.dev)
