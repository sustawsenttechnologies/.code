# Zig

Zig est un langage système polyvalent et une chaîne d'outils. Son compilateur compile le code Zig et peut aussi compiler du C et du C++ pour n'importe quelle cible ; .code 18 LTS l'utilise donc comme troisième choix pour les projets C et C++.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **Zig**. .code 18 LTS télécharge la dernière version stable pour Windows x64 depuis ziglang.org (environ 95 Mo) et l'extrait dans le dossier indiqué ci-dessus.

## Créer un projet

[Créer un exécutable Zig](code18:new/zig-console). Le modèle contient un seul `main.zig` qui affiche un message avec `std.debug.print`.

Zig n'a pas encore atteint la version 1.0 et la bibliothèque standard change d'une version à l'autre. Le modèle n'utilise que des fonctions qui n'ont pas changé depuis plusieurs versions.

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>.

* **Sans `build.zig`**, .code 18 LTS compile `main.zig` (ou `src\main.zig`, ou le fichier ouvert) :

  ```
  zig build-exe main.zig -O ReleaseSmall -femit-bin=<name>.exe
  ```

* **Avec `build.zig`**, .code 18 LTS exécute `zig build -Doptimize=ReleaseSmall` et empaquette l'exécutable installé par le script de compilation. Le script doit appeler `b.installArtifact(exe)`.

La configuration Debug utilise `-O Debug`, qui conserve les vérifications de sécurité et les informations de débogage.

## Utiliser Zig pour compiler du C et du C++

Si ni MSVC ni Clang ne sont installés, les projets C et C++ sont compilés avec `zig cc` et `zig c++` pour la cible `x86_64-windows-gnu`. Consultez [MSVC Build Tools](code18:topic/msvc) pour les options qui s'appliquent à toutes les compilations C et C++.

## Exécuter sur d'autres ordinateurs

Les programmes Zig sont des exécutables natifs. L'autre ordinateur n'a besoin que du Redistributable.

## Dépannage

**zig build n'a installé aucun exécutable.**
Ajoutez `b.installArtifact(exe);` à la fonction `build` de `build.zig`.

**Le code d'un ancien tutoriel ne se compile pas.**
Consultez les notes de version de votre Zig ({{version}}). Les noms de la bibliothèque standard, comme les fonctions d'E/S, changent d'une version à l'autre.

## En savoir plus

* [Documentation de Zig](https://ziglang.org/documentation/master/)
* [Bibliothèque standard Zig](https://ziglang.org/documentation/master/std/)
* [Apprendre Zig](https://ziglang.org/learn/)
