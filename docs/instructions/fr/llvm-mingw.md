# LLVM / Clang (MinGW)

llvm-mingw est une chaîne d'outils C et C++ complète pour Windows, basée sur Clang, LLD et les en-têtes et bibliothèques MinGW-w64. Elle ne nécessite aucun composant Visual Studio ; c'est donc le moyen le plus rapide de compiler des programmes C et C++ dans .code 18 LTS.

| | |
|---|---|
| Version | {{version}} |
| Emplacement | `{{path}}` |

## Installer

Sélectionnez **Installer** en haut de cette page, ou **Outils > Langages et outils** puis **LLVM / Clang (MinGW)**. .code 18 LTS télécharge la dernière version x86-64 (environ 175 Mo) et l'extrait dans le dossier indiqué ci-dessus. Rien n'est installé pour tout le système.

## Créer un projet

| Modèle | Contenu |
|---|---|
| [Application console (C++)](code18:new/cpp-console) | `main.cpp`, qui lit une ligne et écrit une réponse |
| [Application de bureau Windows (C++)](code18:new/cpp-win32) | `main.cpp` avec `wWinMain`, une classe de fenêtre et une boucle de messages |
| [Application console (C)](code18:new/c-console) | `main.c` |

## Compiler et exécuter

Appuyez sur <kbd>F5</kbd>. Si [MSVC Build Tools](code18:topic/msvc) n'est pas installé, .code 18 LTS compile tous les fichiers `.c` et `.cpp` du dossier du projet avec Clang :

```
clang++ -std=c++20 -O2 -Wall -static <sources> -o <name>.exe
```

* Les fichiers C++ sont compilés en C++20 et les fichiers C en C17.
* `-static` lie les runtimes C et C++ dans le programme, qui ne dépend donc pas des DLL MinGW.
* Un programme avec `WinMain` ou `wWinMain` est lié avec `-mwindows`. `wWinMain` et `wmain` ajoutent `-municode`.
* Les bibliothèques Windows courantes (`user32`, `gdi32`, `comctl32`, `comdlg32`, `shell32`, `ole32`, `advapi32`, `uuid`) sont liées automatiquement.
* La configuration Debug utilise `-g` au lieu de `-O2`.

Les avertissements et les erreurs s'affichent dans la Liste d'erreurs avec le fichier, la ligne et la colonne.

Si MSVC est aussi installé, .code 18 LTS utilise MSVC. Supprimez MSVC dans **Outils > Langages et outils** si vous voulez que Clang compile vos projets.

## Exécuter sur d'autres ordinateurs

Le programme est un exécutable Windows natif sans DLL supplémentaire. L'autre ordinateur n'a besoin que du Redistributable.

## Dépannage

**undefined reference vers une fonction Windows.**
Liez la bibliothèque avec un pragma que Clang comprend ou incluez l'en-tête qui la déclare. Par exemple, `#pragma comment(lib, "winmm")` pour `PlaySound`.

**fatal error: 'file.h' file not found.**
Conservez les en-têtes dans le dossier du projet et incluez-les avec un chemin relatif.

## En savoir plus

* [Documentation de Clang](https://clang.llvm.org/docs/)
* [llvm-mingw](https://github.com/mstorsjo/llvm-mingw)
* [MinGW-w64](https://www.mingw-w64.org)
* [Référence C++](https://en.cppreference.com)
